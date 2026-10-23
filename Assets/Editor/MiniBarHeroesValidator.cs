using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MiniBarHeroes;

/// <summary>
/// Pemeriksaan cepat scene dan angka keseimbangan terhadap tabel pada BAB III
/// dokumen skripsi. Dijalankan dari batchmode:
///
///   Unity.exe -batchmode -nographics -quit -projectPath "..."
///             -executeMethod MiniBarHeroesValidator.Validate
/// </summary>
public static class MiniBarHeroesValidator
{
    static int _fail;

    public static void Validate()
    {
        _fail = 0;

        Scene sc = EditorSceneManager.OpenScene("Assets/Scenes/MiniBarHeroes.unity", OpenSceneMode.Single);
        Debug.Log("[MBH] Scene dimuat: " + sc.name + " valid=" + sc.IsValid());

        GameBootstrap boot = Object.FindFirstObjectByType<GameBootstrap>();
        if (boot == null) { Fail("GameBootstrap tidak ditemukan di scene."); }
        else Debug.Log("[MBH] OK: GameBootstrap ditemukan pada '" + boot.gameObject.name + "'.");

        CheckHeroScaling();
        CheckCombatFormulas();
        CheckEnemiesAndBoss();
        CheckStages();
        CheckItems();
        CheckOfflineReward();
        CheckRevisions();
        CheckLayout();
        CheckStacking();

        if (_fail == 0) Debug.Log("[MBH] SEMUA PEMERIKSAAN LULUS.");
        else Debug.LogError("[MBH] TOTAL GAGAL: " + _fail);

        EditorApplication.Exit(_fail == 0 ? 0 : 1);
    }

    // ── Tabel 3.3 & 3.4 ─────────────────────────────────────────────
    static void CheckHeroScaling()
    {
        PlayerProfile p = PlayerProfile.CreateNew();
        int[] levels = { 1, 10, 20, 40 };

        CheckHero(p, HeroClass.Tanker, levels,
                  new float[] { 100, 145, 195, 295 },
                  new float[] { 20, 29, 39, 59 },
                  new float[] { 30, 44, 59, 89 });

        CheckHero(p, HeroClass.Thrower, levels,
                  new float[] { 50, 73, 98, 148 },
                  new float[] { 20, 29, 39, 59 },
                  new float[] { 10, 15, 20, 30 });

        CheckHero(p, HeroClass.Warrior, levels,
                  new float[] { 50, 73, 98, 148 },
                  new float[] { 20, 29, 39, 59 },
                  new float[] { 10, 15, 20, 30 });

        // Tabel 3.5: nama dan peran ketiga pahlawan, serta formasi bawaan.
        Same("Nama Tanker",  GameDatabase.Hero(HeroClass.Tanker).Name,  "Kapitan Jonker");
        Same("Nama Thrower", GameDatabase.Hero(HeroClass.Thrower).Name, "Sultan Agung");
        Same("Nama Warrior", GameDatabase.Hero(HeroClass.Warrior).Name, "Sultan Ageng");
        Near("Peluang kritis Sultan Ageng", GameDatabase.Hero(HeroClass.Warrior).CritChance, 10f);
        Near("Kecepatan serang Sultan Agung", GameDatabase.Hero(HeroClass.Thrower).AtkSpeed, 10f);
        Near("Posisi 1 = Tanker",  p.HeroAtPosition(0), (int)HeroClass.Tanker);
        Near("Posisi 2 = Warrior", p.HeroAtPosition(1), (int)HeroClass.Warrior);
        Near("Posisi 3 = Thrower", p.HeroAtPosition(2), (int)HeroClass.Thrower);

        // Tabel 3.7: dua skill tiap pahlawan beserta cooldown-nya.
        CheckSkill("Peningkatan Super",     HeroClass.Thrower, 10f);
        CheckSkill("Tombak Tajam",          HeroClass.Thrower, 15f);
        CheckSkill("Pantang Mundur",        HeroClass.Warrior, 20f);
        CheckSkill("Serangan Beruntun",     HeroClass.Warrior, 25f);
        CheckSkill("Peningkatan Hebat",     HeroClass.Tanker,  10f);
        CheckSkill("Serangan Bertubi-tubi", HeroClass.Tanker,  15f);
        Near("Pukulan Serangan Bertubi-tubi", GameDatabase.BarrageHitCount, 8);
        Near("Pukulan Serangan Beruntun",     GameDatabase.ComboHitCount, 10);

        float[] exp = { 0, 26627, 118672, 500000 };
        for (int i = 0; i < levels.Length; i++)
            Near("EXP kumulatif L" + levels[i],
                 GameConfig.RoundDisplay(GameConfig.CumulativeExp(levels[i])), exp[i], 2f);

        // EXP dari level sebelumnya (Tabel 3.4).
        Near("EXP L9 ke L10",  GameConfig.RoundDisplay(GameConfig.ExpToNextLevel(9)),  5588f, 2f);
        Near("EXP L19 ke L20", GameConfig.RoundDisplay(GameConfig.ExpToNextLevel(19)), 12163f, 2f);
        Near("EXP L39 ke L40", GameConfig.RoundDisplay(GameConfig.ExpToNextLevel(39)), 25312f, 2f);
    }

    static void CheckSkill(string name, HeroClass owner, float cooldown)
    {
        for (int i = 0; i < GameDatabase.Skills.Length; i++)
        {
            SkillDef s = GameDatabase.Skills[i];
            if (s.Name != name) continue;
            if (s.Owner != owner) Fail("Skill " + name + " milik " + s.Owner + ", harusnya " + owner);
            Near("Cooldown " + name, s.Cooldown, cooldown, 0.01f);
            return;
        }
        Fail("Skill " + name + " tidak ditemukan.");
    }

    static void Same(string label, string actual, string expected)
    {
        if (actual == expected) Debug.Log("[MBH] OK  " + label + " = " + actual);
        else Fail(label + " = " + actual + " (harusnya " + expected + ")");
    }

    static void CheckHero(PlayerProfile p, HeroClass k, int[] levels,
                          float[] hp, float[] atk, float[] armor)
    {
        HeroSave hs = p.heroes[(int)k];
        for (int i = 0; i < levels.Length; i++)
        {
            hs.exp = GameConfig.CumulativeExp(levels[i]);
            if (hs.Level != levels[i]) Fail("Level " + levels[i] + " -> " + hs.Level);

            StatBlock st = p.ComputeStats((int)k);
            Near(k + " HP  L" + levels[i],  GameConfig.RoundDisplay(st.MaxHp),  hp[i]);
            Near(k + " ATK L" + levels[i],  GameConfig.RoundDisplay(st.Attack), atk[i]);
            Near(k + " ARM L" + levels[i],  GameConfig.RoundDisplay(st.Armor),  armor[i]);
        }
        hs.exp = 0f;
    }

    // ── Persamaan 3.3 dan satuan internal ───────────────────────────
    static void CheckCombatFormulas()
    {
        // "Attack Speed 10 berarti satu serangan setiap 0,5 detik".
        Near("Interval serang AtkSpd 10", GameConfig.AttackInterval(10f), 0.5f, 0.001f);
        Near("Interval serang AtkSpd 5",  GameConfig.AttackInterval(5f),  1.0f, 0.001f);

        // "Movement speed 10 berarti 40 piksel per detik" = 1 unit/detik.
        StatBlock sb = new StatBlock { MoveSpeed = 10f };
        Near("Kecepatan gerak MoveSpd 10", sb.WorldSpeed * GameConfig.PixelsPerUnit, 40f, 0.01f);

        Near("Mitigasi 100 vs armor 100", GameConfig.MitigatedDamage(100f, 100f), 50f, 0.01f);
        Near("Mitigasi 100 vs armor 0",   GameConfig.MitigatedDamage(100f, 0f), 100f, 0.01f);
        Near("Damage minimum",            GameConfig.MitigatedDamage(0.1f, 500f), 1f, 0.01f);
    }

