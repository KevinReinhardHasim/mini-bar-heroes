using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Seluruh angka keseimbangan (game balance) Mini Bar Heroes.
    /// Setiap konstanta di sini diambil langsung dari BAB III dokumen skripsi
    /// (versi terakhir); nomor tabel dicantumkan pada komentar agar mudah
    /// ditelusuri.
    /// </summary>
    public static class GameConfig
    {
        // ============================================================
        //  Identitas
        // ============================================================
        public const string GameTitle   = "Mini Bar Heroes";
        public const string GameVersion = "1.1";
        public const string Author      = "Kevin Reinhard Hasim (NPM 535230132)";
        public const string ArtBy       = "Kevin Tanudjaja (NPM 625230008) - DKV";
        public const string Advisor1    = "Darius Andana Haris, S.Kom., M.TI.";
        public const string Advisor2    = "Ir. Jeanny Pragantha, M.Eng.";
        public const string Institution = "Program Studi Teknik Informatika\nFakultas Teknologi Informasi\nUniversitas Tarumanagara";

        // ============================================================
        //  Tata letak jendela overlay
        //
        //  Acuan Taskbar Heroes (Gambar 2.2 dokumen): jendela selebar
        //  613 px dengan arena setinggi kurang lebih 110 px, memanjang ke
        //  atas ketika panel menu dibuka.
        //
        //  Sejak 2026-11-06 arena hanya selebar 690 px (pilihan pemilik), tetapi
        //  jendela tetap 1220 px karena tiga jendela menu berderet di atasnya.
        //  Letak arena di dalam jendela bergeser sesuai posisinya di layar (lihat
        //  TaskbarOverlay.ArenaOffsetPx). Pasir setinggi chip HUD, dan chip HUD
        //  berada di atas pasir.
        // ============================================================
        public const int WindowWidthPx = 1220;
        public const int ArenaWidthPx  = 690;
        public const int ArenaHeightPx = 174;
        public const int PanelHeightPx = 600;

        /// <summary>Tinggi total jendela: pita arena + ruang panel menu di atasnya.</summary>
        public const int WindowHeightPx = ArenaHeightPx + PanelHeightPx;

        /// <summary>Lebar jendela menu tegak di sisi kanan, disetujui pemilik permainan.</summary>
        public const int MenuWidthPx    = 380;

        /// <summary>Tinggi jendela menu, menyisakan ruang di atas untuk banner judul.</summary>
        public const int MenuHeightPx   = 584;

        /// <summary>Jarak jendela menu dari tepi atas jendela permainan.</summary>
        public const int MenuTopGapPx   = 16;

        /// <summary>Jarak jendela menu dari tepi kanan, rata dengan tombol TUTUP.</summary>
        public const int MenuRightGapPx = 8;

        /// <summary>Jarak jendela dari tepi kanan layar saat pertama kali dijalankan.</summary>
        public const int DefaultMarginRightPx = 12;

        // ============================================================
        //  Skala tampilan (Pengaturan > Umum)
        //
        //  Seluruh ukuran di atas adalah ukuran 2x. Sejak 2026-11-06 skala 1x
        //  diperbesar dari 0,5 menjadi 0,7 dan 1,5x dari 0,75 menjadi 0,85,
        //  supaya tulisan tetap jelas; 1,5x masih muat di layar 1366 x 768.
        //  Arena, karakter, HUD, dan semua jendela menu ikut mengecil atau
        //  membesar dengan faktor yang sama.
        // ============================================================
        public static readonly string[] DisplayScaleNames   = { "1x", "1,5x", "2x" };
        public static readonly float[]  DisplayScaleFactors = { 0.7f, 0.85f, 1f };

        /// <summary>
        /// Skala untuk permainan baru: 1,5x. Simpanan lama tetap memakai pilihan
        /// pemainnya; tanpa isian skala sama sekali, ikut 1,5x.
        /// </summary>
        public const int DefaultDisplayScale = 1;

        /// <summary>Faktor skala sebelum 2026-11-06, untuk membaca posisi jendela pada simpanan lama.</summary>
        public static readonly float[] LegacyScaleFactors = { 0.5f, 0.75f, 1f };

        public static int ClampDisplayScale(int index)
        {
            return Mathf.Clamp(index, 0, DisplayScaleFactors.Length - 1);
        }

        /// <summary>Ukuran jendela overlay (lebar x tinggi) pada skala tertentu.</summary>
        public static Vector2Int WindowSizeForScale(int index)
        {
            float f = DisplayScaleFactors[ClampDisplayScale(index)];
            return new Vector2Int(Mathf.RoundToInt(WindowWidthPx * f),
                                  Mathf.RoundToInt(WindowHeightPx * f));
        }

        /// <summary>Lebar pita arena dalam piksel pada skala tertentu.</summary>
        public static int ArenaWidthForScale(int index)
        {
            return Mathf.RoundToInt(ArenaWidthPx * DisplayScaleFactors[ClampDisplayScale(index)]);
        }

        /// <summary>Tinggi pita arena dalam piksel pada skala tertentu.</summary>
        public static int ArenaHeightForScale(int index)
        {
            return Mathf.RoundToInt(ArenaHeightPx * DisplayScaleFactors[ClampDisplayScale(index)]);
        }

        // ============================================================
        //  Satuan internal permainan
        //
        //  Dokumen (bagian Desain Karakter): "Attack Speed bernilai 10
        //  berarti satu serangan setiap 0,5 detik, sedangkan Movement speed
        //  bernilai 10 berarti perpindahan 40 piksel per detik".
        //  Jangkauan serang dinyatakan dalam satuan "unit".
        // ============================================================

        /// <summary>Satu unit permainan setara 40 piksel arena.</summary>
        public const float PixelsPerUnit = 40f;

        /// <summary>Selang serangan (detik) = 5 / Attack Speed.</summary>
        public const float AttackIntervalBase = 5f;
        public const float MinAttackInterval  = 0.05f;

        public static float AttackInterval(float attackSpeed)
        {
            return Mathf.Max(MinAttackInterval, AttackIntervalBase / Mathf.Max(0.1f, attackSpeed));
        }

        /// <summary>Movement speed 10 menghasilkan 40 piksel/detik, yaitu 1 unit/detik.</summary>
        public const float MoveSpeedToUnits = 0.1f;

        /// <summary>Tinggi arena dalam unit permainan.</summary>
        public static float ArenaWorldHeight { get { return ArenaHeightPx / PixelsPerUnit; } }

        /// <summary>Tinggi gambar karakter di dalam arena (dokumen: maksimum 96 piksel).</summary>
        public const float HeroPixelHeight  = 80f;
        public const float EnemyPixelHeight = 70f;
        public const float BossPixelHeight  = 88f;

        /// <summary>Tinggi chip HUD (tahap, Emas, tombol Pilihan).</summary>
        public const float HudStripHeight = 38f;

        /// <summary>Jarak chip HUD dari tepi pita pasir, juga jarak chip atas dari tepi atas arena.</summary>
        public const float HudStripTopPad = 4f;

        /// <summary>
        /// Tinggi pita pasir: chip HUD beserta jarak atas-bawahnya. Chip tahap,
        /// Emas, dan tombol Pilihan berada di atas pasir ini (2026-11-06).
        /// </summary>
        public const float GroundBandPx = HudStripHeight + 2f * HudStripTopPad;

        /// <summary>Jarak tepi atas chip HUD di pasir dari tepi atas arena.</summary>
        public const float HudSandY = ArenaHeightPx - GroundBandPx + HudStripTopPad;

        /// <summary>
        /// Jarak garis tanah dari tepi bawah arena, dalam piksel. Nilai ini
        /// adalah bawaan; bila sebuah dungeon memiliki aset lantai sendiri,
        /// garis tanah berada di tepi atas pita pasir (GroundBandPx).
        /// </summary>
        public const float GroundOffsetPx    = 20f;

        // ============================================================
        //  Latar belakang arena
        // ============================================================

        /// <summary>
        /// Posisi garis tanah pada gambar panorama, diukur sebagai pecahan
        /// tinggi gambar dari tepi bawahnya. Nilai bawaan 0,125 berarti garis
        /// tanah berada 1/8 tinggi gambar dari bawah, sama seperti letak garis
        /// tanah arena. Ubah nilai ini bila garis tanah pada aset berbeda.
        /// </summary>
        public const float BackgroundGroundFraction = 0.125f;

        /// <summary>
        /// Pengali kecepatan gulir panorama. Bernilai 1 karena tanah tempat
        /// karakter berpijak ikut tergambar pada panorama, sehingga langkah
        /// pahlawan dan pergerakan tanah selalu sinkron.
        /// </summary>
        public const float BackgroundParallax = 1f;

        public static float HeroWorldHeight  { get { return HeroPixelHeight  / PixelsPerUnit; } }
        public static float EnemyWorldHeight { get { return EnemyPixelHeight / PixelsPerUnit; } }
        public static float BossWorldHeight  { get { return BossPixelHeight  / PixelsPerUnit; } }

        // Jangkauan serang dalam unit (Tabel 3.5 dan 3.9).
        public const float RangeTanker      = 1f;   // Kapitan Jonker, jarak dekat
        public const float RangeThrower     = 9f;   // Sultan Agung, lemparan tombak
        public const float RangeWarrior     = 1f;   // Sultan Ageng, jarak dekat
        public const float RangeEnemyMelee  = 1f;
        public const float RangeEnemyRanged = 6f;
        public const float RangeBoss        = RangeEnemyRanged;   // sama dengan musuh jarak jauh

        // ============================================================
        //  Pahlawan (Tabel 3.3 & 3.4)
        // ============================================================
        public const int   MaxHeroLevel      = 40;
        public const float LevelGrowthPerLvl = 0.05f;
        public const float MaxCumulativeExp  = 500000f;

        /// <summary>
        /// Bila false, hanya HP/Attack/Armor yang naik per Level - sesuai contoh
        /// angka pada Tabel 3.4. Bila true, Atk Speed / Crit / Move Speed ikut naik.
        /// </summary>
        public const bool ScaleSecondaryStats = false;

        /// <summary>EXP kumulatif untuk mencapai Level L: 500.000 x ((L-1)/39)^2.</summary>
        public static float CumulativeExp(int level)
        {
            if (level <= 1) return 0f;
            if (level >= MaxHeroLevel) return MaxCumulativeExp;
            float t = (level - 1f) / (MaxHeroLevel - 1f);
            return MaxCumulativeExp * t * t;
        }

        public static float ExpToNextLevel(int level)
        {
            if (level >= MaxHeroLevel) return 0f;
            return CumulativeExp(level + 1) - CumulativeExp(level);
        }

        public static int LevelForExp(float cumulativeExp)
        {
            if (cumulativeExp <= 0f) return 1;
            if (cumulativeExp >= MaxCumulativeExp) return MaxHeroLevel;
            float t = Mathf.Sqrt(cumulativeExp / MaxCumulativeExp);
            int lvl = Mathf.FloorToInt(t * (MaxHeroLevel - 1f)) + 1;
            return Mathf.Clamp(lvl, 1, MaxHeroLevel);
        }

        /// <summary>
        /// Pembulatan untuk tampilan status: setengah dibulatkan ke atas,
        /// sama seperti angka pada Tabel 3.4 (mis. Armor 58,5 ditulis 59).
        /// </summary>
        public static int RoundDisplay(float value)
        {
            return Mathf.FloorToInt(value + 0.5f);
        }

        // ============================================================
        //  Rumus pertarungan (Persamaan 3.3)
        // ============================================================
        public const float CritBaseMultiplier = 2f;
        public const float MinDamage          = 1f;

        /// <summary>
        /// Damage_diterima = Attack x 100 / (100 + Armor), dibulatkan ke bawah
        /// dengan nilai minimum 1.
        /// </summary>
        public static float MitigatedDamage(float attack, float armor)
        {
            float dmg = attack * 100f / (100f + Mathf.Max(0f, armor));
            return Mathf.Max(MinDamage, Mathf.Floor(dmg));
        }

        // ============================================================
        //  Musuh (Tabel 3.6, 3.8, dan 3.9)
        // ============================================================
        public const float EnemyBaseHp      = 100f;
        public const float EnemyBaseAttack  = 30f;
        public const float EnemyBaseAtkSpd  = 5f;
        public const float EnemyBaseMoveSpd = 10f;

        /// <summary>
        /// Pertambahan tetap status musuh biasa setiap satu tahap, menurut
        /// tingkat kesulitan (Mudah, Sedang, Sulit). Tahap dihitung berlanjut
        /// dari 1-1 sampai 3-9.
        /// </summary>
        public static readonly float[] EnemyHpGrowth  = { 10f, 15f, 20f };
        public static readonly float[] EnemyAtkGrowth = {  5f, 10f, 15f };

        /// <summary>
        /// HP bos, ditulis langsung per tingkat kesulitan (baris: Mudah,
        /// Sedang, Sulit) dan per babak (kolom: 1-10, 2-10, 3-10).
        /// </summary>
        public static readonly float[,] BossHp =
        {
            {  500f,  600f,  700f },
            { 1000f, 1100f, 1200f },
            { 2000f, 2100f, 2200f }
        };

        /// <summary>Serangan bos, disusun sama seperti BossHp.</summary>
        public static readonly float[,] BossAttack =
        {
            { 200f, 250f, 300f },
            { 250f, 300f, 350f },
            { 350f, 400f, 450f }
        };

        /// <summary>Bos menyerang satu kali tiap 2,5 detik (5 / 2).</summary>
        public const float BossBaseAtkSpd    = 2f;
        public const float BossBaseMoveSpd   = 0f;      // bos diam di tempat
        public const float BossBaseArmor     = 0f;      // bos tidak memitigasi damage

        /// <summary>
        /// Damage Ledakan bernilai tetap 500 pada seluruh tingkat kesulitan.
        /// Nilainya tetap dikurangi Pertahanan pahlawan lewat rumus mitigasi,
        /// jadi pahlawan tidak menerima 500 secara langsung.
        /// </summary>
        public const float BossLedakanDamage = 500f;
        public const float BossLedakanCd     = 10f;
        public const float BossLedakanRadius = 3.5f;    // unit
        public const float BossEntranceTime  = 2f;

        /// <summary>
        /// Jarak tambahan, dalam satuan dunia, antara bos dan batas jangkauan
        /// pahlawan terdepan saat tahap bos dimulai. Barisan menempuh jarak ini
        /// dengan berjalan, sehingga terlihat mendatangi bos lebih dulu.
        /// </summary>
        public const float BossApproachGap   = 5f;

        /// <summary>Lama gerakan menggertak bos sebelum pertarungan dimulai.</summary>
        public const float BossTauntTime     = 1.0f;

        /// <summary>State Assess mengevaluasi ulang prioritas aksi setiap 0,5 detik.</summary>
        public const float BossAssessInterval = 0.5f;

        // ============================================================
        //  Level / Stage (Tabel 3.18, 3.19, dan 3.20)
        // ============================================================
        public const int DungeonCount     = 3;
        public const int StagesPerDungeon = 10;
        public const int TotalStages      = DungeonCount * StagesPerDungeon;
        public const int BossStageIndex   = 10;

        /// <summary>Ketiga babak berlatar Batavia, dinamai sesuai aset latarnya.</summary>
        public static readonly string[] DungeonNames =
        {
            "Benteng Holandia",
            "Teluk Banten",
            "Pejongkoran"
        };

        /// <summary>
        /// Nama bos tiap babak, sesuai tokoh VOC yang menjadi referensinya (2026-12-04):
        /// Babak 1 Jan Pieterszoon Coen, Babak 2 François Tack, Babak 3 Johannes Camphuys.
        /// </summary>
        public static readonly string[] BossNames =
        {
            "Jan Pieterszoon Coen",
            "François Tack",
            "Johannes Camphuys"
        };

        public static readonly int[] DifficultyDrop = { 100, 300, 500 };

        public static readonly int[,] BaseEnemyCount =
        {
            { 20, 40, 60 },   // Easy
            { 40, 60, 80 },   // Medium
            { 80, 100, 120 }  // Hard
        };

        public const int EnemyCountPerStage = 2;

        /// <summary>N(D,T,S) = Dasar(D,T) + 2 x (S - 1).</summary>
        public static int EnemyQuota(int dungeon, int stage, Difficulty diff)
        {
            if (stage >= BossStageIndex) return 0;
            int baseCount = BaseEnemyCount[(int)diff, Mathf.Clamp(dungeon - 1, 0, DungeonCount - 1)];
            return baseCount + (stage - 1) * EnemyCountPerStage;
        }

        /// <summary>
        /// Nomor urut tahap biasa, dihitung berlanjut dari 1-1 sampai 3-9 dan
        /// dimulai dari 0. Tahap bos tidak ikut dihitung, sehingga 1-1 bernilai
        /// 0, 2-1 bernilai 9, dan 3-9 bernilai 26.
        /// </summary>
        public static int RegularStageIndex(int dungeon, int stage)
        {
            int d = Mathf.Clamp(dungeon, 1, DungeonCount) - 1;
            int s = Mathf.Clamp(stage, 1, StagesPerDungeon - 1) - 1;
            return d * (StagesPerDungeon - 1) + s;
        }

        // ============================================================
        //  Peti Harta (Tabel 3.12)
        //
        //  Diturunkan atas permintaan pemilik permainan (2026-10-23) karena
        //  barang Mistis dan Batu Segel terlalu mudah didapat. Angka ini
        //  sengaja berbeda dari proposal (40%, isi 33,3% sama rata, dan
        //  kelangkaan 45/33/12/7/3 serta 30/25/20/15/10).
        // ============================================================
        public const float ChestDropChanceRegular = 0.35f;
        public const float ChestDropChanceBoss    = 1.00f;

        //  Diturunkan lagi pada 2026-10-29 (Legenda 0,01%), lalu ditetapkan
        //  pemilik pada 2026-10-30: rata-rata satu barang Legenda tiap 1000
        //  Peti Harta Biasa, sehingga Legenda 0,1% dan Mistis 1,9%.
        public static readonly float[] ChestRarityBiasa = { 0.70f, 0.22f, 0.06f, 0.019f, 0.001f };
        public static readonly float[] ChestRarityBos   = { 0.45f, 0.30f, 0.17f, 0.07f, 0.01f };

        /// <summary>
        /// Peluang jenis isi satu Peti Harta: perlengkapan, Batu Magis, dan
        /// Batu Segel. Batu Segel tidak ikut undian kelangkaan, jadi bagiannya
        /// dibuat kecil. Peti yang keluar Legenda tidak pernah berisi Batu
        /// Segel (lihat LootSystem.OpenChest).
        /// </summary>
        public static readonly float[] ChestContentWeights = { 0.45f, 0.45f, 0.10f };

        // ============================================================
        //  Cube (Tabel 3.15 & 3.23)
        // ============================================================
        public const int SynthesisInputCount = 6;

        /// <summary>
        /// Peluang keberhasilan Synthesis menurut tingkat rarity bahan.
        /// Enam item sejenis (semua equipment, atau semua gem) bertingkat sama
        /// digabung menjadi satu item acak satu tingkat lebih tinggi. Peluangnya
        /// makin kecil untuk tingkat tinggi (2026-10-29, permintaan pemilik),
        /// karena Penggabungan menjadi jalan utama memperoleh Legenda setelah
        /// peluang Legenda di peti diturunkan. Slot equipment boleh dicampur,
        /// tetapi equipment tidak dapat digabung bersama gem. Mistis ke
        /// Legenda diturunkan lagi menjadi 5% pada 2026-10-30.
        /// </summary>
        public static readonly float[] SynthesisChanceByTier =
        {
            0.60f,   // Umum   -> Langka
            0.50f,   // Langka -> Unik
            0.35f,   // Unik   -> Mistis
            0.05f,   // Mistis -> Legenda
            0.00f    // Legenda sudah maksimum
        };

        public static readonly int[] SynthesisCost = { 5000, 10000, 15000, 20000, 25000 };
        public static readonly int[] RemovalCost   = { 1000, 2000, 3000, 4000, 5000 };
        public static readonly int[] SellPrice     = { 500, 700, 1000, 1500, 2000 };

        // ============================================================
        //  Inventory & equipment
        // ============================================================
        public const int InventoryCapacity = 150;

        /// <summary>
        /// Jumlah barang terbanyak dalam satu tumpukan, mengikuti Taskbar
        /// Heroes. Penggabungan membutuhkan enam bahan, jadi satu tumpukan
        /// penuh masih perlu ditambah satu barang lagi; tombol OTOMATIS di
        /// Kubus mengambilnya sendiri dari petak berikutnya.
        /// </summary>
        public const int StackMax = 5;
        public const int InventoryColumns  = 10;
        public const int GemSlotsPerEquip  = 2;
        public const int HeroCount         = 3;

        // ============================================================
        //  Status dasar
        //
        //  Status dasar pahlawan hanya bertambah melalui kenaikan Level.
        //  Gold dipakai untuk operasi Cube (Synthesis dan Removal), bukan
        //  untuk membeli peningkatan status.
        // ============================================================

        // ============================================================
        //  Offline Reward (Persamaan 3.1)
        //
        //  R = Rmaks x (t / 8), berhenti bertambah setelah 8 jam.
        //  Nilainya tetap untuk seluruh Level dan tingkat kesulitan.
        // ============================================================
        public const float OfflineCapHours = 8f;
        public const int   OfflineMaxExp   = 10000;
        public const int   OfflineMaxGold  = 8000;

        /// <summary>Durasi minimum agar Offline Reward dihitung (satu menit).</summary>
        public const float OfflineMinSeconds = 60f;

        // ============================================================
        //  Pahlawan jarak dekat di barisan belakang
        //
        //  Jarak antar-posisi formasi lebih besar daripada jangkauan 1 unit,
        //  jadi pahlawan jarak dekat yang tidak berada paling depan melangkah
        //  maju mendampingi pahlawan terdepan selama ada musuh di dekatnya,
        //  lalu kembali ke posisinya ketika musuh sudah habis.
        // ============================================================

        /// <summary>Jarak pendamping di belakang pahlawan terdepan, dalam unit.</summary>
        public const float SupportGap = 0.55f;

        /// <summary>
        /// Pendamping mulai maju bila ada musuh sejauh ini dari pahlawan
        /// terdepan, yaitu jangkauan pendamping ditambah jarak berdirinya.
        /// </summary>
        public const float SupportTriggerExtra = 0.6f;

        /// <summary>
        /// Pahlawan yang menghabisi musuh memperoleh Experience penuh,
        /// sedangkan pahlawan lain yang masih hidup memperoleh setengahnya.
        /// Pahlawan yang sudah gugur tidak memperoleh Experience sama sekali.
        /// </summary>
        public const float AssistExpShare = 0.5f;

        // ============================================================
        //  Batu Segel
        //
        //  Dokumen versi terakhir: Batu Segel hanya dikonsumsi apabila stage
        //  bos berhasil dituntaskan. Bila seluruh pahlawan kalah, Batu Segel
        //  tidak ikut hilang (Tabel 3.1).
        // ============================================================
        public const bool ConsumeSealOnClear = true;

        // ============================================================
        //  Easter egg GameDev: Batu Segel GameDev dan Mr Rius (2026-12-02)
        //
        //  Ketentuan pemilik game untuk versi uji alfa (diubah 2026-12-06):
        //  - Batu Segel GameDev jatuh saat simpul tahap 3-3 di peta Portal
        //    tingkat Sulit diklik cepat 3 kali (tahapnya harus sudah terbuka).
        //    Klik biasa sekali tetap memulai tahap. Batunya hanya didapat sekali.
        //  - Saat didapat, jendela Temuan Rahasia memberi tahu bahwa batu ini
        //    easter egg dari game ini dan tidak dapat dijual.
        //  - Batunya permanen: tidak bisa dijual, tidak hilang saat dipakai.
        //  - Mr Rius dua kali lebih kuat daripada bos Babak 3 tingkat Sulit.
        //  - Mr Rius hanya bisa dikalahkan sekali; bila kalah, pemain boleh masuk
        //    lagi. Hadiah kemenangannya Tema Hijau GameDev untuk seluruh panel
        //    menu, dan batunya berubah menjadi Penghargaan GameDev UNTAR, award
        //    kenang-kenangan dari GameDev UNTAR.
        // ============================================================
        public const int        RahasiaBabak     = 3;
        public const int        RahasiaTahap     = 3;
        public const Difficulty RahasiaKesulitan = Difficulty.Hard;

        /// <summary>Jumlah klik cepat pada simpul 3-3 Sulit untuk menjatuhkan Batu Segel GameDev.</summary>
        public const int   KlikRahasia     = 3;

        /// <summary>Jarak terlama antarklik (detik nyata) agar masih dihitung klik beruntun.</summary>
        public const float JedaKlikRahasia = 0.4f;

        public const string MrRiusNama = "Mr Rius";

        /// <summary>Kunci gambar Mr Rius di Resources/Art (boss_rius, boss_rius_attack_0, dst.).</summary>
        public const string MrRiusArt = "boss_rius";

        /// <summary>Pengali Nyawa dan Serangan Mr Rius terhadap bos Babak 3 tingkat Sulit.</summary>
        public const float MrRiusPengaliNyawa    = 2f;
        public const float MrRiusPengaliSerangan = 2f;

        /// <summary>Ledakan Mr Rius sama dengan bos lain supaya tetap bisa dikalahkan.</summary>
        public const float MrRiusLedakan = BossLedakanDamage;

        /// <summary>Tema tampilan: 0 Klasik (bawaan), 1 Hijau GameDev (hadiah Mr Rius).</summary>
        public const int TemaKlasik = 0;
        public const int TemaHijau  = 1;
        public static readonly string[] NamaTema = { "Klasik", "Hijau" };

        // ============================================================
        //  Ketebalan arena (2026-12-02)
        // ============================================================
        // Permintaan pemilik (saran dosen pembimbing: "pengaturan alpha"):
        // penggeser "Ketebalan game" di Pengaturan > Umum menipiskan arena,
        // yaitu latar, lantai, tokoh, dan HUD-nya. Jendela menu tetap pekat.
        // Langit tetap tembus penuh berapa pun nilainya. Batas paling tipis
        // 20% supaya game tidak pernah hilang dari layar.

        /// <summary>Ketebalan arena paling tipis (0..1).</summary>
        public const float KetebalanMinimum = 0.2f;

        /// <summary>Ketebalan arena bawaan: pekat penuh, sama seperti sebelum fitur ini ada.</summary>
        public const float KetebalanBawaan = 1f;

        /// <summary>Nama berkas shader penipis di Assets/Resources, tanpa ekstensi.</summary>
        public const string KetebalanShader = "Shaders/MbhKetebalan";

        /// <summary>
        /// Warna pembersih kedua kamera. Di build harus hitam dengan alfa 0:
        /// Windows menyusun jendela overlay sebagai warna premultiplied, jadi
        /// warna apa pun pada piksel beralfa 0 ditambahkan ke aplikasi di
        /// belakang permainan dan langit tampak berwarna. Di Editor dipakai
        /// warna gelap pekat supaya pratinjau mudah dilihat.
        /// </summary>
        public static Color WarnaKosongKamera(bool editor)
        {
            return editor ? new Color(0.05f, 0.04f, 0.07f, 1f) : new Color(0f, 0f, 0f, 0f);
        }

        /// <summary>Merapikan nilai ketebalan: nilai kosong atau rusak kembali pekat, lalu dijepit 20%..100%.</summary>
        public static float RapikanKetebalan(float k)
        {
            if (float.IsNaN(k) || k <= 0f) return KetebalanBawaan;
            return Mathf.Clamp(k, KetebalanMinimum, 1f);
        }

        // ============================================================
        //  Ritme pertarungan
        // ============================================================
        //  Sesuai proposal (Desain Level): paling banyak tiga musuh hidup
        //  di arena, dan musuh berikutnya muncul satu per satu setiap 3 detik
        //  sampai kuota tahap terpenuhi.
        public const int   MaxAliveEnemies = 3;
        public const float SpawnInterval   = 3.0f;

        /// <summary>Jumlah musuh yang sudah berada di arena saat stage dimulai.</summary>
        public const int   OpeningEnemies  = 1;

        /// <summary>
        /// Pengali kecepatan berjalan tim pahlawan. Selama tidak ada musuh di
        /// dalam jangkauan, pahlawan terus berjalan maju: posisi mereka di layar
        /// tetap, sedangkan latar, lantai, dan seluruh musuh bergerak ke kiri.
        /// Karena Movement Speed pahlawan lebih besar daripada musuh, tim
        /// terlihat mendatangi musuh seperti pada Taskbar Heroes.
        /// </summary>
        public const float MarchSpeedFactor = 1.6f;

        /// <summary>Kecepatan gulir minimum agar arena tidak pernah terasa diam.</summary>
        public const float MarchSpeedMin = 1.2f;
    }
}
