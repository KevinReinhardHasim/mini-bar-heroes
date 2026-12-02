using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Pengendali satu sesi pertarungan: penempatan pahlawan sesuai Formation,
    /// penjadwalan kemunculan musuh sesuai kuota stage, pemberian hadiah
    /// (Gold, Experience, Peti Harta), serta penentuan menang atau kalah.
    ///
    /// Ketika seluruh pahlawan sedang berada pada state Idle (tidak ada musuh
    /// dalam jangkauan), arena bergulir sehingga terasa seperti tim pahlawan
    /// berjalan maju dan musuh berikutnya mendekat lebih cepat.
    /// </summary>
    public class BattleManager : MonoBehaviour
    {
        public Camera    Cam;
        public ArenaView Arena;
        public Transform UnitRoot, ProjectileRoot, EffectRoot;

        public float HalfWidth { get; private set; }
        public float TopY      { get; private set; }
        public float BottomY   { get; private set; }

        public int        Dungeon     { get; private set; }
        public int        Stage       { get; private set; }
        public Difficulty Diff        { get; private set; }
        public bool       IsBossStage { get; private set; }
        public bool       IsRunning   { get; private set; }

        /// <summary>
        /// Tahap rahasia easter egg GameDev: melawan Mr Rius lewat Portal Rahasia
        /// (2026-12-02). Kemajuan kampanye tidak ikut berubah.
        /// </summary>
        public bool       IsSecretStage { get; private set; }

        public int  QuotaTotal     { get; private set; }
        public int  KillsThisStage { get; private set; }
        public long GoldThisStage  { get; private set; }
        public long ExpThisStage   { get; private set; }
        public int  ChestsThisStage{ get; private set; }

        public BossUnit Boss { get; private set; }

        /// <summary>Kecepatan gulir arena saat ini (unit per detik).</summary>
        public float WorldScrollSpeed { get; private set; }

        readonly List<HeroUnit> _heroes  = new List<HeroUnit>();
        readonly List<Unit>     _enemies = new List<Unit>();
        readonly List<Unit>     _tmpHeroes  = new List<Unit>();
        readonly List<Unit>     _tmpEnemies = new List<Unit>();

        int   _spawnedCount;
        float _spawnTimer;
        bool  _resolved;

        PlayerProfile _profile;

        public event Action OnStageCleared;
        public event Action OnDefeat;
        public event Action OnProfileChanged;
        public event Action OnInventoryFull;

        /// <summary>Batu Segel GameDev baru saja jatuh (easter egg, 2026-12-02).</summary>
        public event Action OnSecretSealFound;

        /// <summary>Ikon koin di kotak Emas HUD, tujuan koin jatuhan musuh.</summary>
        public RectTransform CoinTarget { get; set; }

        /// <summary>Dipanggil dengan jumlah Emas ketika koin jatuhan tiba di HUD.</summary>
        public Action<int> CoinArrived { get; set; }

        public IList<HeroUnit> HeroUnits { get { return _heroes; } }

        /// <summary>Jumlah musuh yang sedang hidup di arena.</summary>
        public int EnemyCount { get { return _enemies.Count; } }

        // ============================================================
        //  Penyiapan
        // ============================================================
        public void Setup(Camera cam, PlayerProfile profile)
        {
            Cam = cam;
            _profile = profile;
            if (UnitRoot != null) { RecalculateBounds(); return; }

            UnitRoot       = NewRoot("Units");
            ProjectileRoot = NewRoot("Projectiles");
            EffectRoot     = NewRoot("Effects");

            bool madeArena;
            GameObject arenaGo = SceneTree.Acquire(transform, "Arena", out madeArena);
            Arena = SceneTree.Comp<ArenaView>(arenaGo);

            RecalculateBounds();
        }

        public void SetProfile(PlayerProfile profile) { _profile = profile; }

        Transform NewRoot(string name)
        {
            bool made;
            GameObject go = SceneTree.Acquire(transform, name, out made);
            return go.transform;
        }

        public void RecalculateBounds()
        {
            if (Cam == null) return;
            float half = Cam.orthographicSize;
            HalfWidth = half * Cam.aspect;
            BottomY   = Cam.transform.position.y - half;
            TopY      = Cam.transform.position.y + half;
        }

        /// <summary>
        /// Menggeser kamera agar garis pijak dungeon ini berada tepat di y = 0.
        /// Dungeon dengan aset lantai sendiri memiliki pita lantai lebih tinggi
        /// daripada dungeon yang garis tanahnya sudah tergambar pada panorama.
        /// </summary>
        public void ApplyGroundLine(int dungeon)
        {
            if (Cam == null) return;
            float groundUnits = ArenaView.GroundPixelsFor(dungeon) / GameConfig.PixelsPerUnit;
            Cam.transform.position = new Vector3(0f,
                GameConfig.ArenaWorldHeight * 0.5f - groundUnits, -10f);
            RecalculateBounds();
        }

        // ============================================================
        //  Siklus stage
        // ============================================================
        public void StartStage(int dungeon, int stage, Difficulty diff)
        {
            BeginStage(dungeon, stage, diff, false);
        }

        /// <summary>
        /// Tahap rahasia Mr Rius (2026-12-02): satu bos tanpa musuh biasa,
        /// berlatar Babak 3 tingkat Sulit.
        /// </summary>
        public void StartSecretStage()
        {
            BeginStage(GameConfig.DungeonCount, GameConfig.BossStageIndex, Difficulty.Hard, true);
        }

        void BeginStage(int dungeon, int stage, Difficulty diff, bool secret)
        {
            Clear();
            ApplyGroundLine(dungeon);

            Dungeon     = Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount);
            Stage       = Mathf.Clamp(stage, 1, GameConfig.StagesPerDungeon);
            Diff        = diff;
            IsSecretStage = secret;
            IsBossStage = Stage == GameConfig.BossStageIndex;

            QuotaTotal      = GameConfig.EnemyQuota(Dungeon, Stage, Diff);
            KillsThisStage  = 0;
            GoldThisStage   = 0;
            ExpThisStage    = 0;
            ChestsThisStage = 0;
            _spawnedCount   = 0;
            _spawnTimer     = GameConfig.SpawnInterval;
            _resolved       = false;
            WorldScrollSpeed = 0f;

            Arena.Build(Dungeon, HalfWidth, TopY, BottomY);

            SpawnHeroes();

            if (IsBossStage)
            {
                SpawnBoss();
            }
            else
            {
                // Beberapa musuh sudah berada di arena saat stage dimulai agar
                // pertarungan langsung terlihat, seperti pada Taskbar Heroes.
                int opening = Mathf.Min(GameConfig.OpeningEnemies, QuotaTotal);
                for (int i = 0; i < opening; i++)
                    SpawnRegularEnemy(HalfWidth * (0.30f + 0.28f * i));
            }

            IsRunning = true;
        }

        // Titik berdiri posisi 1, 2, dan 3 dalam unit dari tengah arena. Dulu
        // dihitung sebagai pecahan lebar arena; sejak arena dipersempit menjadi
        // 690 px (2026-11-06) jaraknya tetap supaya pahlawan tidak berdempetan.
        static readonly float[] AnchorUnits = { 0.3f, -1.4f, -3.1f };

        // Geseran barisan untuk tahap bos, dihitung sekali saat tahap dimulai.
        float _formationShift;

        void SpawnHeroes()
        {
            // Barisan pahlawan berdiri di sekitar tengah arena; musuh datang
            // dari kanan sehingga pertarungan berlangsung di tengah pita.
            _formationShift = 0f;

            if (IsBossStage)
            {
                // Pahlawan terdepan berakhir tepat di batas jangkauannya
                // terhadap titik berdiri akhir bos. Bos sendiri muncul lebih
                // jauh, sehingga barisan berjalan mendatanginya lebih dulu.
                int frontHero    = _profile.HeroAtPosition(0);
                HeroClass fk     = (HeroClass)_profile.heroes[frontHero].heroClass;
                float frontRange = GameDatabase.Hero(fk).Range;

                float reach = IsSecretStage ? BossUnit.ReachAllowanceRius()
                                            : BossUnit.ReachAllowanceFor(Dungeon);
                _formationShift = (BossRestX - frontRange - reach) - BaseAnchor(0);
            }

            for (int pos = 0; pos < GameConfig.HeroCount; pos++)
            {
                int heroIndex = _profile.HeroAtPosition(pos);
                HeroClass k   = (HeroClass)_profile.heroes[heroIndex].heroClass;
                StatBlock st  = _profile.ComputeStats(heroIndex);

                HeroUnit h = HeroUnit.Spawn(this, heroIndex, k, st, pos, AnchorFor(pos));
                _heroes.Add(h);
            }
        }

        float BaseAnchor(int pos)
        {
            return AnchorUnits[Mathf.Clamp(pos, 0, AnchorUnits.Length - 1)];
        }

        /// <summary>Titik berdiri pahlawan pada posisi formasi tertentu.</summary>
        public float AnchorFor(int pos)
        {
            return Mathf.Max(-HalfWidth + 1.2f, BaseAnchor(pos) + _formationShift);
        }

        /// <summary>
        /// Menata ulang barisan di arena sesuai formasi terbaru tanpa mengulang
        /// tahap. Setiap pahlawan berjalan ke titik barunya, sedangkan aturan
        /// gulir arena tetap sama: barisan berhenti hanya ketika pahlawan yang
        /// kini paling depan sudah dapat menyerang.
        /// </summary>
        public void ApplyFormation()
        {
            for (int pos = 0; pos < GameConfig.HeroCount; pos++)
            {
                int heroIndex = _profile.HeroAtPosition(pos);
                for (int i = 0; i < _heroes.Count; i++)
                {
                    HeroUnit h = _heroes[i];
                    if (h != null && h.HeroIndex == heroIndex)
                        h.SetFormation(pos, AnchorFor(pos));
                }
            }
        }

        /// <summary>Titik berdiri akhir bos, sedikit di kanan tengah arena.</summary>
        public float BossRestX { get { return HalfWidth * 0.30f; } }

        /// <summary>
        /// Titik munculnya bos, lebih jauh dari titik berdiri akhirnya. Selisih
        /// jaraknya ditempuh lewat gulir arena, sehingga pahlawan terlihat
        /// berjalan mendatangi bos.
        /// </summary>
        public float BossSpawnX { get { return BossRestX + GameConfig.BossApproachGap; } }

        /// <summary>
        /// Menyala sejak tahap bos dimulai sampai bos selesai masuk dan
        /// menggertak. Selama itu barisan hanya berjalan dan belum ada yang
        /// menyerang.
        /// </summary>
        public bool InBossIntro
        {
            get { return IsBossStage && Boss != null && !Boss.IsDead && !Boss.IntroDone; }
        }

        void SpawnBoss()
        {
            if (IsSecretStage)
            {
                Boss = BossUnit.SpawnRius(this, DamageMath.MrRiusStats(), GameConfig.MrRiusLedakan, BossSpawnX);
                _enemies.Add(Boss);
                return;
            }

            StatBlock st = DamageMath.BossStats(Dungeon, Stage, Diff);
            Boss = BossUnit.Spawn(this, Dungeon, st, GameConfig.BossLedakanDamage, BossSpawnX);
            _enemies.Add(Boss);
        }

        void SpawnRegularEnemy(float x)
        {
            // Empat varian muncul dengan peluang sama (25% masing-masing),
            // sehingga perbandingan melee : ranged tetap 50% : 50%.
            int roll = _spawnedCount % 4;
            EnemyClass cls = roll < 2 ? EnemyClass.Melee : EnemyClass.Ranged;
            int variant    = roll % 2;

            StatBlock st = DamageMath.EnemyStats(Dungeon, Stage, Diff);
            EnemyUnit e = EnemyUnit.Spawn(this, cls, variant, st, x);
            _enemies.Add(e);
            _spawnedCount++;
        }

        public void Clear()
        {
            IsRunning = false;
            _heroes.Clear();
            _enemies.Clear();
            Boss = null;
            WorldScrollSpeed = 0f;

            ClearChildren(UnitRoot);
            ClearChildren(ProjectileRoot);
            ClearChildren(EffectRoot);
        }

        static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
                SceneTree.Kill(t.GetChild(i).gameObject);
        }

        // ============================================================
        //  Pembaruan tiap frame
        // ============================================================
        void Update()
        {
            if (!IsRunning) return;

            PruneDead();
            UpdateScroll();

            if (!IsBossStage && _spawnedCount < QuotaTotal &&
                _enemies.Count < GameConfig.MaxAliveEnemies)
            {
                _spawnTimer -= Time.deltaTime;
                if (_spawnTimer <= 0f)
                {
                    SpawnRegularEnemy(HalfWidth + UnityEngine.Random.Range(0.6f, 2.4f));
                    _spawnTimer = GameConfig.SpawnInterval;
                }
            }

            if (_resolved) return;

            bool anyHeroAlive = false;
            for (int i = 0; i < _heroes.Count; i++)
                if (_heroes[i] != null && !_heroes[i].IsDead) { anyHeroAlive = true; break; }

            if (!anyHeroAlive) { Resolve(false); return; }

            if (IsBossStage)
            {
                if (Boss == null || Boss.IsDead) Resolve(true);
            }
            else if (KillsThisStage >= QuotaTotal)
            {
                Resolve(true);
            }
        }

        /// <summary>
        /// Arena bergulir hanya ketika seluruh pahlawan hidup sedang berjalan
        /// (state Idle), sehingga gerakan terasa menyatu dengan latar belakang.
        /// </summary>
        /// <summary>
        /// Tim pahlawan terus berjalan maju selama tidak ada musuh di dalam
        /// jangkauan siapa pun. Perjalanan itu diwujudkan dengan menggulir
        /// arena: latar dan lantai bergerak ke kiri, dan seluruh musuh ikut
        /// terbawa sehingga terlihat didatangi. Begitu ada musuh yang masuk
        /// jangkauan, semuanya berhenti dan pertarungan dimulai.
        /// </summary>
        void UpdateScroll()
        {
            float speedSum = 0f;
            int   alive = 0;
            HeroUnit front = null;

            for (int i = 0; i < _heroes.Count; i++)
            {
                HeroUnit h = _heroes[i];
                if (h == null || h.IsDead) continue;
                alive++;
                speedSum += h.Stats.WorldSpeed;

                // Pahlawan terdepan adalah yang paling dekat dengan musuh.
                if (front == null || h.transform.position.x > front.transform.position.x)
                    front = h;
            }

            // Barisan hanya berhenti ketika pahlawan terdepan sudah dapat
            // menyerang. Pahlawan jarak jauh di belakangnya tetap menembak
            // sambil ikut berjalan, seperti pada Taskbar Heroes.
            bool engaged = front != null && !front.Marching;

            // Tahap bos: barisan berjalan mendatangi bos sampai pahlawan terdepan
            // tepat di batas jangkauannya. Jarak pengereman ikut dihitung supaya
            // gulir berhenti pas dan bos tidak kebablasan menempel ke pahlawan.
            if (InBossIntro && front != null)
            {
                float dist    = Boss.transform.position.x - front.transform.position.x - Boss.ReachAllowance;
                float brake   = WorldScrollSpeed * WorldScrollSpeed / (2f * 5f);
                bool  arrived = dist <= front.Range + brake;

                if (arrived) Boss.NotifyHeroesArrived();
                engaged = arrived;
            }

            float target = 0f;
            if (alive > 0 && !engaged)
            {
                float avg = speedSum / alive;
                target = Mathf.Max(GameConfig.MarchSpeedMin, avg * GameConfig.MarchSpeedFactor);
            }

            WorldScrollSpeed = Mathf.MoveTowards(WorldScrollSpeed, target, Time.deltaTime * 5f);
            if (Arena != null) Arena.SetScrollSpeed(WorldScrollSpeed);

            // Seluruh musuh, termasuk bos yang diam di tempat, ikut terbawa
            // gulir arena supaya jaraknya terhadap pahlawan benar-benar mengecil.
            if (WorldScrollSpeed > 0.001f)
            {
                float shift = WorldScrollSpeed * Time.deltaTime;
                for (int i = 0; i < _enemies.Count; i++)
                {
                    Unit e = _enemies[i];
                    if (e == null || e.IsDead) continue;
                    Vector3 p = e.transform.position;
                    p.x -= shift;
                    e.transform.position = p;
                }
            }
        }

        void PruneDead()
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
                if (_enemies[i] == null || _enemies[i].IsDead) _enemies.RemoveAt(i);
        }

        void Resolve(bool victory)
        {
            _resolved = true;
            IsRunning = false;
            WorldScrollSpeed = 0f;
            if (Arena != null) Arena.SetScrollSpeed(0f);

            if (victory && IsSecretStage)
            {
                // Mr Rius tidak termasuk kampanye: tahap 3-10 tidak ikut ditandai selesai.
                _profile.mrRiusKalah = true;
                SaveSystem.Save(_profile);
                if (OnStageCleared != null) OnStageCleared();
            }
            else if (victory)
            {
                _profile.SetCleared(Diff, Dungeon, Stage);
                _profile.RefreshDifficultyUnlock();
                SaveSystem.Save(_profile);
                if (OnStageCleared != null) OnStageCleared();
            }
            else
            {
                SaveSystem.Save(_profile);
                if (OnDefeat != null) OnDefeat();
            }
        }

        // ============================================================
        //  Callback dari unit
        // ============================================================
        public void OnHeroDied(HeroUnit h) { /* diperiksa pada Update */ }

        /// <summary>
        /// Memberikan Batu Segel GameDev (easter egg, 2026-12-02). Batunya
        /// langsung masuk Tas walau Tas penuh, lalu GameApp membuka jendela
        /// Temuan Rahasia.
        /// </summary>
        public void BeriBatuGameDev(Vector3 pos)
        {
            if (_profile.batuGameDev) return;
            _profile.BeriBatuGameDev();
            ShowFloatingText(pos + new Vector3(0f, 0.5f, 0f), "BATU RAHASIA!", new Color(0.55f, 1f, 0.7f), true);
            AudioManager.PlayChest();
            SaveSystem.Save(_profile);
            if (OnSecretSealFound != null) OnSecretSealFound();
        }

        public void OnEnemyKilled(Unit enemy, bool isBoss)
        {
            KillsThisStage++;

            int drop = GameConfig.DifficultyDrop[(int)Diff];
            HeroUnit killer = enemy.LastAttacker as HeroUnit;
            GrantReward(drop, drop, killer);
            SpawnRewardDrops(enemy.transform.position, drop, killer);

            // Easter egg GameDev: Batu Segel GameDev hanya jatuh di tahap 3-3
            // Sulit, sekali seumur simpanan, dengan peluang 1/10 Batu Segel biasa.
            if (!IsSecretStage && !isBoss && !_profile.batuGameDev &&
                Dungeon == GameConfig.RahasiaBabak && Stage == GameConfig.RahasiaTahap &&
                Diff == GameConfig.RahasiaKesulitan &&
                UnityEngine.Random.value < GameConfig.PeluangBatuGameDev)
            {
                BeriBatuGameDev(enemy.transform.position);
            }

            ItemInstance chest = LootSystem.RollChestDrop(isBoss);
            if (chest != null)
            {
                if (_profile.AddItem(chest))
                {
                    ChestsThisStage++;
                    ShowFloatingText(enemy.transform.position, "PETI HARTA", UITheme.Gold, true);
                    SpawnChestPop(enemy.transform.position, chest.Chest);
                    AudioManager.PlayChest();
                }
                else
                {
                    // Inventory penuh: jatuhan dibuang, pertarungan tetap jalan.
                    ShowFloatingText(enemy.transform.position, "TAS PENUH", UITheme.Bad, true);
                    if (OnInventoryFull != null) OnInventoryFull();
                }
            }

            if (OnProfileChanged != null) OnProfileChanged();
        }

        /// <summary>
        /// Memberikan Gold dan Experience atas satu musuh yang dikalahkan.
        ///
        /// Gold masuk ke satu kas bersama, sedangkan Experience dibagi menurut
        /// peran: pahlawan yang menghabisi musuh memperoleh EXP penuh, pahlawan
        /// lain yang masih hidup memperoleh setengahnya, dan pahlawan yang sudah
        /// gugur tidak memperoleh apa pun.
        /// </summary>
        public void GrantReward(int gold, int exp, HeroUnit killer)
        {
            _profile.gold            += gold;
            _profile.totalGoldEarned += gold;
            _profile.totalKills++;
            GoldThisStage += gold;
            ExpThisStage  += exp;

            for (int i = 0; i < _profile.heroes.Length; i++)
            {
                HeroSave hs = _profile.heroes[i];
                if (hs == null) continue;

                HeroUnit unit = FindHeroUnit(i);
                if (unit == null || unit.IsDead) continue;      // yang gugur tidak dapat EXP

                float share = (killer != null && unit == killer)
                            ? exp
                            : exp * GameConfig.AssistExpShare;
                if (share <= 0f) continue;

                int before = hs.Level;
                hs.exp = Mathf.Min(GameConfig.MaxCumulativeExp, hs.exp + share);
                int after = hs.Level;

                if (after > before) OnHeroLevelUp(i, after);
            }
        }

        public HeroUnit FindHeroUnit(int heroIndex)
        {
            for (int i = 0; i < _heroes.Count; i++)
                if (_heroes[i] != null && _heroes[i].HeroIndex == heroIndex) return _heroes[i];
            return null;
        }

        void OnHeroLevelUp(int heroIndex, int newLevel)
        {
            AudioManager.PlayLevelUp();
            for (int i = 0; i < _heroes.Count; i++)
            {
                HeroUnit h = _heroes[i];
                if (h == null || h.HeroIndex != heroIndex) continue;

                float ratio = h.HpRatio;
                h.Stats = _profile.ComputeStats(heroIndex);
                h.Hp    = Mathf.Max(1f, h.Stats.MaxHp * ratio);
                if (!h.IsDead)
                    ShowFloatingText(h.transform.position, "TINGKAT " + newLevel, UITheme.Good, true);
            }
        }

        /// <summary>Menerapkan ulang atribut pahlawan setelah Loadout berubah.</summary>
        public void RefreshHeroStats()
        {
            if (_profile == null) return;
            for (int i = 0; i < _heroes.Count; i++)
            {
                HeroUnit h = _heroes[i];
                if (h == null) continue;
                float ratio = h.HpRatio;
                h.Stats = _profile.ComputeStats(h.HeroIndex);
                if (!h.IsDead) h.Hp = Mathf.Max(1f, h.Stats.MaxHp * ratio);
            }
        }

        // ============================================================
        //  Pencarian sasaran
        // ============================================================

        /// <summary>Musuh hidup terdekat dalam jangkauan tertentu.</summary>
        public Unit NearestEnemy(Vector3 from, float maxRange)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < _enemies.Count; i++)
            {
                Unit e = _enemies[i];
                if (e == null || e.IsDead) continue;
                float d = Mathf.Abs(e.transform.position.x - from.x) - e.ReachAllowance;
                if (d > maxRange) continue;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        /// <summary>
        /// Pahlawan hidup dengan nomor posisi formasi terkecil, yaitu pahlawan
        /// yang berdiri paling depan menghadap musuh.
        /// </summary>
        public HeroUnit FrontHero()
        {
            HeroUnit best = null;
            for (int i = 0; i < _heroes.Count; i++)
            {
                HeroUnit h = _heroes[i];
                if (h == null || h.IsDead) continue;
                if (best == null || h.FormationPos < best.FormationPos) best = h;
            }
            return best;
        }

        public Unit NearestHero(Vector3 from)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < _heroes.Count; i++)
            {
                HeroUnit h = _heroes[i];
                if (h == null || h.IsDead) continue;
                float d = Mathf.Abs(h.transform.position.x - from.x);
                if (d < bestD) { bestD = d; best = h; }
            }
            return best;
        }

        public List<Unit> LivingHeroUnits()
        {
            _tmpHeroes.Clear();
            for (int i = 0; i < _heroes.Count; i++)
                if (_heroes[i] != null && !_heroes[i].IsDead) _tmpHeroes.Add(_heroes[i]);
            return _tmpHeroes;
        }

        public List<Unit> LivingEnemyUnits()
        {
            _tmpEnemies.Clear();
            for (int i = 0; i < _enemies.Count; i++)
                if (_enemies[i] != null && !_enemies[i].IsDead) _tmpEnemies.Add(_enemies[i]);
            return _tmpEnemies;
        }

        // ============================================================
        //  Efek visual
        // ============================================================
        public void ShowFloatingText(Vector3 worldPos, string text, Color color, bool big)
        {
            if (EffectRoot == null) return;
            FloatingText.Show(EffectRoot, worldPos, text, color, big);
        }

        /// <summary>Angka damage; serangan kritikal ditampilkan berbeda.</summary>
        public void ShowDamage(Vector3 worldPos, int amount, bool crit, bool onHero)
        {
            if (EffectRoot == null) return;
            if (onHero) FloatingText.DamageOnHero(EffectRoot, worldPos, amount, crit);
            else        FloatingText.Damage(EffectRoot, worldPos, amount, crit);
        }

        public GameObject SpawnLedakanWarning(Vector3 center, float radius)
        {
            GameObject warn = new GameObject("LedakanWarning");
            warn.transform.SetParent(EffectRoot, false);
            warn.transform.position = center;

            SpriteRenderer sr = warn.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Blast();
            sr.color  = new Color(1f, 0.35f, 0.25f, 0.28f);
            sr.sortingOrder = 12;
            warn.transform.localScale = Vector3.one * (radius * 2f / Mathf.Max(0.01f, sr.sprite.bounds.size.x));

            Pulse p = warn.AddComponent<Pulse>();
            p.Renderer = sr;
            return warn;
        }

        public void SpawnBlast(Vector3 center, float radius)
        {
            GameObject go = new GameObject("Blast");
            go.transform.SetParent(EffectRoot, false);
            go.transform.position = center;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Blast();
            sr.color  = new Color(1f, 0.58f, 0.28f, 0.9f);
            sr.sortingOrder = 60;

            float unit = Mathf.Max(0.01f, sr.sprite.bounds.size.x);
            FadeAway f = go.AddComponent<FadeAway>();
            f.Renderer   = sr;
            f.StartScale = radius * 1.4f / unit;
            f.EndScale   = radius * 2.4f / unit;
            f.Duration   = 0.5f;
        }

        /// <summary>
        /// Gambar efek sesaat selebar width unit, misalnya tebasan golok
        /// Sultan Ageng, yang sedikit membesar lalu memudar.
        /// </summary>
        public void SpawnSlash(Sprite sprite, Vector3 pos, float width, int sortingOrder)
        {
            if (sprite == null) return;

            GameObject go = new GameObject("Tebasan");
            go.transform.SetParent(EffectRoot, false);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;

            float unit = width / Mathf.Max(0.01f, sprite.bounds.size.x);
            FadeAway f = go.AddComponent<FadeAway>();
            f.Renderer   = sr;
            f.StartScale = unit * 0.9f;
            f.EndScale   = unit * 1.1f;
            f.Duration   = 0.24f;
        }

        /// <summary>Kilatan terang singkat di tubuh pahlawan yang terkena serangan bos.</summary>
        public void SpawnHitFlash(Vector3 pos)
        {
            GameObject go = new GameObject("Kilatan");
            go.transform.SetParent(EffectRoot, false);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Circle(12, new Color(1f, 0.96f, 0.80f), "kilatan");
            sr.color  = new Color(1f, 1f, 1f, 0.9f);
            sr.sortingOrder = 55;

            FadeAway f = go.AddComponent<FadeAway>();
            f.Renderer   = sr;
            f.StartScale = 0.6f;
            f.EndScale   = 2.0f;
            f.Duration   = 0.22f;
        }

        public void SpawnDeathPuff(Vector3 pos)
        {
            GameObject go = new GameObject("Puff");
            go.transform.SetParent(EffectRoot, false);
            go.transform.position = pos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Circle(12, new Color(0.85f, 0.85f, 0.92f), "puff");
            sr.color  = new Color(1f, 1f, 1f, 0.75f);
            sr.sortingOrder = 50;

            FadeAway f = go.AddComponent<FadeAway>();
            f.Renderer   = sr;
            f.StartScale = 0.5f;
            f.EndScale   = 1.5f;
            f.Duration   = 0.28f;
            f.Rise       = 0.6f;
        }

        void SpawnChestPop(Vector3 pos, ChestType type)
        {
            GameObject go = new GameObject("ChestPop");
            go.transform.SetParent(EffectRoot, false);
            go.transform.position = pos + new Vector3(0f, 0.4f, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Chest(type);
            sr.sortingOrder = 55;

            FadeAway f = go.AddComponent<FadeAway>();
            f.Renderer   = sr;
            f.StartScale = 1.4f;
            f.EndScale   = 1.7f;
            f.Duration   = 1.0f;
            f.Rise       = 0.8f;
        }

        // Ukuran jatuhan di arena, dalam piksel layar seperti ukuran unit.
        const float OrbPixelSize  = 14f;
        const float CoinPixelSize = 16f;

        /// <summary>
        /// Jatuhan hadiah saat musuh kalah: satu bola Pengalaman untuk setiap
        /// pahlawan yang masih hidup (karena hanya mereka yang menerima
        /// Pengalaman) dan satu koin Emas yang terbang ke kotak Emas di HUD.
        /// </summary>
        void SpawnRewardDrops(Vector3 pos, int amount, HeroUnit killer)
        {
            if (EffectRoot == null) return;
            float floor = pos.y;

            for (int i = 0; i < _heroes.Count; i++)
            {
                HeroUnit h = _heroes[i];
                if (h == null || h.IsDead) continue;

                bool own = h == killer;
                Vector3 fallback = h.BodyCenter;
                LootFly orb = SpawnLoot("BolaPengalaman", SpriteFactory.ExpIcon(), OrbPixelSize, pos, floor);
                orb.Goal = delegate
                {
                    if (h != null) fallback = h.BodyCenter;
                    return fallback;
                };
                if (own)
                    orb.OnArrive = delegate
                    {
                        if (h != null && !h.IsDead)
                            ShowFloatingText(h.transform.position, "+" + UIKit.FormatNumber(amount) + " Pengalaman",
                                             UITheme.Info, false);
                    };
            }

            LootFly coin = SpawnLoot("KoinEmas", SpriteFactory.CoinIcon(), CoinPixelSize, pos, floor);
            Vector3 coinGoal = new Vector3(-HalfWidth, TopY, 0f);
            coin.Goal = delegate
            {
                if (CoinTarget != null && Cam != null)
                {
                    Canvas canvas = CoinTarget.GetComponentInParent<Canvas>();
                    Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                                 ? canvas.worldCamera : null;
                    Vector2 sp = RectTransformUtility.WorldToScreenPoint(
                                     uiCam, CoinTarget.TransformPoint(CoinTarget.rect.center));
                    coinGoal = Cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, 0f));
                    coinGoal.z = 0f;
                }
                return coinGoal;
            };
            coin.OnArrive = delegate { if (CoinArrived != null) CoinArrived(amount); };
        }

        LootFly SpawnLoot(string name, Sprite sprite, float pixelSize, Vector3 pos, float floor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(EffectRoot, false);
            go.transform.position = new Vector3(pos.x, pos.y + 0.5f, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 56;
            float world = pixelSize / GameConfig.PixelsPerUnit;
            go.transform.localScale = Vector3.one * (world / Mathf.Max(0.01f, sprite.bounds.size.y));

            LootFly f = go.AddComponent<LootFly>();
            f.Renderer = sr;
            f.Battle   = this;
            // Titik tengah gambar berada di tengah, jadi lantainya dinaikkan setengah tinggi.
            f.Launch(new Vector3(UnityEngine.Random.Range(-1.6f, 1.6f), UnityEngine.Random.Range(4.5f, 6f), 0f),
                     floor + world * 0.5f + UnityEngine.Random.Range(-0.08f, 0.04f));
            return f;
        }
    }

    /// <summary>Efek sederhana: membesar, naik, lalu memudar.</summary>
    public class FadeAway : MonoBehaviour
    {
        public SpriteRenderer Renderer;
        public float StartScale = 1f, EndScale = 1.4f, Duration = 0.5f, Rise;

        float _age;

        void Update()
        {
            _age += Time.deltaTime;
            float k = Mathf.Clamp01(_age / Mathf.Max(0.01f, Duration));
            float e = 1f - (1f - k) * (1f - k);      // ease out

            transform.localScale = Vector3.one * Mathf.Lerp(StartScale, EndScale, e);
            if (Rise > 0f) transform.position += Vector3.up * (Rise * Time.deltaTime);

            if (Renderer != null)
            {
                Color c = Renderer.color;
                c.a = 1f - k;
                Renderer.color = c;
            }
            if (k >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Penanda area yang berdenyut, dipakai sebelum Ledakan meletus.</summary>
    public class Pulse : MonoBehaviour
    {
        public SpriteRenderer Renderer;
        float _t;

        void Update()
        {
            _t += Time.deltaTime * 6f;
            if (Renderer == null) return;
            Color c = Renderer.color;
            c.a = 0.18f + Mathf.Abs(Mathf.Sin(_t)) * 0.28f;
            Renderer.color = c;
        }
    }
}