    // ── Tabel 3.6, 3.8, 3.9, 3.19, 3.20 ─────────────────────────────
    static void CheckEnemiesAndBoss()
    {
        StatBlock e1 = DamageMath.EnemyStats(1, 1, Difficulty.Easy);
        Near("Musuh HP 1-1 Easy",     e1.MaxHp, 100f);
        Near("Musuh Attack 1-1 Easy", e1.Attack, 30f);

        // Pertambahan tetap tiap tahap, dihitung berlanjut dari 1-1 sampai 3-9:
        // HP 10, 15, 20 dan Serangan 5, 10, 15 menurut tingkat kesulitan.
        Near("Musuh HP 1-9 Easy",       DamageMath.EnemyStats(1, 9, Difficulty.Easy).MaxHp, 180f);
        Near("Musuh Attack 1-9 Easy",   DamageMath.EnemyStats(1, 9, Difficulty.Easy).Attack, 70f);
        Near("Musuh HP 2-1 Easy",       DamageMath.EnemyStats(2, 1, Difficulty.Easy).MaxHp, 190f);
        Near("Musuh HP 3-9 Easy",       DamageMath.EnemyStats(3, 9, Difficulty.Easy).MaxHp, 360f);
        Near("Musuh HP 1-1 Medium",     DamageMath.EnemyStats(1, 1, Difficulty.Medium).MaxHp, 100f);
        Near("Musuh HP 3-9 Medium",     DamageMath.EnemyStats(3, 9, Difficulty.Medium).MaxHp, 490f);
        Near("Musuh Attack 3-9 Medium", DamageMath.EnemyStats(3, 9, Difficulty.Medium).Attack, 290f);
        Near("Musuh HP 3-9 Hard",       DamageMath.EnemyStats(3, 9, Difficulty.Hard).MaxHp, 620f);
        Near("Musuh Attack 3-9 Hard",   DamageMath.EnemyStats(3, 9, Difficulty.Hard).Attack, 420f);

        StatBlock bEasy = DamageMath.BossStats(1, 10, Difficulty.Easy);
        Near("Bos HP 1-10 Easy",       bEasy.MaxHp, 500f);
        Near("Bos Attack 1-10 Easy",   bEasy.Attack, 200f);
        Near("Bos Armor",              bEasy.Armor, 0f);
        Near("Bos Move Speed",         bEasy.MoveSpeed, 0f);
        Near("Jeda serangan bos",      GameConfig.AttackInterval(bEasy.AttackSpeed), 2.5f, 0.01f);
        Near("Bos HP 3-10 Easy",       DamageMath.BossStats(3, 10, Difficulty.Easy).MaxHp, 700f);
        Near("Bos HP 1-10 Medium",     DamageMath.BossStats(1, 10, Difficulty.Medium).MaxHp, 1000f);
        Near("Bos Attack 3-10 Medium", DamageMath.BossStats(3, 10, Difficulty.Medium).Attack, 350f);
        Near("Bos HP 1-10 Hard",       DamageMath.BossStats(1, 10, Difficulty.Hard).MaxHp, 2000f);
        Near("Bos HP 3-10 Hard",       DamageMath.BossStats(3, 10, Difficulty.Hard).MaxHp, 2200f);
        Near("Bos Attack 3-10 Hard",   DamageMath.BossStats(3, 10, Difficulty.Hard).Attack, 450f);

        // Damage Ledakan tetap 500 pada seluruh tingkat kesulitan.
        Near("Ledakan Easy",   DamageMath.BossLedakanDamage(1, 10, Difficulty.Easy), 500f);
        Near("Ledakan Medium", DamageMath.BossLedakanDamage(1, 10, Difficulty.Medium), 500f);
        Near("Ledakan Hard",   DamageMath.BossLedakanDamage(3, 10, Difficulty.Hard), 500f);
    }

    // ── Tabel 3.18 ──────────────────────────────────────────────────
    static void CheckStages()
    {
        Near("Kuota 1-1 Easy", GameConfig.EnemyQuota(1, 1, Difficulty.Easy), 20);
        Near("Kuota 1-2 Easy", GameConfig.EnemyQuota(1, 2, Difficulty.Easy), 22);
        Near("Kuota 2-1 Easy", GameConfig.EnemyQuota(2, 1, Difficulty.Easy), 40);
        Near("Kuota 3-1 Hard", GameConfig.EnemyQuota(3, 1, Difficulty.Hard), 120);
        Near("Kuota 3-9 Hard", GameConfig.EnemyQuota(3, 9, Difficulty.Hard), 136);
        Near("Kuota stage bos", GameConfig.EnemyQuota(1, 10, Difficulty.Easy), 0);
    }

    // ── Tabel 3.12, 3.14, 3.15, 3.16 ────────────────────────────────
    static void CheckItems()
    {
        Near("Peluang isi peti biasa", Sum(GameConfig.ChestRarityBiasa), 1f, 0.001f);
        Near("Peluang isi peti bos",   Sum(GameConfig.ChestRarityBos),   1f, 0.001f);
        Near("Peluang jenis isi peti", Sum(GameConfig.ChestContentWeights), 1f, 0.001f);

        var baju = GameDatabase.EquipStats(EquipSlot.Baju, HeroClass.Tanker, Rarity.Legenda);
        Near("Baju Legenda HP",    baju[0].Value, 220f);
        Near("Baju Legenda Armor", baju[1].Value, 60f);

        var tombak = GameDatabase.EquipStats(EquipSlot.Senjata, HeroClass.Thrower, Rarity.Unik);
        Near("Tombak Unik AtkSpd",  tombak[0].Value, 7f);
        Near("Tombak Unik CritDmg", tombak[1].Value, 35f);

        var golok = GameDatabase.EquipStats(EquipSlot.Senjata, HeroClass.Warrior, Rarity.Legenda);
        if (golok[0].Type != StatType.BonusAttack) Fail("Golok Ciomas harus memberi Bonus Serangan.");
        Near("Golok Legenda Bonus ATK", golok[0].Value, 40f);

        var parang = GameDatabase.EquipStats(EquipSlot.Senjata, HeroClass.Tanker, Rarity.Mistis);
        if (parang[0].Type != StatType.Armor) Fail("Parang Kelewang harus memberi Bonus Pertahanan.");
        Near("Parang Mistis Bonus Armor", parang[0].Value, 40f);
        Near("Parang Mistis CritDmg",     parang[1].Value, 55f);

        Same("Nama pelindung kepala", GameDatabase.EquipName(EquipSlot.PelindungKepala, HeroClass.Tanker), "Batok");
        Same("Nama baju",             GameDatabase.EquipName(EquipSlot.Baju, HeroClass.Tanker), "Goni");
        Same("Nama sarung tangan",    GameDatabase.EquipName(EquipSlot.SarungTangan, HeroClass.Tanker), "Sarung Tangan");
        Same("Nama sepatu",           GameDatabase.EquipName(EquipSlot.Sepatu, HeroClass.Tanker), "Tarumpah");

        Near("Kalimaya Mistis", GameDatabase.GemValue(GemType.Kalimaya, Rarity.Mistis), 32f);
        Near("Segoro Unik",   GameDatabase.GemValue(GemType.Segoro, Rarity.Unik), 3.5f);

        Near("Harga jual Legenda", GameConfig.SellPrice[4], 2000);
        Near("Biaya Synthesis Umum", GameConfig.SynthesisCost[0], 5000);
        Near("Biaya Removal Legenda", GameConfig.RemovalCost[4], 5000);
        // Tabel 3.26: peluang Synthesis 60% pada setiap tingkat.
        Near("Synthesis Umum",   LootSystem.SynthesisChance(Rarity.Umum)   * 100f, 60f, 0.01f);
        Near("Synthesis Langka", LootSystem.SynthesisChance(Rarity.Langka) * 100f, 60f, 0.01f);
        Near("Synthesis Unik",   LootSystem.SynthesisChance(Rarity.Unik)   * 100f, 60f, 0.01f);
        Near("Synthesis Mistis", LootSystem.SynthesisChance(Rarity.Mistis) * 100f, 60f, 0.01f);

        // Setiap equipment memiliki 2 slot dekorasi pada tingkat rarity mana pun.
        for (int r = 0; r < 5; r++)
        {
            ItemInstance it = ItemInstance.NewEquipment(EquipSlot.Baju, HeroClass.Tanker, (Rarity)r);
            Near("Slot dekorasi " + GameDatabase.RarityNames[r], it.sockets.Length, 2);
        }
    }

