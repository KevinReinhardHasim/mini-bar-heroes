using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Bos stage ke-10. Satu tipe mekanik dengan tiga wujud, satu untuk tiap
    /// babak Batavia (Jan Pieterszoon Coen, François Tack, dan Johannes Camphuys).
    ///
    /// Bos menyerang dari jarak jauh dan tidak pernah berpindah tempat. FSM-nya
    /// memiliki lima state: Entrance, Assess, Basic Attack, Ledakan, dan Dead.
    /// State Assess mengevaluasi ulang prioritas aksi setiap 0,5 detik dengan
    /// urutan Ledakan lalu serangan dasar. Serangan dasarnya satu kali tiap
    /// 2,5 detik: bos memainkan frame serangnya dan pahlawan sasarannya
    /// berkilat, tanpa proyektil.
    /// </summary>
    public class BossUnit : Unit
    {
        public int       Dungeon;
        public string    BossName;
        public BossState State { get; private set; }

        float _entrance = GameConfig.BossEntranceTime;
        float _taunt    = -1f;          // di bawah nol berarti gertakan belum dimulai
        bool  _heroesArrived;
        float _assessTimer;
        float _attackTimer;
        float _cdLedakan;
        float _ledakanDamage;
        bool  _casting;
        Sprite[] _ultimate = new Sprite[0];

        /// <summary>Jangkauan pahlawan terhadap bos diukur dari tepi badannya.</summary>
        public override float ReachAllowance { get { return BodyHalfSize.x; } }

        /// <summary>Tepi badan bos suatu babak, dihitung sebelum bosnya muncul.</summary>
        public static float ReachAllowanceFor(int dungeon)
        {
            return BodyHalfWidthFor(SpriteFactory.Boss(dungeon), GameConfig.BossWorldHeight);
        }

        /// <summary>Menyala setelah bos selesai masuk dan menggertak.</summary>
        public bool IntroDone { get; private set; }

        /// <summary>Dipanggil arena ketika barisan pahlawan sudah tiba di hadapan bos.</summary>
        public void NotifyHeroesArrived() { _heroesArrived = true; }

        /// <summary>Tepi badan Mr Rius, dihitung sebelum ia muncul.</summary>
        public static float ReachAllowanceRius()
        {
            return BodyHalfWidthFor(SpriteFactory.BossRius(), GameConfig.BossWorldHeight);
        }

        /// <summary>
        /// Mr Rius, bos rahasia easter egg GameDev (2026-12-02). Mekaniknya sama
        /// dengan bos lain (serangan dasar dan Ledakan), dengan gambar boss_rius
        /// dan atribut dari DamageMath.MrRiusStats.
        /// </summary>
        public static BossUnit SpawnRius(BattleManager battle, StatBlock stats, float ledakanDamage, float x)
        {
            GameObject go = new GameObject("Boss_MrRius");
            go.transform.SetParent(battle.UnitRoot, false);
            go.transform.position = new Vector3(x, 0f, 0f);

            BossUnit b = go.AddComponent<BossUnit>();
            b.IsHero   = false;
            b.Dungeon  = GameConfig.DungeonCount;
            b.BossName = GameConfig.MrRiusNama;
            b.Stats    = stats;
            b.Hp       = stats.MaxHp;
            b.Range    = GameConfig.RangeBoss;
            b._ledakanDamage = ledakanDamage;
            b._cdLedakan     = GameConfig.BossLedakanCd;

            b.BuildVisual(battle, SpriteFactory.BossRius(), 25,
                          GameConfig.BossWorldHeight, 1.6f, UITheme.BarBoss, true, false);

            Sprite[] attack = SpriteFactory.Frames(GameConfig.MrRiusArt, "attack");
            b.SetFrames(new Sprite[0], attack);
            b._ultimate = SpriteFactory.Frames(GameConfig.MrRiusArt, "ultimate");
            if (b._ultimate.Length == 0) b._ultimate = attack;

            b.State = BossState.Entrance;
            return b;
        }

        public static BossUnit Spawn(BattleManager battle, int dungeon, StatBlock stats,
                                     float ledakanDamage, float x)
        {
            GameObject go = new GameObject("Boss_D" + dungeon);
            go.transform.SetParent(battle.UnitRoot, false);
            go.transform.position = new Vector3(x, 0f, 0f);

            BossUnit b = go.AddComponent<BossUnit>();
            b.IsHero   = false;
            b.Dungeon  = dungeon;
            b.BossName = GameConfig.BossNames[Mathf.Clamp(dungeon - 1, 0, 2)];
            b.Stats    = stats;
            b.Hp       = stats.MaxHp;
            b.Range    = GameConfig.RangeBoss;
            b._ledakanDamage = ledakanDamage;
            b._cdLedakan     = GameConfig.BossLedakanCd;

            // Bilah HP bos ditampilkan pada chip HUD, bukan di atas kepalanya,
            // agar tidak menabrak pita HUD di bagian atas arena.
            b.BuildVisual(battle, SpriteFactory.Boss(dungeon), 25,
                          GameConfig.BossWorldHeight, 1.6f, UITheme.BarBoss, true, false);

            // Bos babak yang belum punya gambar meminjam gambar bos babak 1.
            // Bos yang tidak punya frame Ledakan memakai frame serangnya.
            string art = SpriteFactory.BossArtKey(dungeon);
            if (art != null)
            {
                Sprite[] attack = SpriteFactory.Frames(art, "attack");
                b.SetFrames(new Sprite[0], attack);
                b._ultimate = SpriteFactory.Frames(art, "ultimate");
                if (b._ultimate.Length == 0) b._ultimate = attack;
            }

            b.State = BossState.Entrance;
            return b;
        }

        protected override void Update()
        {
            base.Update();
            if (IsDead || Battle == null || !Battle.IsRunning) return;

            float dt = Time.deltaTime;

            // ── Entrance ────────────────────────────────────────────
            if (State == BossState.Entrance)
            {
                // 1. Bos membesar dari kejauhan sementara barisan berjalan mendekat.
                if (_entrance > 0f)
                {
                    _entrance -= dt;
                    float k = Mathf.Clamp01(1f - _entrance / GameConfig.BossEntranceTime);
                    transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, k));
                    return;
                }

                // 2. Menunggu barisan pahlawan tiba di hadapannya.
                transform.localScale = Vector3.one;
                if (!_heroesArrived) return;

                // 3. Gerakan menggertak: tubuhnya dua kali meninggi lalu mereda,
                //    baru kemudian pertarungan dimulai.
                if (_taunt < 0f)
                {
                    _taunt = GameConfig.BossTauntTime;
                    AudioManager.PlaySkill();
                }

                _taunt -= dt;
                float t     = Mathf.Clamp01(1f - _taunt / GameConfig.BossTauntTime);
                float pulse = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * (1f - t * 0.5f);
                transform.localScale = new Vector3(1f + 0.10f * pulse, 1f + 0.22f * pulse, 1f);
                if (_taunt > 0f) return;

                transform.localScale = Vector3.one;
                IntroDone    = true;
                State        = BossState.Assess;
                _assessTimer = 0f;
            }

            if (_attackTimer > 0f) _attackTimer -= dt;
            if (_cdLedakan   > 0f) _cdLedakan   -= dt;

            if (_casting) return;

            // ── Assess: dievaluasi setiap 0,5 detik ─────────────────
            _assessTimer -= dt;
            if (_assessTimer > 0f) return;
            _assessTimer = GameConfig.BossAssessInterval;

            State = BossState.Assess;

            // Prioritas 1: Ledakan.
            if (_cdLedakan <= 0f)
            {
                _cdLedakan = GameConfig.BossLedakanCd;
                StartCoroutine(CastLedakan());
                return;
            }

            // Prioritas 2: serangan dasar.
            Unit target = Battle.NearestHero(transform.position);
            if (target == null) return;

            State = BossState.BasicAttack;
            if (_attackTimer <= 0f)
            {
                StartCoroutine(BasicAttack(target));
                _attackTimer = GameConfig.AttackInterval(Stats.AttackSpeed);
            }
        }

        /// <summary>
        /// Serangan dasar: ancang-ancang sesaat, lalu frame pukulan dan
        /// kerusakan langsung pada pahlawan sasaran yang ikut berkilat.
        /// </summary>
        IEnumerator BasicAttack(Unit target)
        {
            float interval = GameConfig.AttackInterval(Stats.AttackSpeed);
            float windup   = WindupFor(interval);

            PoseWindup(windup);
            yield return new WaitForSeconds(windup);
            if (IsDead || Battle == null || !Battle.IsRunning) yield break;

            // Sasaran yang gugur selama ancang-ancang diganti pahlawan terdekat.
            if (target == null || target.IsDead) target = Battle.NearestHero(transform.position);
            if (target == null) yield break;

            PlayAttackLunge();
            PoseStrike(StrikeFor(interval));
            target.ReceiveAttack(Stats.Attack, Stats, true, this);
            Battle.SpawnHitFlash(target.BodyCenter);
            AudioManager.PlayEnemyHit();
        }

        /// <summary>
        /// Ledakan: damage tetap 500 pada area di sekitar barisan pahlawan,
        /// cooldown 10 detik. Nilainya sama pada seluruh tingkat kesulitan dan
        /// tetap dikurangi Pertahanan pahlawan.
        /// </summary>
        IEnumerator CastLedakan()
        {
            _casting = true;
            State = BossState.Ledakan;

            Unit target = Battle.NearestHero(transform.position);
            Vector3 center = target != null
                ? target.transform.position
                : transform.position + new Vector3(-6f, 0f, 0f);

            GameObject warn = Battle.SpawnLedakanWarning(
                center + new Vector3(0f, GameConfig.HeroWorldHeight * 0.5f, 0f),
                GameConfig.BossLedakanRadius);

            // Frame Ledakan pertama selama peringatan, frame kedua saat meledak.
            if (_ultimate.Length > 0) HoldPose(_ultimate[0], 1.0f);

            Battle.ShowFloatingText(transform.position + new Vector3(0f, 0.4f, 0f),
                                    "LEDAKAN", new Color(1f, 0.55f, 0.3f), true);

            yield return new WaitForSeconds(0.9f);

            if (warn != null) Destroy(warn);

            if (!IsDead && Battle != null && Battle.IsRunning)
            {
                float damage = _ledakanDamage;
                List<Unit> heroes = Battle.LivingHeroUnits();
                for (int i = 0; i < heroes.Count; i++)
                {
                    Unit h = heroes[i];
                    if (h == null || h.IsDead) continue;
                    if (Mathf.Abs(h.transform.position.x - center.x) > GameConfig.BossLedakanRadius) continue;
                    h.ReceiveAttack(damage, Stats, false, this);
                }

                Battle.SpawnBlast(center + new Vector3(0f, GameConfig.HeroWorldHeight * 0.5f, 0f),
                                  GameConfig.BossLedakanRadius);
                AudioManager.PlayExplosion();
                if (_ultimate.Length > 0) HoldPose(_ultimate[_ultimate.Length - 1], 0.45f);
            }

            State = BossState.Assess;
            _casting = false;
        }

        protected override void Die()
        {
            IsDead = true;
            State  = BossState.Dead;

            if (Bar != null) Bar.SetVisible(false);
            if (Body != null) Body.color = new Color(0.42f, 0.40f, 0.45f, 0.6f);

            AudioManager.PlayExplosion();
            if (Battle != null)
            {
                Battle.SpawnBlast(transform.position + new Vector3(0f, GameConfig.BossWorldHeight * 0.4f, 0f),
                                  GameConfig.BossLedakanRadius * 0.7f);
                Battle.OnEnemyKilled(this, true);
            }
            Destroy(gameObject, 0.7f);
        }
    }
}
