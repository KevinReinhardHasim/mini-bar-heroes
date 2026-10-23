using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Pahlawan di dalam pertarungan. Perilakunya diatur Finite State Machine
    /// dengan lima state sesuai Gambar 3.13: Idle (tidak ada musuh dalam
    /// jangkauan, pahlawan tetap berjalan pelan sehingga arena bergulir),
    /// Target Acquired, Attack, Skill, dan Dead.
    ///
    /// Kedua skill dilepaskan otomatis begitu cooldown selesai. Bila keduanya
    /// siap bersamaan, skill dengan cooldown lebih pendek dieksekusi lebih dulu.
    /// </summary>
    public class HeroUnit : Unit
    {
        public int       HeroIndex;
        public HeroClass Klass;
        public int       FormationPos;

        public HeroState State { get; private set; }

        float _anchorX;
        float _attackTimer;
        Unit  _target;
        Transform _weapon;
        float _swing;

        float _cd0, _cd1, _cd0Max, _cd1Max;
        SkillDef _skill0, _skill1;

        float _boostTimer;
        float _guardTimer;
        bool  _windup;
        int   _comboLeft;
        float _chargeTimer;
        readonly List<Unit> _chargeHits = new List<Unit>();

        // Jarak tambahan jangkauan selama pahlawan jarak dekat sedang
        // mendampingi pahlawan terdepan; 0 bila ia berdiri di posisinya sendiri.
        float _supportReach;

        public float Skill0Ratio { get { return _cd0Max <= 0f ? 1f : 1f - Mathf.Clamp01(_cd0 / _cd0Max); } }
        public float Skill1Ratio { get { return _cd1Max <= 0f ? 1f : 1f - Mathf.Clamp01(_cd1 / _cd1Max); } }

        /// <summary>True bila pahlawan ini sedang tidak punya sasaran dalam jangkauan.</summary>
        public bool Marching { get; private set; }

        /// <summary>True untuk Kapitan Jonker dan Sultan Ageng yang menyerang dari jarak dekat.</summary>
        public bool IsMelee { get { return Range <= GameConfig.RangeTanker + 0.01f; } }

        /// <summary>Jangkauan serang saat ini, termasuk tambahan saat mendampingi.</summary>
        float Reach { get { return Range + _supportReach; } }

        // ============================================================
        //  Inisialisasi
        // ============================================================
        public static HeroUnit Spawn(BattleManager battle, int heroIndex, HeroClass k,
                                     StatBlock stats, int formationPos, float x)
        {
            GameObject go = new GameObject("Hero_" + k);
            go.transform.SetParent(battle.UnitRoot, false);
            go.transform.position = new Vector3(x, 0f, 0f);

            HeroUnit h = go.AddComponent<HeroUnit>();
            h.IsHero       = true;
            h.HeroIndex    = heroIndex;
            h.Klass        = k;
            h.FormationPos = formationPos;
            h.Stats        = stats;
            h.Hp           = stats.MaxHp;
            h.Range        = GameDatabase.Hero(k).Range;
            h._anchorX     = x;

            int order = 30 - formationPos;
            h.BuildVisual(battle, SpriteFactory.Hero(k), order, GameConfig.HeroWorldHeight,
                          0.9f, UITheme.BarHp, false);

            // Aset asli Kevin Tanudjaja punya frame jalan dan serang sendiri,
            // dan senjatanya sudah tergambar di tangan pahlawan.
            string key = SpriteFactory.HeroKey(k);
            if (!SpriteFactory.UsesPlaceholderHero(k))
                h.SetFrames(SpriteFactory.Frames(key, "walk"), SpriteFactory.Frames(key, "attack"));

            // Senjata hanya digambar untuk sprite placeholder.
            if (SpriteFactory.UsesPlaceholderHero(k))
            {
                GameObject w = new GameObject("Weapon");
                w.transform.SetParent(h.BodyPivotTransform, false);
                SpriteRenderer wsr = w.AddComponent<SpriteRenderer>();
                wsr.sprite = SpriteFactory.Weapon(k);
                wsr.sortingOrder = order + 1;
                w.transform.localPosition = new Vector3(0.42f, GameConfig.HeroWorldHeight * 0.52f, 0f);
                h._weapon = w.transform;
            }

            List<SkillDef> skills = GameDatabase.SkillsOf(k);
            // Skill dengan cooldown lebih pendek diletakkan lebih dulu agar
            // mendapat prioritas ketika keduanya siap bersamaan.
            skills.Sort(delegate (SkillDef a, SkillDef b) { return a.Cooldown.CompareTo(b.Cooldown); });

            h._skill0 = skills.Count > 0 ? skills[0] : null;
            h._skill1 = skills.Count > 1 ? skills[1] : null;
            h._cd0Max = h._skill0 != null ? stats.EffectiveCooldown(h._skill0.Cooldown) : 0f;
            h._cd1Max = h._skill1 != null ? stats.EffectiveCooldown(h._skill1.Cooldown) : 0f;
            h._cd0    = h._cd0Max;
            h._cd1    = h._cd1Max;

            h.State = HeroState.Idle;
            return h;
        }

        public Transform BodyPivotTransform { get { return BodyPivot; } }

        /// <summary>
        /// Selama Peningkatan Hebat aktif, Pertahanan total Kapitan Jonker
        /// berlipat dua untuk setiap serangan yang mengenainya.
        /// </summary>
        protected override StatBlock DefenseStats
        {
            get
            {
                if (_guardTimer <= 0f) return Stats;
                StatBlock s = Stats;
                s.Armor *= GameDatabase.TankerGuardMultiplier;
                return s;
            }
        }

        // ============================================================
        //  Finite State Machine
        // ============================================================
        protected override void Update()
        {
            base.Update();
            if (IsDead || Battle == null || !Battle.IsRunning)
            {
                Walking = false;
                return;
            }

            float dt = Time.deltaTime;
            TickTimers(dt);
            AnimateWeapon(dt);

            if (_chargeTimer > 0f) { TickCharge(dt); return; }

            // Pahlawan berdiri pada posisi formasinya. Selama tidak ada musuh
            // di dalam jangkauan, tim dianggap terus berjalan maju dan arena
            // yang bergulir, persis seperti Taskbar Heroes. Pahlawan jarak dekat
            // di barisan belakang melangkah maju mendampingi pahlawan terdepan
            // selama ada musuh di dekatnya.
            bool moving = MoveToPost(dt);

            // Tahap bos: selama bos masih masuk arena, barisan hanya berjalan
            // mendatanginya dan belum menyerang.
            if (Battle.InBossIntro)
            {
                _target  = null;
                State    = HeroState.Idle;
                Marching = true;
                Walking  = Battle.WorldScrollSpeed > 0.05f;
                return;
            }

            _target = Battle.NearestEnemy(transform.position, Reach);

            if (_target == null)
            {
                State    = HeroState.Idle;
                Marching = true;
                Walking  = true;
                _windup  = false;
                return;
            }

            Marching = false;
            // Selama barisan masih maju, kaki pahlawan tetap bergerak walau ia
            // sedang menyerang.
            Walking  = moving || Battle.WorldScrollSpeed > 0.05f;
            State    = HeroState.Attack;

            // Frame ancang-ancang tampil sesaat sebelum serangan dilepas, lalu
            // frame pukulan tepat saat serangan mengenai atau tombak dilempar.
            float windup = WindupFor(CurrentAttackInterval());
            if (!_windup && _attackTimer > 0f && _attackTimer <= windup)
            {
                _windup = true;
                PoseWindup(windup);
            }

            if (_attackTimer <= 0f)
            {
                _windup = false;
                DoBasicAttack(_target);
                _attackTimer = CurrentAttackInterval();
                if (_comboLeft > 0) _comboLeft--;
            }
        }

        /// <summary>
        /// Memindahkan pahlawan ke posisi formasi baru. Pahlawan berjalan ke
        /// titik barunya, bukan berpindah seketika, dan urutan gambarnya ikut
        /// disesuaikan supaya pahlawan terdepan tetap tergambar paling depan.
        /// </summary>
        public void SetFormation(int formationPos, float anchorX)
        {
            // Urutan gambar dasar pahlawan adalah 30 dikurangi posisinya.
            int delta = FormationPos - formationPos;
            if (delta != 0)
            {
                SpriteRenderer[] all = GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < all.Length; i++) all[i].sortingOrder += delta;
            }

            FormationPos = formationPos;
            _anchorX     = anchorX;
        }

        /// <summary>
        /// Membawa pahlawan ke titik berdirinya dan mengembalikan true selama
        /// ia masih berjalan. Titik itu biasanya posisi formasinya sendiri,
        /// misalnya setelah Pantang Mundur atau setelah formasi diubah.
        ///
        /// Pahlawan jarak dekat yang tidak berada paling depan tidak akan
        /// pernah menjangkau musuh dari posisinya, sebab jarak antar-posisi
        /// lebih besar daripada jangkauan 1 unit. Selama ada musuh di dekat
        /// pahlawan terdepan, ia melangkah maju dan berdiri tepat di belakang
        /// pahlawan terdepan, lalu ikut menyerang musuh yang dihadapi pahlawan
        /// itu. Begitu musuh habis, ia kembali ke posisinya.
        /// </summary>
        bool MoveToPost(float dt)
        {
            float tujuan = _anchorX;
            _supportReach = 0f;

            HeroUnit depan = Battle.FrontHero();
            if (IsMelee && depan != null && depan != this && !Battle.InBossIntro)
            {
                int urutan = Mathf.Max(1, FormationPos - depan.FormationPos);
                float jarak = GameConfig.SupportGap * urutan;
                float picu  = Range + jarak + GameConfig.SupportTriggerExtra;

                if (Battle.NearestEnemy(depan.transform.position, picu) != null)
                {
                    tujuan = Mathf.Max(_anchorX, depan.transform.position.x - jarak);
                    // Jangkauan ditambah sejauh ia berdiri di belakang pahlawan
                    // terdepan, sehingga yang terjangkau sama dengan musuh di
                    // hadapan pahlawan terdepan.
                    _supportReach = Mathf.Max(0f, depan.transform.position.x - transform.position.x) + 0.15f;
                }
            }

            Vector3 p = transform.position;
            if (Mathf.Abs(p.x - tujuan) < 0.01f) return false;

            p.x = Mathf.MoveTowards(p.x, tujuan, Stats.WorldSpeed * 1.5f * dt);
            transform.position = p;
            return true;
        }

        void TickTimers(float dt)
        {
            if (_attackTimer > 0f) _attackTimer -= dt;
            if (_boostTimer  > 0f) _boostTimer  -= dt;
            if (_guardTimer  > 0f) _guardTimer  -= dt;

            // Pahlawan jarak dekat menahan skillnya sampai ada musuh di dalam
            // jangkauan serangnya. Cooldown tetap habis, tetapi skill baru
            // dilepas saat lawan benar-benar berhadapan dengannya, bukan ke
            // arena kosong. Selama bos masih masuk arena, belum ada yang
            // melepas kemampuan.
            bool mayCast = !Battle.InBossIntro && (!IsMelee || EnemyWithinRange());

            if (_cd0Max > 0f)
            {
                if (_cd0 > 0f) _cd0 -= dt;
                if (_cd0 <= 0f && mayCast) { CastSkill(_skill0); _cd0 = _cd0Max; }
            }
            if (_cd1Max > 0f)
            {
                if (_cd1 > 0f) _cd1 -= dt;
                if (_cd1 <= 0f && mayCast) { CastSkill(_skill1); _cd1 = _cd1Max; }
            }
        }

        /// <summary>Apakah ada musuh hidup di dalam jangkauan serang pahlawan ini.</summary>
        bool EnemyWithinRange()
        {
            return Battle != null && Battle.NearestEnemy(transform.position, Reach) != null;
        }

        float CurrentAttackInterval()
        {
            float spd = Stats.AttackSpeed;
            if (_boostTimer > 0f) spd *= GameDatabase.ThrowerBoostMultiplier;
            if (_comboLeft  > 0)  spd *= GameDatabase.ComboSpeedMultiplier;
            return GameConfig.AttackInterval(spd);
        }

        void AnimateWeapon(float dt)
        {
            if (_weapon == null) return;
            if (_swing > 0f) _swing -= dt * 7f;
            _weapon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp01(_swing) * -75f);
        }

        // ============================================================
        //  Serangan dasar
        // ============================================================
        void DoBasicAttack(Unit target)
        {
            _swing = 1f;
            PlayAttackLunge();
            PoseStrike(StrikeFor(CurrentAttackInterval()));

            if (Klass == HeroClass.Thrower)
            {
                // Sultan Agung melempar tombak dari barisan belakang.
                FireProjectile(SpriteFactory.Spear(), target, Stats.Attack, 22f, 0, 1f);
                AudioManager.PlayArrow();
                return;
            }

            // Kapitan Jonker (parang) dan Sultan Ageng (golok) memukul langsung.
            target.ReceiveAttack(Stats.Attack, Stats, true, this);
            AudioManager.PlaySword();

            // Tebasan golok Sultan Ageng digambar sebagai efek terpisah.
            float h = GameConfig.HeroWorldHeight;
            Battle.SpawnSlash(SpriteFactory.Slash(Klass),
                              transform.position + new Vector3(h * 0.30f, h * 0.42f, 0f),
                              h * 0.85f, 45);
        }

        void FireProjectile(Sprite sprite, Unit target, float rawAttack, float speed, int pierce, float scale)
        {
            Vector2 from = (Vector2)transform.position +
                           new Vector2(0.35f, GameConfig.HeroWorldHeight * 0.55f);
            Vector2 to   = target.BodyCenter;
            Projectile.Spawn(Battle, sprite, from, to - from, speed, rawAttack, Stats,
                             false, pierce, scale, 40, this);
        }

        // ============================================================
        //  Skill otomatis (Tabel 3.7)
        // ============================================================
        void CastSkill(SkillDef def)
        {
            if (def == null || IsDead || Battle == null || !Battle.IsRunning) return;

            Unit target = Battle.NearestEnemy(transform.position, float.MaxValue);
            if (target == null) return;    // tanpa sasaran, skill tidak dilepaskan

            State = HeroState.Skill;
            PlayAttackLunge();
            AudioManager.PlaySkill();

            switch (def.Id)
            {
                case "thrower_boost":
                    _boostTimer = GameDatabase.ThrowerBoostDuration;
                    Battle.ShowFloatingText(transform.position, def.Name, UITheme.Good, true);
                    break;

                case "thrower_pierce":
                    PoseStrike(0.3f);
                    FireProjectile(SpriteFactory.Spear(), target, Stats.Attack, 26f,
                                   GameDatabase.PierceMaxTargets, 1.5f);
                    Battle.ShowFloatingText(transform.position, def.Name, UITheme.Good, true);
                    break;

                case "warrior_charge":
                    _chargeTimer = 0.5f;
                    PoseWindup(0.35f);
                    _chargeHits.Clear();
                    Battle.ShowFloatingText(transform.position, def.Name, UITheme.Gold, true);
                    AudioManager.PlaySword();
                    break;

                case "warrior_combo":
                    _comboLeft   = GameDatabase.ComboHitCount;
                    _attackTimer = 0f;
                    Battle.ShowFloatingText(transform.position, def.Name, UITheme.Gold, true);
                    break;

                case "tanker_guard":
                    _guardTimer = GameDatabase.TankerGuardDuration;
                    Battle.ShowFloatingText(transform.position, def.Name, UITheme.Info, true);
                    break;

                case "tanker_barrage":
                    _comboLeft   = GameDatabase.BarrageHitCount;
                    _attackTimer = 0f;
                    Battle.ShowFloatingText(transform.position, def.Name, UITheme.Gold, true);
                    break;
            }
        }

        /// <summary>Pantang Mundur: menerjang barisan musuh dengan damage x2 Attack.</summary>
        void TickCharge(float dt)
        {
            State   = HeroState.Skill;
            Walking = true;
            _chargeTimer -= dt;

            float dashSpeed = Mathf.Max(8f, Stats.WorldSpeed * 5f);
            Vector3 p = transform.position;
            p.x = Mathf.Min(p.x + dashSpeed * dt, Battle.HalfWidth - 1f);
            transform.position = p;

            List<Unit> enemies = Battle.LivingEnemyUnits();
            for (int i = 0; i < enemies.Count; i++)
            {
                Unit e = enemies[i];
                if (e == null || e.IsDead || _chargeHits.Contains(e)) continue;
                if (Mathf.Abs(e.transform.position.x - p.x) > 0.8f) continue;

                _chargeHits.Add(e);
                e.ReceiveAttack(Stats.Attack * GameDatabase.WarriorChargeMult, Stats, true, this);
            }

            if (_chargeTimer <= 0f) _chargeHits.Clear();
        }

        // ============================================================
        //  Kematian
        // ============================================================
        protected override void Die()
        {
            IsDead  = true;
            Walking = false;
            State   = HeroState.Dead;

            // Pahlawan yang gugur disembunyikan sepenuhnya dari arena.
            HideVisual();

            AudioManager.PlayHeroDown();
            if (Battle != null) Battle.OnHeroDied(this);
        }
    }
}