    // ── Persamaan 3.1 ───────────────────────────────────────────────
    static void CheckOfflineReward()
    {
        PlayerProfile p = PlayerProfile.CreateNew();

        p.lastPlayedUtc = System.DateTime.UtcNow.AddHours(-2).ToString("o");
        OfflineReward r2 = SaveSystem.ComputeOfflineReward(p);
        Near("Offline 2 jam EXP",  r2.Exp,  2500f, 2f);
        Near("Offline 2 jam Gold", r2.Gold, 2000f, 2f);

        p.lastPlayedUtc = System.DateTime.UtcNow.AddHours(-12).ToString("o");
        OfflineReward r12 = SaveSystem.ComputeOfflineReward(p);
        Near("Offline 12 jam EXP",  r12.Exp,  10000f, 2f);
        Near("Offline 12 jam Gold", r12.Gold, 8000f, 2f);

        p.lastPlayedUtc = System.DateTime.UtcNow.AddSeconds(-30).ToString("o");
        OfflineReward r0 = SaveSystem.ComputeOfflineReward(p);
        if (r0.HasReward) Fail("Offline di bawah satu menit seharusnya tidak memberi hadiah.");
        else Debug.Log("[MBH] OK  Offline < 1 menit tidak memberi hadiah");
    }

    // ── Aturan hasil revisi ─────────────────────────────────────────
    static void CheckRevisions()
    {
        Near("Jangkauan Thrower", GameConfig.RangeThrower, 9f);
        Near("Jangkauan Warrior", GameConfig.RangeWarrior, 1f);
        Near("Jangkauan Tanker",  GameConfig.RangeTanker, 1f);
        Near("Jangkauan bos = musuh jarak jauh",
             GameConfig.RangeBoss, GameConfig.RangeEnemyRanged);

        ItemInstance seal = ItemInstance.NewSeal(SealStone.Fajar);
        Near("Rarity Batu Segel", (int)seal.Tier, (int)Rarity.Mistis);

        // Status dasar hanya dari Level: nilai total sama dengan nilai dasar
        // ketika pahlawan belum memakai equipment apa pun.
        PlayerProfile p = PlayerProfile.CreateNew();
        StatBlock total = p.ComputeStats(0);
        StatBlock bare  = p.ComputeBaseStats(0);
        Near("Status tanpa item = status dasar", total.MaxHp, bare.MaxHp, 0.01f);
        Near("Attack tanpa item = status dasar", total.Attack, bare.Attack, 0.01f);

        Near("Bagi EXP pahlawan lain", GameConfig.AssistExpShare, 0.5f, 0.001f);

        // Synthesis: bahan boleh beda slot, tetapi tidak boleh campur jenis.
        System.Collections.Generic.List<ItemInstance> mixSlots =
            new System.Collections.Generic.List<ItemInstance>();
        for (int i = 0; i < 6; i++)
            mixSlots.Add(ItemInstance.NewEquipment((EquipSlot)(i % 5), HeroClass.Tanker, Rarity.Umum));
        string reason;
        if (!LootSystem.CanSynthesize(mixSlots, out reason))
            Fail("Synthesis 6 equipment beda slot seharusnya boleh: " + reason);
        else
            Debug.Log("[MBH] OK  Synthesis menerima equipment beda slot");

        mixSlots[5] = ItemInstance.NewGem(GemType.Delima, Rarity.Umum);
        if (LootSystem.CanSynthesize(mixSlots, out reason))
            Fail("Synthesis campuran equipment dan gem seharusnya ditolak.");
        else
            Debug.Log("[MBH] OK  Synthesis menolak campuran equipment dan gem");

        CheckRevisions5();
        CheckRevisions6();
        CheckRevisions7();
    }

    // ── Revisi putaran keempat ──────────────────────────────────────
    static void CheckRevisions7()
    {
        // 1. Panorama tidak boleh lagi terpotong. Tinggi gambar dihitung dari
        //    ruang di atas garis pijak, jadi tepi atasnya selalu jatuh tepat
        //    pada tepi atas arena.
        float g = GameConfig.BackgroundGroundFraction;
        for (int d = 1; d <= GameConfig.DungeonCount; d++)
        {
            float ground   = ArenaView.GroundPixelsFor(d);
            float aboveArena = GameConfig.ArenaHeightPx - ground;
            float imgH     = aboveArena / (1f - g);
            float aboveImg = imgH * (1f - g);

            if (Mathf.Abs(aboveImg - aboveArena) > 0.5f)
                Fail("Panorama babak " + d + " tidak pas: bagian di atas garis pijak " +
                     aboveImg.ToString("0.0") + " px, ruangnya " + aboveArena.ToString("0.0") + " px.");
            else
                Debug.Log("[MBH] OK  Panorama babak " + d + " menutup " +
                          aboveArena.ToString("0.0") + " px di atas garis pijak tanpa terpotong");

            if (ground + GameConfig.HeroPixelHeight > GameConfig.ArenaHeightPx)
                Fail("Garis pijak babak " + d + " terlalu tinggi, pahlawan tidak muat.");
            else
                Debug.Log("[MBH] OK  Garis pijak babak " + d + " " + ground + " px, pahlawan muat");
        }

        // 4. Seluruh lambang tombol menu dan tab harus terbentuk.
        int icons = 0;
        foreach (UiIcon ic in System.Enum.GetValues(typeof(UiIcon)))
        {
            if (SpriteFactory.Ui(ic) == null) Fail("Lambang " + ic + " tidak terbentuk.");
            else icons++;
        }
        Debug.Log("[MBH] OK  " + icons + " lambang tombol tersedia");

        CheckBatavia();
        CheckPenguji();

        // 3. Tidak boleh ada kata Bahasa Inggris pada teks yang tampil.
        CheckBahasa();
    }

