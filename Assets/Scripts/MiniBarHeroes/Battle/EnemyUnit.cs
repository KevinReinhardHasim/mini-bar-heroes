using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Musuh reguler. Perilakunya diatur FSM sederhana sesuai Gambar 3.15:
    /// Spawn (muncul dari sisi kanan), Advance (berjalan menuju pahlawan hidup
    /// terdekat), Attack (kontak fisik pada jangkauan 1 unit atau menembakkan
    /// proyektil pada jangkauan 6 unit), dan Dead.
    /// </summary>
    public class EnemyUnit : Unit
    {
        public EnemyClass Klass;
        public int        Variant;
        public EnemyState State { get; private set; }

        float _attackTimer;
        float _spawnTimer = 0.2f;
        float _rangeOffset;
        Unit  _target;
        Transform _weapon;
        float _swing;
        bool  _windup;

        /// <summary>
        /// Rona varian kedua tiap kelas musuh. Aset asli hanya punya satu
        /// gambar per kelas, jadi varian kedua dibedakan lewat warnanya.
        /// </summary>
        public static Color VariantTint(EnemyClass cls)
        {
            return cls == EnemyClass.Melee ? new Color(1f, 0.86f, 0.60f)    // keemasan
                                           : new Color(0.80f, 1f, 0.74f);   // hijau zaitun
        }

        public static EnemyUnit Spawn(BattleManager battle, EnemyClass cls, int variant,
                                      StatBlock stats, float x)
        {
            GameObject go = new GameObject("Enemy_" + cls + "_" + variant);
            go.transform.SetParent(battle.UnitRoot, false);
            go.transform.position = new Vector3(x, 0f, 0f);

            EnemyUnit e = go.AddComponent<EnemyUnit>();
            e.IsHero  = false;
            e.Klass   = cls;
            e.Variant = variant;
            e.Stats   = stats;
            e.Hp      = stats.MaxHp;
            e.Range   = cls == EnemyClass.Melee ? GameConfig.RangeEnemyMelee
                                                : GameConfig.RangeEnemyRanged;

            // Sedikit variasi jarak berhenti agar musuh tidak menumpuk di satu titik.
            e._rangeOffset = cls == EnemyClass.Melee
                ? Random.Range(0f, 0.5f)
                : Random.Range(0f, 2.2f);

            // Babak yang belum punya gambar musuh sendiri meminjam gambar babak 1.
            string art = SpriteFactory.EnemyArtKey(cls, battle.Dungeon);
            e.BuildVisual(battle, SpriteFactory.Enemy(cls, variant, battle.Dungeon), 20,
                          GameConfig.EnemyWorldHeight, 0.62f, UITheme.BarHp, true);

            if (art != null)
            {
                e.SetFrames(SpriteFactory.Frames(art, "walk"), SpriteFactory.Frames(art, "attack"));
                if (variant == 1) e.SetBodyColor(VariantTint(cls));
                e.State = EnemyState.Spawn;
                return e;
            }

            GameObject w = new GameObject("Weapon");
            w.transform.SetParent(e.BodyPivotTransform, false);
            SpriteRenderer wsr = w.AddComponent<SpriteRenderer>();
            wsr.sprite = SpriteFactory.EnemyWeapon(cls);
            wsr.sortingOrder = 21;
            w.transform.localPosition = new Vector3(-0.34f, GameConfig.EnemyWorldHeight * 0.5f, 0f);
            e._weapon = w.transform;

            e.State = EnemyState.Spawn;
            return e;
        }

        public Transform BodyPivotTransform { get { return BodyPivot; } }

        protected override void Update()
        {
            base.Update();
            if (IsDead || Battle == null || !Battle.IsRunning)
            {
                Walking = false;
                return;
            }

            float dt = Time.deltaTime;
            if (_attackTimer > 0f) _attackTimer -= dt;
            if (_swing > 0f) _swing -= dt * 7f;
            if (_weapon != null)
                _weapon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp01(_swing) * 75f);

            if (State == EnemyState.Spawn)
            {
                _spawnTimer -= dt;
                Walking = true;
                Walk(dt);
                if (_spawnTimer > 0f) return;
                State = EnemyState.Advance;
            }

            _target = Battle.NearestHero(transform.position);
            if (_target == null)
            {
                State   = EnemyState.Advance;
                Walking = true;
                Walk(dt);
                return;
            }

            float dist = Mathf.Abs(_target.transform.position.x - transform.position.x);
            if (dist > Range + _rangeOffset)
            {
                State   = EnemyState.Advance;
                Walking = true;
                _windup = false;
                Walk(dt);
                return;
            }

            Walking = false;
            State   = EnemyState.Attack;

            float interval = GameConfig.AttackInterval(Stats.AttackSpeed);
            if (!_windup && _attackTimer > 0f && _attackTimer <= WindupFor(interval))
            {
                _windup = true;
                PoseWindup(WindupFor(interval));
            }

            if (_attackTimer <= 0f)
            {
                _windup = false;
                DoAttack(_target);
                _attackTimer = interval;
            }
        }

        /// <summary>
        /// Musuh berjalan ke kiri dengan Movement Speed miliknya sendiri.
        /// Perpindahan akibat gulir arena ditambahkan oleh BattleManager,
        /// sehingga kedua gerakan tidak terhitung dua kali.
        /// </summary>
        void Walk(float dt)
        {
            Vector3 p = transform.position;
            p.x -= Stats.WorldSpeed * dt;
            transform.position = p;
        }

        void DoAttack(Unit target)
        {
            _swing = 1f;
            PlayAttackLunge();
            PoseStrike(StrikeFor(GameConfig.AttackInterval(Stats.AttackSpeed)));

            if (Klass == EnemyClass.Melee)
            {
                target.ReceiveAttack(Stats.Attack, Stats, false, this);
                AudioManager.PlayEnemyHit();
            }
            else
            {
                Vector2 from = (Vector2)transform.position +
                               new Vector2(-0.3f, GameConfig.EnemyWorldHeight * 0.5f);
                Vector2 to   = target.BodyCenter;
                Projectile.Spawn(Battle, SpriteFactory.Bolt(), from, to - from, 16f,
                                 Stats.Attack, Stats, true, 0, 1f, 39, this);
                AudioManager.PlayEnemyShot();
            }
        }

        protected override void Die()
        {
            IsDead  = true;
            Walking = false;
            State   = EnemyState.Dead;

            if (Bar != null) Bar.SetVisible(false);
            AudioManager.PlayEnemyDown();
            if (Battle != null)
            {
                Battle.SpawnDeathPuff(transform.position + new Vector3(0f, GameConfig.EnemyWorldHeight * 0.45f, 0f));
                Battle.OnEnemyKilled(this, false);
            }
            Destroy(gameObject, 0.02f);
        }
    }
}