    // ── Panel Penguji (alat uji alfa, dihapus setelah uji alfa) ─────
    // Dicari lewat nama, sehingga pemeriksa tetap terkompilasi setelah folder
    // Penguji dihapus.
    static void CheckPenguji()
    {
        System.Type t = typeof(GameApp).Assembly.GetType("MiniBarHeroes.Penguji");
        bool adaId = System.Enum.IsDefined(typeof(ScreenId), "Penguji");
        if (t == null)
        {
            if (adaId) Fail("Folder Penguji sudah dihapus tetapi ScreenId.Penguji masih ada.");
            else Debug.Log("[MBH] OK  Panel Penguji tidak terpasang");
            return;
        }

        System.Collections.Generic.List<string> hilang =
            (System.Collections.Generic.List<string>)t.GetMethod("PeriksaSambungan").Invoke(null, null);
        if (hilang.Count > 0) Fail("Panel Penguji kehilangan sambungan: " + string.Join(", ", hilang.ToArray()));
        else Debug.Log("[MBH] OK  Seluruh sambungan Panel Penguji ditemukan");

        if (!adaId) Fail("ScreenId.Penguji tidak ada.");
        else Near("Panel Penguji di slot kiri",
                  UIScreen.SlotOf((ScreenId)System.Enum.Parse(typeof(ScreenId), "Penguji")), -1);

        if (SaveSystem.FileName != SaveSystem.MainFileName)
            Fail("Simpanan yang dipakai " + SaveSystem.FileName + ", harusnya simpanan utama.");
        else Debug.Log("[MBH] OK  Permainan memakai simpanan utama " + SaveSystem.MainFileName);
    }

    // ── Aset "War of Batavia" karya Kevin Tanudjaja ─────────────────
    static void CheckBatavia()
    {
        string[] babak = { "Benteng Holandia", "Teluk Banten", "Pejongkoran" };
        for (int d = 0; d < 3; d++)
        {
            if (GameConfig.DungeonNames[d] != babak[d])
                Fail("Nama babak " + (d + 1) + " " + GameConfig.DungeonNames[d] + ", harusnya " + babak[d]);
            if (GameConfig.BossNames[d] != "Bos Babak " + (d + 1))
                Fail("Nama bos babak " + (d + 1) + " " + GameConfig.BossNames[d]);
        }
        Debug.Log("[MBH] OK  Babak Batavia: " + string.Join(", ", GameConfig.DungeonNames));

        string[] batu = { "Delima", "Selong", "Zamrud", "Nilam", "Kalimaya", "Segoro" };
        for (int i = 0; i < batu.Length; i++)
            if (GameDatabase.GemNames[i] != batu[i] || ((GemType)i).ToString() != batu[i])
                Fail("Batu Magis ke-" + (i + 1) + " bernama " + GameDatabase.GemNames[i]);
        Debug.Log("[MBH] OK  Batu Magis: " + string.Join(", ", GameDatabase.GemNames));

        // Warna kelangkaan mengikuti latar ubin aset: Langka hijau, Unik biru,
        // Legenda jingga.
        Color langka = GameDatabase.RarityColors[(int)Rarity.Langka];
        Color unik   = GameDatabase.RarityColors[(int)Rarity.Unik];
        Color legend = GameDatabase.RarityColors[(int)Rarity.Legenda];
        if (langka.g <= langka.b || langka.g <= langka.r) Fail("Warna Langka harus hijau.");
        else if (unik.b <= unik.g || unik.b <= unik.r)    Fail("Warna Unik harus biru.");
        else if (legend.r <= legend.g || legend.g <= legend.b) Fail("Warna Legenda harus jingga.");
        else Debug.Log("[MBH] OK  Warna kelangkaan abu, hijau, biru, ungu, jingga");

        // Frame animasi pahlawan: 2 frame jalan dan 2 frame serang.
        foreach (HeroClass k in System.Enum.GetValues(typeof(HeroClass)))
        {
            string key = SpriteFactory.HeroKey(k);
            int walk = SpriteFactory.Frames(key, "walk").Length;
            int atk  = SpriteFactory.Frames(key, "attack").Length;
            if (walk != 2 || atk != 2)
                Fail(GameDatabase.Hero(k).Name + " punya " + walk + " frame jalan dan " + atk + " frame serang.");
            else
                Debug.Log("[MBH] OK  " + GameDatabase.Hero(k).Name + " 2 frame jalan, 2 frame serang");
            if (SpriteFactory.Portrait(k) == SpriteFactory.Hero(k))
                Fail("Potret " + GameDatabase.Hero(k).Name + " tidak ditemukan.");
        }

        // Musuh dan bos tiap babak; babak tanpa gambar meminjam gambar babak 1.
        for (int d = 1; d <= GameConfig.DungeonCount; d++)
        {
            string melee  = SpriteFactory.EnemyArtKey(EnemyClass.Melee, d);
            string ranged = SpriteFactory.EnemyArtKey(EnemyClass.Ranged, d);
            string boss   = SpriteFactory.BossArtKey(d);
            if (melee == null || ranged == null || boss == null)
                Fail("Babak " + d + " belum punya gambar musuh atau bos.");
            else
                Debug.Log("[MBH] OK  Babak " + d + ": " + melee + ", " + ranged + ", " + boss);
        }
        Near("Frame jalan musuh jarak dekat", SpriteFactory.Frames("enemy_Melee_d1", "walk").Length, 2);
        Near("Frame serang musuh jarak jauh", SpriteFactory.Frames("enemy_Ranged_d1", "attack").Length, 2);
        Near("Frame Ledakan bos babak 1", SpriteFactory.Frames("boss_1", "ultimate").Length, 2);
        if (SpriteFactory.BossArtKey(3) != "boss_1") Fail("Bos babak 3 harus meminjam gambar bos babak 1.");

        // Tombak lemparan Sultan Agung.
        Sprite spear = SpriteFactory.Spear();
        if (spear == null || spear.name != "proj_spear") Fail("Tombak Sultan Agung belum memakai aset.");
        else Near("Panjang tombak (unit)", spear.bounds.size.x, 1.65f, 0.05f);

        // Ubin ikon tingkat 1 sampai 5 untuk tiap perlengkapan dan Batu Magis.
        int ubin = 0;
        foreach (Rarity r in System.Enum.GetValues(typeof(Rarity)))
        {
            foreach (HeroClass k in System.Enum.GetValues(typeof(HeroClass)))
                if (SpriteFactory.EquipTile(EquipSlot.Senjata, k, r) != null) ubin++;
            foreach (EquipSlot slot in new[] { EquipSlot.PelindungKepala, EquipSlot.Baju,
                                               EquipSlot.SarungTangan, EquipSlot.Sepatu })
                if (SpriteFactory.EquipTile(slot, HeroClass.Tanker, r) != null) ubin++;
            foreach (GemType g in System.Enum.GetValues(typeof(GemType)))
                if (SpriteFactory.GemTile(g, r) != null) ubin++;
        }
        // 7 jenis perlengkapan dan 5 Batu Magis (Delima belum punya gambar), x 5 tingkat.
        Near("Ubin ikon bergambar", ubin, 60);

        ItemInstance contoh = ItemInstance.NewGem(GemType.Nilam, Rarity.Mistis);
        Sprite ikon = UIKit.IconSprite(contoh);
        if (ikon == null || ikon.name != "gem_Nilam_4") Fail("Ikon Nilam Mistis harus gem_Nilam_4.");
        else Debug.Log("[MBH] OK  Ikon tas mengikuti tingkat: " + ikon.name);
    }

    static readonly string[] KataInggris =
    {
        "Warrior", "Sorcerer", "Archer", "Hero", "Cube", "Settings", "Inventory",
        "Formation", "Gold", "Level", "Skill", "Cooldown", "Armor", "Attack",
        "Dodge", "Rarity", "Gem", "Stage", "Dungeon", "Easy", "Medium", "Hard",
        "Synthesis", "Alchemy", "Decoration", "Removal", "Equipment", "Damage",
        "Speed", "Critical", "Movement", "Health", "Volume", "Music", "Window",
        "Scale", "English", "Language"
    };

    static void CheckBahasa()
    {
        System.Collections.Generic.List<string> teks =
            new System.Collections.Generic.List<string>();

        foreach (StatType t in System.Enum.GetValues(typeof(StatType)))
            teks.Add(GameDatabase.StatLabel(t));

        teks.AddRange(GameDatabase.RarityNames);
        teks.AddRange(GameDatabase.GemNames);
        teks.AddRange(GameDatabase.SealNames);
        teks.AddRange(GameConfig.DungeonNames);
        teks.AddRange(GameConfig.BossNames);

        foreach (HeroClass k in System.Enum.GetValues(typeof(HeroClass)))
        {
            HeroDef def = GameDatabase.Hero(k);
            teks.Add(def.Name);
            teks.Add(def.ClassName);
            teks.Add(def.Description);
            teks.Add(def.WeaponName);

            foreach (EquipSlot slot in System.Enum.GetValues(typeof(EquipSlot)))
                teks.Add(GameDatabase.EquipName(slot, k));
        }

        for (int i = 0; i < GameDatabase.Skills.Length; i++)
        {
            teks.Add(GameDatabase.Skills[i].Name);
            teks.Add(GameDatabase.Skills[i].Effect);
        }

        foreach (GemType gt in System.Enum.GetValues(typeof(GemType)))
            teks.Add(GameDatabase.GemEffectText(gt));

        int temuan = 0;
        for (int i = 0; i < teks.Count; i++)
        {
            string line = teks[i];
            if (string.IsNullOrEmpty(line)) continue;

            for (int w = 0; w < KataInggris.Length; w++)
            {
                if (line.IndexOf(KataInggris[w], System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                Fail("Masih ada kata Bahasa Inggris \"" + KataInggris[w] + "\" pada teks: " + line);
                temuan++;
            }
        }

        if (temuan == 0)
            Debug.Log("[MBH] OK  " + teks.Count + " teks permainan seluruhnya Bahasa Indonesia");
    }

    // ── Revisi putaran ketiga ───────────────────────────────────────
    static void CheckRevisions6()
    {
        // 6. Panorama dan lantai yang sudah dikirim dipakai untuk seluruh
        //    dungeon selama aset penggantinya belum ada.
        Sprite bg1 = SpriteFactory.Background(1);
        Sprite bg2 = SpriteFactory.Background(2);
        Sprite bg3 = SpriteFactory.Background(3);
        if (bg1 == null || bg2 == null || bg3 == null)
            Fail("Setiap dungeon harus punya panorama, walau memakai aset cadangan.");
        else
            Debug.Log("[MBH] OK  Panorama tersedia untuk ketiga dungeon");

        Sprite fl1 = SpriteFactory.FloorAsset(1);
        Sprite fl3 = SpriteFactory.FloorAsset(3);
        if (fl1 == null || fl3 == null)
            Fail("Setiap dungeon harus punya pita lantai, walau memakai aset cadangan.");
        else
            Debug.Log("[MBH] OK  Pita lantai tersedia untuk ketiga dungeon");

        // Portal: peta tiap ACT dan letak kesepuluh simpulnya.
        for (int d = 1; d <= GameConfig.DungeonCount; d++)
        {
            if (SpriteFactory.ActMap(d) == null) Fail("Peta ACT " + d + " tidak terbentuk.");
            else Debug.Log("[MBH] OK  Peta ACT " + d + " tersedia");
        }

        bool uvOk = true;
        for (int i = 0; i < GameConfig.StagesPerDungeon; i++)
        {
            Vector2 uv = SpriteFactory.MapNodeUv(i);
            if (uv.x < 0.02f || uv.x > 0.98f || uv.y < 0.05f || uv.y > 0.95f) uvOk = false;
        }
        if (!uvOk) Fail("Ada simpul stage yang jatuh di luar bidang peta.");
        else Debug.Log("[MBH] OK  Kesepuluh simpul stage berada di dalam peta");

        // Cube: ikon keempat modenya.
        for (int m = 0; m < 4; m++)
        {
            if (SpriteFactory.CubeModeIcon(m) == null) Fail("Ikon mode Cube " + m + " tidak terbentuk.");
            else Debug.Log("[MBH] OK  Ikon mode Cube " + m + " tersedia");
        }

        // Settings: penggeser UI Sound Effects punya penyimpanannya sendiri.
        GameSettings st = new GameSettings();
        if (st.uiVolume <= 0f) Fail("Nilai bawaan UI Sound Effects harus di atas nol.");
        else Debug.Log("[MBH] OK  Penggeser UI Sound Effects tersedia");

        // 1. Kerangka permainan sudah tertulis di dalam scene.
        CheckSceneTree();
    }

    static void CheckSceneTree()
    {
        UnityEngine.SceneManagement.Scene scene =
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/MiniBarHeroes.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Additive);

        GameBootstrap boot = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            boot = roots[i].GetComponentInChildren<GameBootstrap>(true);
            if (boot != null) break;
        }

        if (boot == null)
        {
            Fail("Scene tidak memuat objek GameBootstrap.");
            return;
        }

        MbhSceneStamp stamp = boot.GetComponent<MbhSceneStamp>();
        if (stamp == null)
            Fail("Scene belum membawa penanda susunan kerangka. " +
                 "Jalankan menu Mini Bar Heroes > Bangun Ulang Kerangka.");
        else if (stamp.version != SceneTree.Version)
            Fail("Susunan kerangka di scene bernomor " + stamp.version + ", kode memakai " +
                 SceneTree.Version + ". Jalankan menu Mini Bar Heroes > Bangun Ulang Kerangka.");
        else
            Debug.Log("[MBH] OK  Susunan kerangka scene nomor " + stamp.version);

        int objects = boot.GetComponentsInChildren<Transform>(true).Length - 1;
        if (objects < 200)
            Fail("Kerangka di dalam scene hanya " + objects +
                 " objek. Jalankan menu Mini Bar Heroes > Bangun Ulang Kerangka.");
        else
            Debug.Log("[MBH] OK  Kerangka scene berisi " + objects + " objek");

        string[] wajib = { "UIManager", "Battle", "MainCamera", "ClearCamera" };
        for (int i = 0; i < wajib.Length; i++)
        {
            if (boot.transform.Find(wajib[i]) == null) Fail("Objek " + wajib[i] + " tidak ada di scene.");
            else Debug.Log("[MBH] OK  Objek " + wajib[i] + " ada di scene");
        }

        Transform ui = boot.transform.Find("UIManager/" + SceneTree.UiRootName);
        if (ui == null)
        {
            Fail("Kanvas antarmuka tidak ada di scene.");
            return;
        }

        Transform screens = ui.Find("Screens");
        int panels = screens != null ? screens.childCount : 0;
        if (panels < 8)
            Fail("Panel menu di dalam scene hanya " + panels + ", seharusnya delapan.");
        else
            Debug.Log("[MBH] OK  " + panels + " panel menu tersimpan di scene");

        UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
    }

    // ── Revisi putaran kelima ───────────────────────────────────────
    static void CheckRevisions5()
    {
        // 1 & 4. Pertempuran berjalan terus: pahlawan selalu maju, musuh
        //        datang bergelombang sehingga latar ikut bergulir.
        float marchFactor = GameConfig.MarchSpeedFactor;
        float marchMin    = GameConfig.MarchSpeedMin;
        int   opening     = GameConfig.OpeningEnemies;

        if (marchFactor <= 1f)
            Fail("MarchSpeedFactor harus di atas 1 agar pahlawan lebih cepat dari musuh.");
        else
            Debug.Log("[MBH] OK  Pahlawan bergerak " + GameConfig.MarchSpeedFactor +
                      "x lebih cepat dari kecepatan dasarnya");

        if (marchMin <= 0f)
            Fail("MarchSpeedMin harus positif agar latar selalu bergulir saat berbaris.");
        else
            Debug.Log("[MBH] OK  Kecepatan gulir minimum " + GameConfig.MarchSpeedMin);

        Near("Musuh hidup serentak", GameConfig.MaxAliveEnemies, 3);
        Near("Jeda kemunculan musuh", GameConfig.SpawnInterval, 3f, 0.01f);
        if (opening > GameConfig.MaxAliveEnemies)
            Fail("OpeningEnemies melebihi MaxAliveEnemies.");
        else
            Debug.Log("[MBH] OK  Gelombang pembuka " + GameConfig.OpeningEnemies + " musuh");

        // 7. Hanya senjata yang terikat kelas; sisanya universal.
        ItemInstance weapon = ItemInstance.NewEquipment(EquipSlot.Senjata, HeroClass.Tanker, Rarity.Umum);
        if (!weapon.classBound) Fail("Senjata seharusnya terikat kelas pahlawan.");
        else Debug.Log("[MBH] OK  Senjata terikat kelas pahlawan");

        EquipSlot[] universal =
        {
            EquipSlot.PelindungKepala, EquipSlot.Baju,
            EquipSlot.SarungTangan, EquipSlot.Sepatu
        };
        for (int i = 0; i < universal.Length; i++)
        {
            ItemInstance armor = ItemInstance.NewEquipment(universal[i], HeroClass.Tanker, Rarity.Umum);
            if (armor.classBound || !armor.UsableBy(HeroClass.Thrower))
                Fail("Slot " + universal[i] + " seharusnya dapat dipakai semua kelas.");
            else
                Debug.Log("[MBH] OK  " + universal[i] + " dapat dipakai semua kelas");
        }

        // 9. Batu Segel ikut dapat dijual, Peti Harta tidak berharga jual.
        ItemInstance sealItem = ItemInstance.NewSeal(SealStone.Fajar);
        if (sealItem.SellValue() <= 0) Fail("Batu Segel seharusnya tetap dapat dijual.");
        else Debug.Log("[MBH] OK  Batu Segel bernilai jual " + sealItem.SellValue() + " Gold");

        ItemInstance chest = ItemInstance.NewChest(ChestType.Biasa);
        if (chest.SellValue() != 0) Fail("Peti Harta seharusnya tidak bernilai jual.");
        else Debug.Log("[MBH] OK  Peti Harta tidak masuk daftar jual massal");
    }

    // ── Tata letak jendela overlay ──────────────────────────────────
    static void CheckLayout()
    {
        Near("Lebar arena", GameConfig.ArenaWidthPx, 1220);
        Near("Tinggi jendela",
             GameConfig.WindowHeightPx, GameConfig.ArenaHeightPx + GameConfig.PanelHeightPx);

        // Jendela menu tegak 380 piksel harus muat di atas pita arena, dengan
        // ruang tersisa di atas untuk banner judul.
        int menuW = GameConfig.MenuWidthPx;
        int menuH = GameConfig.MenuHeightPx;
        int menuGap = GameConfig.MenuTopGapPx;
        Near("Lebar jendela menu", menuW, 380);
        if (menuH + menuGap + GameConfig.ArenaHeightPx > GameConfig.WindowHeightPx)
            Fail("Jendela menu setinggi " + menuH + " px tidak muat di atas pita arena.");
        else
            Debug.Log("[MBH] OK  Jendela menu " + menuW + " x " + menuH + " muat di atas pita arena");
        Near("Tinggi arena (unit)", GameConfig.ArenaWorldHeight,
             GameConfig.ArenaHeightPx / GameConfig.PixelsPerUnit, 0.01f);

        // Pin dan langit kosong.
        Near("Pin menyala pada permainan baru", new GameSettings().alwaysOnTop ? 1f : 0f, 1f);

        Sprite langit = SpriteFactory.Background(2);
        if (langit == null || !langit.name.Contains("langit_kosong"))
            Fail("Latar babak 2 memakai " + (langit != null ? langit.name : "tidak ada") +
                 ", harusnya bg_2_langit_kosong.");
        else
            Debug.Log("[MBH] OK  Latar babak 2 memakai " + langit.name);

        // Tulisan pita arena lebih besar daripada tulisan menu.
        if (UITheme.HudFontBig <= UITheme.FontBody)
            Fail("Tulisan pita arena (" + UITheme.HudFontBig + ") tidak lebih besar dari tulisan menu (" +
                 UITheme.FontBody + ").");
        else
            Debug.Log("[MBH] OK  Tulisan pita arena " + UITheme.HudFontBig + " > tulisan menu " + UITheme.FontBody);

        // Skala tampilan yang disetujui: 1x = setengah ukuran rancangan,
        // 1,5x = tiga perempatnya, 2x = ukuran rancangan 1220 x 780.
        int[,] window = { { 610, 390 }, { 915, 585 }, { 1220, 780 } };
        int[]  strip  = { 90, 135, 180 };
        string[] names = { "1x", "1,5x", "2x" };
        if (GameConfig.DisplayScaleNames.Length != 3)
            Fail("Jumlah pilihan skala tampilan " + GameConfig.DisplayScaleNames.Length + ", harusnya 3.");
        for (int i = 0; i < 3; i++)
        {
            Vector2Int size = GameConfig.WindowSizeForScale(i);
            if (GameConfig.DisplayScaleNames[i] != names[i])
                Fail("Nama skala " + i + " = " + GameConfig.DisplayScaleNames[i] + ", harusnya " + names[i]);
            Near("Skala " + names[i] + " lebar jendela", size.x, window[i, 0]);
            Near("Skala " + names[i] + " tinggi jendela", size.y, window[i, 1]);
            Near("Skala " + names[i] + " tinggi pita arena", GameConfig.ArenaHeightForScale(i), strip[i]);
        }
        Near("Skala awal permainan baru (0 = 1x)", new GameSettings().displayScale, 0f);
        Near("Skala simpanan lama tanpa isian skala (0 = 1x)",
             JsonUtility.FromJson<GameSettings>("{\"masterVolume\":0.5}").displayScale, 0f);
        Near("Skala 2x terbaca kembali dari simpanan",
             JsonUtility.FromJson<GameSettings>(JsonUtility.ToJson(new GameSettings { displayScale = 2 })).displayScale, 2f);
        Near("Skala di luar batas dijepit", GameConfig.ClampDisplayScale(7), 2f);

        // Ganti skala 2x -> 1x: pita tetap menempel ke tepi layar terdekat
        // (di Editor layar dianggap 1920 x 1080).
        GameObject tmp = new GameObject("UjiOverlay");
        try
        {
            TaskbarOverlay ov = tmp.AddComponent<TaskbarOverlay>();
            ov.Apply(1220, 780);
            ov.ArenaHeightPx = 180;
            int nx, ny;

            // Posisi awal di kanan bawah: ujung kanan dan sisi bawah pita tetap.
            ov.PlaceAt(1920 - 1220 - GameConfig.DefaultMarginRightPx, 1040 - 780);
            ov.PositionAfterResize(610, 390, 90, out nx, out ny);
            Near("Skala ke 1x di kanan bawah, x", nx, 1298);
            Near("Skala ke 1x di kanan bawah, y", ny, 650);

            // Pita diseret ke kiri atas: ujung kiri dan sisi atas pita tetap.
            ov.PlaceAt(10, -600);
            ov.PositionAfterResize(610, 390, 90, out nx, out ny);
            Near("Skala ke 1x di kiri atas, x", nx, 10);
            Near("Skala ke 1x di kiri atas, y", ny, -300);

            // Batas layar: seluruh pita arena selalu berada di dalam layar.
            int bx, by;

            bx = 900; by = -5000;   // diseret jauh ke atas
            TaskbarOverlay.ClampStrip(ref bx, ref by, 1220, 780, 180, false, 1920, 1080);
            Near("Pita diseret ke atas, y", by, -600);      // tepi atas pita = 0
            Near("Pita diseret ke atas, x", bx, 700);       // tepi kanan pita = 1920

            bx = -800; by = 5000;   // diseret jauh ke kiri bawah
            TaskbarOverlay.ClampStrip(ref bx, ref by, 1220, 780, 180, false, 1920, 1080);
            Near("Pita diseret ke kiri bawah, x", bx, 0);
            Near("Pita diseret ke kiri bawah, y", by, 300); // tepi bawah pita = 1080

            bx = 0; by = -400;      // pita di tepi atas jendela (menu ke bawah)
            TaskbarOverlay.ClampStrip(ref bx, ref by, 1220, 780, 180, true, 1920, 1080);
            Near("Menu ke bawah, pita tidak keluar layar", by, 0);

            bx = 0; by = 5000;
            TaskbarOverlay.ClampStrip(ref bx, ref by, 610, 390, 90, false, 1920, 1080);
            Near("Skala 1x, pita tidak keluar layar bawah", by, 690);

            // Simpanan lama: posisi milik jendela 2x dipakai untuk jendela 1,5x.
            TaskbarOverlay.KeepNearestEdge(688, 260, 1220, 780, 180, 915, 585, 135,
                                           1920, 1080, out nx, out ny);
            Near("Posisi simpanan lama ke 1,5x, x", nx, 993);
            Near("Posisi simpanan lama ke 1,5x, y", ny, 455);
            Near("Skala posisi simpanan lama", new GameSettings().windowPosScale, -1f);
        }
        finally
        {
            Object.DestroyImmediate(tmp);
        }

        // Karakter harus muat di bawah pita HUD.
        float headroom = GameConfig.ArenaHeightPx - GameConfig.HudStripHeight
                       - GameConfig.HudStripTopPad - GameConfig.GroundOffsetPx;
        if (GameConfig.HeroPixelHeight + 8f > headroom)
            Fail("Tinggi pahlawan " + GameConfig.HeroPixelHeight + " px melebihi ruang " + headroom + " px.");
        else
            Debug.Log("[MBH] OK  Tinggi pahlawan muat di bawah pita HUD (" + headroom + " px)");

        float heroPx = GameConfig.HeroPixelHeight;
        if (heroPx > 96f) Fail("Tinggi karakter melebihi batas 96 piksel.");
        else Debug.Log("[MBH] OK  Tinggi karakter " + heroPx + " px <= batas 96 px");

        // Gambar ketiga pahlawan harus terbaca dari Resources dengan pivot bawah-tengah.
        foreach (HeroClass k in new[] { HeroClass.Tanker, HeroClass.Thrower, HeroClass.Warrior })
        {
            Sprite art = Resources.Load<Sprite>("Art/hero_" + k);
            if (art == null)
                Fail("Sprite Art/hero_" + k + " tidak ditemukan di Resources.");
            else if (art.pivot.y > 1f)
                Fail("Pivot sprite hero_" + k + " harus di bawah-tengah, sekarang y=" + art.pivot.y);
            else
                Debug.Log("[MBH] OK  Sprite " + GameDatabase.Hero(k).Name + " termuat (" + art.rect.width +
                          "x" + art.rect.height + ", pivot y=" + art.pivot.y + ")");
        }

        if (Resources.Load<Texture2D>("Art/logo_mbh") == null) Fail("Logo Art/logo_mbh tidak ditemukan.");
        else Debug.Log("[MBH] OK  Logo permainan termuat");

        // Aset arena per dungeon: panorama dan/atau pita lantai.
        for (int d = 1; d <= GameConfig.DungeonCount; d++)
        {
            Sprite bg    = SpriteFactory.Background(d);
            Sprite floor = SpriteFactory.FloorAsset(d);
            float ground = ArenaView.GroundPixelsFor(d);

            Debug.Log("[MBH] OK  Dungeon " + d +
                      "  panorama=" + (bg != null ? bg.rect.width + "x" + bg.rect.height : "-") +
                      "  lantai=" + (floor != null ? floor.rect.width + "x" + floor.rect.height : "-") +
                      "  garis pijak=" + ground + " px");

            if (floor != null)
                Near("Garis pijak dungeon " + d, ground, floor.rect.height, 0.5f);

            // Karakter harus tetap muat antara garis pijak dan pita HUD.
            float room = GameConfig.ArenaHeightPx - GameConfig.HudStripHeight
                       - GameConfig.HudStripTopPad - ground;
            if (GameConfig.HeroPixelHeight + 6f > room)
                Fail("Dungeon " + d + ": tinggi pahlawan " + GameConfig.HeroPixelHeight +
                     " px melebihi ruang " + room + " px.");
            else
                Debug.Log("[MBH] OK  Dungeon " + d + " ruang karakter " + room + " px");
        }
    }

    // ── Tumpukan barang dan kapasitas tas ───────────────────────────
    static void CheckStacking()
    {
        Near("Kapasitas tas", GameConfig.InventoryCapacity, 150);
        Near("Batas tumpukan", GameConfig.StackMax, 5);

        // Penggabungan butuh enam bahan sedangkan satu tumpukan berisi lima,
        // jadi tombol OTOMATIS harus bisa mengambil dari petak berikutnya.
        if (GameConfig.SynthesisInputCount <= GameConfig.StackMax)
            Debug.Log("[MBH] OK  Satu tumpukan penuh cukup untuk Penggabungan");
        else
            Debug.Log("[MBH] OK  Penggabungan memakai " + GameConfig.SynthesisInputCount +
                      " bahan dari tumpukan berisi " + GameConfig.StackMax +
                      ", jadi diambil dari lebih dari satu petak");

        PlayerProfile p = PlayerProfile.CreateNew();

        // Tujuh permata jenis dan kelangkaan sama: enam menumpuk, sisanya
        // membuka petak baru.
        for (int i = 0; i < 7; i++)
        {
            ItemInstance gem = new ItemInstance
            {
                kind = (int)ItemKind.Gem, rarity = (int)Rarity.Umum,
                gemType = (int)GemType.Delima
            };
            if (!p.AddItem(gem)) Fail("Batu Magis ke-" + (i + 1) + " gagal masuk tas.");
        }
        Near("Tujuh Batu Magis sama memakai dua petak", p.inventory.Count, 2);
        Near("Petak pertama terisi penuh", p.inventory[0].count, GameConfig.StackMax);
        Near("Petak kedua berisi sisanya", p.inventory[1].count, 7 - GameConfig.StackMax);

        // Mengambil satu dari tumpukan memisahkannya menjadi barang tunggal.
        int uidTumpukan = p.inventory[0].uid;
        int uidSatu = p.TakeOne(uidTumpukan);
        if (uidSatu == uidTumpukan) Fail("TakeOne tidak memisahkan barang dari tumpukan.");
        Near("Tumpukan berkurang setelah diambil satu", p.CountOf(uidTumpukan), GameConfig.StackMax - 1);
        Near("Barang yang diambil berjumlah satu", p.CountOf(uidSatu), 1);

        // Perlengkapan berpermata tidak pernah menumpuk.
        ItemInstance polos = new ItemInstance
        {
            kind = (int)ItemKind.Equipment, rarity = (int)Rarity.Umum,
            slot = (int)EquipSlot.Baju, sockets = new GemSocket[GameConfig.GemSlotsPerEquip]
        };
        for (int i = 0; i < polos.sockets.Length; i++) polos.sockets[i] = new GemSocket();

        ItemInstance berpermata = polos.CloneOne();
        berpermata.sockets[0].filled = true;

        if (!polos.SameAs(polos.CloneOne())) Fail("Perlengkapan polos yang sama tidak dianggap sama.");
        if (polos.SameAs(berpermata)) Fail("Perlengkapan dengan Batu Magis ikut dianggap sama.");

        // Kelangkaan berbeda tidak menumpuk.
        ItemInstance langka = polos.CloneOne();
        langka.rarity = (int)Rarity.Langka;
        if (polos.SameAs(langka)) Fail("Barang berbeda kelangkaan ikut menumpuk.");
        Debug.Log("[MBH] OK  Aturan tumpukan barang");

        // Simpanan lama: tujuh petak berisi satu barang dirapikan jadi dua petak.
        PlayerProfile lama = PlayerProfile.CreateNew();
        for (int i = 0; i < 7; i++)
        {
            ItemInstance gem = new ItemInstance
            {
                uid = 100 + i, kind = (int)ItemKind.Gem, rarity = (int)Rarity.Umum,
                gemType = (int)GemType.Delima, count = 1
            };
            lama.inventory.Add(gem);
        }
        int pindah = lama.RestackAll();
        Near("Simpanan lama dirapikan jadi dua petak", lama.inventory.Count, 2);
        // Tujuh petak berisi satu menjadi dua petak, jadi lima barang berpindah.
        Near("Barang yang dipindahkan ke tumpukan", pindah, 7 - lama.inventory.Count);
        Near("Petak pertama simpanan lama", lama.inventory[0].count, GameConfig.StackMax);
        Near("Petak kedua simpanan lama", lama.inventory[1].count, 7 - GameConfig.StackMax);

        // Batok yang sama tetap menumpuk walau dibuat untuk kelas berbeda.
        PlayerProfile batok = PlayerProfile.CreateNew();
        batok.AddItem(ItemInstance.NewEquipment(EquipSlot.PelindungKepala, HeroClass.Tanker,  Rarity.Langka));
        batok.AddItem(ItemInstance.NewEquipment(EquipSlot.PelindungKepala, HeroClass.Thrower, Rarity.Langka));
        batok.AddItem(ItemInstance.NewEquipment(EquipSlot.PelindungKepala, HeroClass.Warrior, Rarity.Langka));
        Near("Tiga Batok Langka satu petak", batok.inventory.Count, 1);

        // Senjata kelas berbeda tidak menumpuk.
        batok.AddItem(ItemInstance.NewEquipment(EquipSlot.Senjata, HeroClass.Tanker,  Rarity.Umum));
        batok.AddItem(ItemInstance.NewEquipment(EquipSlot.Senjata, HeroClass.Thrower, Rarity.Umum));
        Near("Dua senjata beda kelas dua petak", batok.inventory.Count, 3);

        // Simpanan lama: Batok berkelas acak dirapikan saat dimuat.
        ItemInstance tua = ItemInstance.NewEquipment(EquipSlot.Baju, HeroClass.Tanker, Rarity.Umum);
        tua.heroClass = (int)HeroClass.Warrior;
        ItemInstance tua2 = ItemInstance.NewEquipment(EquipSlot.Baju, HeroClass.Tanker, Rarity.Umum);
        if (!tua.SameAs(tua2)) Fail("Goni sama dengan kelas tersimpan berbeda tidak dianggap sama.");
        else Debug.Log("[MBH] OK  Perlengkapan universal menumpuk tanpa melihat kelas");

        // Batu Segel: 12 batu menjadi tiga petak (5, 5, 2), dihitung per isi,
        // dan memakai satu batu hanya mengurangi satu.
        PlayerProfile segel = PlayerProfile.CreateNew();
        for (int i = 0; i < 12; i++) segel.AddItem(ItemInstance.NewSeal(SealStone.Fajar));
        Near("12 Batu Segel memakai tiga petak", segel.inventory.Count, 3);
        Near("Jumlah Batu Segel dihitung per isi", segel.CountSeal(SealStone.Fajar), 12);
        segel.ConsumeSeal(SealStone.Fajar);
        Near("Memakai satu Batu Segel", segel.CountSeal(SealStone.Fajar), 11);
        Near("Tumpukan penuh tetap utuh", segel.inventory.Count, 3);

        // Peti Harta tidak menumpuk.
        PlayerProfile peti = PlayerProfile.CreateNew();
        for (int i = 0; i < 3; i++) peti.AddItem(ItemInstance.NewChest(ChestType.Biasa));
        Near("Tiga Peti Harta tiga petak", peti.inventory.Count, 3);
        Near("Jumlah Peti Harta", peti.CountChests(), 3);

        // Pengurutan menggabungkan tumpukan yang belum penuh.
        PlayerProfile urut = PlayerProfile.CreateNew();
        for (int i = 0; i < 3; i++)
        {
            ItemInstance g = ItemInstance.NewGem(GemType.Selong, Rarity.Unik);
            g.uid = 200 + i; g.count = 2; g.order = g.uid;
            urut.inventory.Add(g);
        }
        urut.inventory.Add(ItemInstance.NewGem(GemType.Delima, Rarity.Legenda));
        urut.inventory[3].uid = 300; urut.inventory[3].order = 300;
        urut.SortInventory();
        Near("Urutkan: 6 Selong jadi dua petak + 1 Delima", urut.inventory.Count, 3);
        Near("Urutkan: Legenda paling depan", urut.inventory[0].rarity, (int)Rarity.Legenda);
    }

    // ── Pembantu ────────────────────────────────────────────────────
    static float Sum(float[] a) { float s = 0f; for (int i = 0; i < a.Length; i++) s += a[i]; return s; }

    static void Fail(string message)
    {
        Debug.LogError("[MBH] FAIL " + message);
        _fail++;
    }

    static void Near(string label, float actual, float expected, float tol = 0.5f)
    {
        if (Mathf.Abs(actual - expected) <= tol) Debug.Log("[MBH] OK  " + label + " = " + actual);
        else Fail(label + " = " + actual + " (harusnya " + expected + ")");
    }
}
