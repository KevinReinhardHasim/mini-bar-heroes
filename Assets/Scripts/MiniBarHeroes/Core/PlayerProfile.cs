using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>Data tersimpan satu pahlawan.</summary>
    [Serializable]
    public class HeroSave
    {
        public int   heroClass;              // HeroClass
        public float exp;                    // EXP kumulatif
        public int[] equipped = new int[5];  // uid item per EquipSlot, 0 = kosong
        public int   upgHp;                  // jumlah pembelian peningkatan HP
        public int   upgAtk;
        public int   upgArmor;

        public HeroClass Klass { get { return (HeroClass)heroClass; } }
        public int Level { get { return GameConfig.LevelForExp(exp); } }
    }

    /// <summary>Pengaturan pemain (layar Settings, bagian 3.1.6).</summary>
    [Serializable]
    public class GameSettings
    {
        public float generalVolume  = 1.0f;
        public float masterVolume   = 1.0f;
        public float bgmVolume      = 0.6f;
        public float sfxVolume      = 0.8f;
        public float uiVolume       = 0.8f;   // suara tombol antarmuka
        public bool  launchAtStartup;

        // Pin: permainan selalu berada di atas jendela lain. Bila dimatikan,
        // permainan tetap berjalan tetapi dapat tertutup aplikasi lain.
        public bool  alwaysOnTop = true;

        // Skala tampilan: indeks GameConfig.DisplayScaleNames (0 = 1x, 1 = 1,5x,
        // 2 = 2x). Permainan baru dan simpanan tanpa isian ini mulai dari 1,5x.
        public int   displayScale = GameConfig.DefaultDisplayScale;

        // Posisi jendela overlay hasil seretan pemain, beserta skala yang
        // berlaku saat posisi itu dicatat. -1 berarti simpanan lama, yang
        // posisinya milik jendela 2x.
        public bool  hasWindowPos;
        public int   windowX;
        public int   windowY;
        public int   windowPosScale = -1;

        // True bila pita arena berada di tepi atas jendela, yaitu ketika
        // jendela menu terbuka ke bawah pita.
        public bool  windowArenaTop;

        // Sejak 2026-11-06 arena lebih sempit daripada jendela, jadi yang
        // disimpan adalah tepi kiri arena di layar (windowY tetap tepi atas
        // jendela) beserta indeks skala yang berlaku. Simpanan lama hanya punya
        // windowX dan dibaca sekali dengan ukuran lama.
        public bool  hasStripPos;
        public int   stripX;
        public int   stripPosScale = -1;

        // True setelah Panduan singkat pernah ditutup, sehingga tidak muncul sendiri lagi.
        public bool  panduanDilihat;

        // Preferensi tampilan Inventory (Tabel 3.24).
        public int   invFilter;               // 0=Semua 1=Senjata 2=Armor 3=Gem 4=Key Item
        public int   invSort;                 // 0=Rarity 1=Jenis 2=Terbaru, -1=urutan seretan pemain
        public bool  invSortAscending;
        // Tema tampilan panel menu (2026-12-02): GameConfig.TemaKlasik atau
        // GameConfig.TemaHijau. Tema Hijau baru bisa dipilih setelah Mr Rius kalah.
        public int   tema;

        // Ketebalan arena (2026-12-02): 0,2 sampai 1. Simpanan lama tanpa isian
        // ini dibaca 0 dan dirapikan SaveSystem menjadi 1 (pekat penuh).
        public float ketebalanArena = GameConfig.KetebalanBawaan;
    }

    /// <summary>
    /// Seluruh data simpanan permainan: sumber daya, pahlawan, inventory,
    /// kemajuan kampanye, dan pengaturan.
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        public int   version = 1;
        public long  gold;
        public int   nextUid = 1;

        public HeroSave[]         heroes    = new HeroSave[GameConfig.HeroCount];
        public List<ItemInstance> inventory = new List<ItemInstance>();

        /// <summary>Urutan formasi: formation[posisi] = indeks pahlawan.</summary>
        public int[] formation = { 0, 1, 2 };

        /// <summary>Status penyelesaian 3 tingkat kesulitan x 30 stage.</summary>
        public bool[] cleared = new bool[3 * GameConfig.TotalStages];

        public int difficultyUnlocked;      // 0=Easy, 1=Medium, 2=Hard
        public int selectedDifficulty;
        public int currentDungeon = 1;
        public int currentStage   = 1;

        public string lastPlayedUtc = "";

        public GameSettings settings = new GameSettings();

        // Statistik ringkas (untuk layar Death & About).
        public long totalKills;
        public long totalGoldEarned;

        // ── Easter egg GameDev dan Ensiklopedia (2026-12-02) ─────────
        /// <summary>True sejak Batu Segel GameDev pertama kali didapat.</summary>
        public bool batuGameDev;

        /// <summary>True setelah Mr Rius dikalahkan; Mr Rius hanya bisa dikalahkan sekali.</summary>
        public bool mrRiusKalah;

        /// <summary>
        /// Koleksi Batu Magis: true bila jenis dan kelangkaan itu pernah didapat.
        /// Indeks = jenis x 5 + kelangkaan.
        /// </summary>
        public bool[] gemDitemukan = new bool[TotalJenisGem];

        public const int TotalJenisGem = 6 * 5;

        static int GemIndex(GemType g, Rarity r)
        {
            return Mathf.Clamp((int)g, 0, 5) * 5 + Mathf.Clamp((int)r, 0, 4);
        }

        public bool GemDitemukan(GemType g, Rarity r)
        {
            return gemDitemukan != null && gemDitemukan.Length == TotalJenisGem && gemDitemukan[GemIndex(g, r)];
        }

        public void CatatGem(GemType g, Rarity r)
        {
            if (gemDitemukan == null || gemDitemukan.Length != TotalJenisGem)
            {
                bool[] baru = new bool[TotalJenisGem];
                if (gemDitemukan != null)
                    for (int i = 0; i < Mathf.Min(baru.Length, gemDitemukan.Length); i++) baru[i] = gemDitemukan[i];
                gemDitemukan = baru;
            }
            gemDitemukan[GemIndex(g, r)] = true;
        }

        public int JumlahGemDitemukan()
        {
            int n = 0;
            if (gemDitemukan == null) return 0;
            for (int i = 0; i < gemDitemukan.Length; i++) if (gemDitemukan[i]) n++;
            return n;
        }

        /// <summary>
        /// Jumlah Batu Magis jenis dan kelangkaan ini yang dimiliki sekarang:
        /// isi Tas ditambah yang terpasang pada perlengkapan.
        /// </summary>
        public int HitungGem(GemType g, Rarity r)
        {
            int n = 0;
            for (int i = 0; i < inventory.Count; i++)
            {
                ItemInstance it = inventory[i];
                if (it.Kind == ItemKind.Gem && it.Gem == g && it.Tier == r) n += Mathf.Max(1, it.count);
                if (it.Kind != ItemKind.Equipment || it.sockets == null) continue;
                for (int s = 0; s < it.sockets.Length; s++)
                {
                    GemSocket so = it.sockets[s];
                    if (so != null && so.filled && so.Type == g && so.Tier == r) n += Mathf.Max(1, it.count);
                }
            }
            return n;
        }

        /// <summary>Mencatat seluruh Batu Magis yang sedang dimiliki, termasuk yang terpasang.</summary>
        public void CatatSemuaGem()
        {
            for (int i = 0; i < inventory.Count; i++)
            {
                ItemInstance it = inventory[i];
                if (it.Kind == ItemKind.Gem) CatatGem(it.Gem, it.Tier);
                if (it.Kind != ItemKind.Equipment || it.sockets == null) continue;
                for (int s = 0; s < it.sockets.Length; s++)
                {
                    GemSocket so = it.sockets[s];
                    if (so != null && so.filled) CatatGem(so.Type, so.Tier);
                }
            }
        }

        /// <summary>
        /// Memberikan Batu Segel GameDev. Batunya hanya ada satu, permanen, dan
        /// tetap masuk walau Tas sedang penuh. Mengembalikan false bila sudah punya.
        /// </summary>
        public bool BeriBatuGameDev()
        {
            bool sudah = CountSeal(SealStone.GameDev) > 0;
            batuGameDev = true;
            if (sudah) return false;

            ItemInstance it = ItemInstance.NewSeal(SealStone.GameDev);
            it.uid   = nextUid++;
            it.order = it.uid;
            it.count = 1;
            it.penghargaan = mrRiusKalah;
            inventory.Add(it);
            return true;
        }

        /// <summary>Merapikan status easter egg pada simpanan: batunya tepat satu bila sudah didapat.</summary>
        public void RapikanRahasia()
        {
            int ada = CountSeal(SealStone.GameDev);
            if (ada > 0) batuGameDev = true;

            // Batu Segel GameDev memakai bingkai Mistis seperti Batu Segel lain, dan
            // menjadi Penghargaan GameDev UNTAR setelah Mr Rius kalah (uji alfa).
            for (int i = 0; i < inventory.Count; i++)
                if (inventory[i].Permanen)
                {
                    inventory[i].rarity = (int)Rarity.Mistis;
                    inventory[i].penghargaan = mrRiusKalah;
                }
            if (batuGameDev && ada == 0) BeriBatuGameDev();
            while (CountSeal(SealStone.GameDev) > 1)
            {
                ItemInstance lebih = null;
                for (int i = inventory.Count - 1; i >= 0 && lebih == null; i--)
                    if (inventory[i].Permanen) lebih = inventory[i];
                if (lebih == null) break;
                RemoveOne(lebih.uid);
            }
            if (!mrRiusKalah && settings != null) settings.tema = GameConfig.TemaKlasik;
            if (settings != null)
                settings.tema = Mathf.Clamp(settings.tema, GameConfig.TemaKlasik, GameConfig.TemaHijau);
        }

        // ============================================================
        //  Pembuatan profil baru
        // ============================================================
        public static PlayerProfile CreateNew()
        {
            PlayerProfile p = new PlayerProfile();
            for (int i = 0; i < GameConfig.HeroCount; i++)
                p.heroes[i] = new HeroSave { heroClass = i, exp = 0f };
            p.formation = new int[] { (int)HeroClass.Tanker, (int)HeroClass.Warrior, (int)HeroClass.Thrower };
            p.gold = 0;
            p.lastPlayedUtc = DateTime.UtcNow.ToString("o");
            return p;
        }

        // ============================================================
        //  Kemajuan kampanye
        // ============================================================
        public static int ClearIndex(Difficulty d, int dungeon, int stage)
        {
            return (int)d * GameConfig.TotalStages
                 + (dungeon - 1) * GameConfig.StagesPerDungeon + (stage - 1);
        }

        public bool IsCleared(Difficulty d, int dungeon, int stage)
        {
            int i = ClearIndex(d, dungeon, stage);
            return i >= 0 && i < cleared.Length && cleared[i];
        }

        public void SetCleared(Difficulty d, int dungeon, int stage)
        {
            int i = ClearIndex(d, dungeon, stage);
            if (i >= 0 && i < cleared.Length) cleared[i] = true;
        }

        public bool AllStagesCleared(Difficulty d)
        {
            for (int dg = 1; dg <= GameConfig.DungeonCount; dg++)
                for (int st = 1; st <= GameConfig.StagesPerDungeon; st++)
                    if (!IsCleared(d, dg, st)) return false;
            return true;
        }

        /// <summary>
        /// Sebuah stage terbuka bila stage sebelumnya sudah dituntaskan pada
        /// tingkat kesulitan yang sama. Stage 1-1 selalu terbuka.
        /// </summary>
        public bool IsStageUnlocked(Difficulty d, int dungeon, int stage)
        {
            if ((int)d > difficultyUnlocked) return false;
            if (dungeon == 1 && stage == 1) return true;
            if (stage > 1) return IsCleared(d, dungeon, stage - 1);
            return IsCleared(d, dungeon - 1, GameConfig.StagesPerDungeon);
        }

        /// <summary>Membuka tingkat kesulitan berikutnya bila seluruh stage tuntas.</summary>
        public void RefreshDifficultyUnlock()
        {
            if (difficultyUnlocked < 1 && AllStagesCleared(Difficulty.Easy))   difficultyUnlocked = 1;
            if (difficultyUnlocked < 2 && AllStagesCleared(Difficulty.Medium)) difficultyUnlocked = 2;
        }

        // ============================================================
        //  Inventory
        // ============================================================
        public bool InventoryFull { get { return inventory.Count >= GameConfig.InventoryCapacity; } }

        /// <summary>
        /// Menambah barang ke tas. Barang yang sama persis menumpuk pada petak
        /// yang sudah ada selama tumpukannya belum penuh, sehingga tas baru
        /// dianggap penuh ketika tidak ada tumpukan yang muat lagi.
        /// </summary>
        public bool AddItem(ItemInstance item)
        {
            if (item == null) return false;

            // Koleksi Batu Magis di Ensiklopedia mencatat setiap batu yang pernah didapat.
            if (item.Kind == ItemKind.Gem) CatatGem(item.Gem, item.Tier);

            // Batu Segel GameDev hanya satu dan selalu masuk walau Tas penuh.
            if (item.Permanen)
            {
                BeriBatuGameDev();
                return true;
            }

            ItemInstance tumpukan = StackFor(item);
            if (tumpukan != null)
            {
                tumpukan.count++;
                return true;
            }

            if (InventoryFull) return false;
            item.uid = nextUid++;
            item.order = item.uid;      // uid menaik = urutan perolehan
            if (item.count < 1) item.count = 1;
            inventory.Add(item);
            return true;
        }

        /// <summary>Tumpukan yang masih muat untuk barang ini, atau null.</summary>
        ItemInstance StackFor(ItemInstance item)
        {
            for (int i = 0; i < inventory.Count; i++)
            {
                ItemInstance it = inventory[i];
                if (it.count < GameConfig.StackMax && it.SameAs(item) && !IsEquipped(it.uid))
                    return it;
            }
            return null;
        }

        /// <summary>
        /// Mengambil satu barang dari sebuah tumpukan dan mengembalikan uid
        /// barang tunggal itu. Dipakai saat perlengkapan dipasang: yang dipakai
        /// pahlawan selalu barang tunggal, sisa tumpukannya tetap di tas.
        /// </summary>
        public int TakeOne(int uid)
        {
            ItemInstance it = FindItem(uid);
            if (it == null) return 0;
            if (it.count <= 1) return uid;

            it.count--;
            ItemInstance satu = it.CloneOne();
            satu.uid = nextUid++;
            inventory.Add(satu);
            return satu.uid;
        }

        /// <summary>Mengurangi satu barang dari tumpukan; petaknya hilang bila habis.</summary>
        public void RemoveOne(int uid)
        {
            ItemInstance it = FindItem(uid);
            if (it == null) return;
            if (it.count > 1) it.count--;
            else RemoveItem(uid);
        }

        /// <summary>Mengurangi beberapa barang sekaligus dari satu tumpukan.</summary>
        public void RemoveMany(int uid, int jumlah)
        {
            for (int i = 0; i < jumlah; i++) RemoveOne(uid);
        }

        /// <summary>
        /// Menggabungkan kembali barang tunggal ke tumpukan yang sama, dipakai
        /// setelah perlengkapan dilepas sehingga tas tidak penuh oleh petak
        /// berisi satu barang.
        /// </summary>
        public void MergeBack(int uid)
        {
            ItemInstance it = FindItem(uid);
            if (it == null || it.count != 1 || IsEquipped(uid)) return;

            for (int i = 0; i < inventory.Count; i++)
            {
                ItemInstance lain = inventory[i];
                if (lain == it || lain.count >= GameConfig.StackMax) continue;
                if (IsEquipped(lain.uid) || !lain.SameAs(it)) continue;

                lain.count++;
                RemoveItem(uid);
                return;
            }
        }

        /// <summary>
        /// Merapikan seluruh tas: barang yang sama persis digabungkan menjadi
        /// tumpukan berisi paling banyak GameConfig.StackMax. Dipanggil saat
        /// simpanan dimuat, setelah seluruh Peti Harta dibuka sekaligus, dan
        /// setiap kali tombol pengurutan tas ditekan.
        /// </summary>
        public int RestackAll()
        {
            int digabung = 0;

            // Peti Harta yang terlanjur menumpuk dipecah kembali menjadi satuan
            // selama tas masih muat.
            for (int i = inventory.Count - 1; i >= 0; i--)
            {
                ItemInstance peti = inventory[i];
                if (peti.Kind != ItemKind.PetiHarta) continue;

                while (peti.count > 1 && !InventoryFull)
                {
                    peti.count--;
                    ItemInstance satu = peti.CloneOne();
                    satu.uid = nextUid++;
                    inventory.Add(satu);
                }
            }

            for (int i = 0; i < inventory.Count; i++)
            {
                ItemInstance dasar = inventory[i];
                if (IsEquipped(dasar.uid)) continue;

                for (int j = inventory.Count - 1; j > i; j--)
                {
                    ItemInstance lain = inventory[j];
                    if (dasar.count >= GameConfig.StackMax) break;
                    if (IsEquipped(lain.uid) || !dasar.SameAs(lain)) continue;

                    int pindah = Mathf.Min(lain.count, GameConfig.StackMax - dasar.count);
                    dasar.count += pindah;
                    lain.count  -= pindah;
                    digabung    += pindah;

                    if (lain.count <= 0) inventory.RemoveAt(j);
                }
            }
            return digabung;
        }

        /// <summary>Jumlah barang pada sebuah tumpukan.</summary>
        public int CountOf(int uid)
        {
            ItemInstance it = FindItem(uid);
            return it != null ? Mathf.Clamp(it.count, 1, GameConfig.StackMax) : 0;
        }

        public ItemInstance FindItem(int uid)
        {
            if (uid <= 0) return null;
            for (int i = 0; i < inventory.Count; i++)
                if (inventory[i].uid == uid) return inventory[i];
            return null;
        }

        public void RemoveItem(int uid)
        {
            for (int i = 0; i < inventory.Count; i++)
            {
                if (inventory[i].uid == uid) { inventory.RemoveAt(i); return; }
            }
        }

        /// <summary>Apakah item sedang terpasang pada salah satu pahlawan.</summary>
        public bool IsEquipped(int uid)
        {
            for (int h = 0; h < heroes.Length; h++)
            {
                HeroSave hs = heroes[h];
                if (hs == null) continue;
                for (int s = 0; s < hs.equipped.Length; s++)
                    if (hs.equipped[s] == uid) return true;
            }
            return false;
        }

        public List<ItemInstance> ItemsOfKind(ItemKind kind)
        {
            List<ItemInstance> list = new List<ItemInstance>();
            for (int i = 0; i < inventory.Count; i++)
                if (inventory[i].Kind == kind) list.Add(inventory[i]);
            return list;
        }

        /// <summary>Jumlah Batu Segel sejenis di tas, dihitung dari isi setiap tumpukan.</summary>
        public int CountSeal(SealStone s)
        {
            int n = 0;
            for (int i = 0; i < inventory.Count; i++)
                if (inventory[i].Kind == ItemKind.BatuSegel && inventory[i].Seal == s)
                    n += Mathf.Max(1, inventory[i].count);
            return n;
        }

        /// <summary>
        /// Memakai tepat satu Batu Segel setelah stage bos dituntaskan. Batu
        /// diambil dari tumpukan yang paling sedikit isinya, sehingga tumpukan
        /// lain tetap penuh.
        /// </summary>
        public bool ConsumeSeal(SealStone s)
        {
            ItemInstance pilih = null;
            for (int i = 0; i < inventory.Count; i++)
            {
                ItemInstance it = inventory[i];
                if (it.Kind != ItemKind.BatuSegel || it.Seal != s) continue;
                if (pilih == null || it.count < pilih.count) pilih = it;
            }
            if (pilih == null) return false;

            RemoveOne(pilih.uid);
            return true;
        }

        /// <summary>Jumlah Peti Harta di tas, termasuk isi tumpukan dari simpanan lama.</summary>
        public int CountChests()
        {
            int n = 0;
            for (int i = 0; i < inventory.Count; i++)
                if (inventory[i].Kind == ItemKind.PetiHarta) n += Mathf.Max(1, inventory[i].count);
            return n;
        }

        // ============================================================
        //  Pengurutan tas (Tabel 3.27)
        // ============================================================

        /// <summary>
        /// Urutan dua barang menurut kunci pengurutan tas: 0 Kelangkaan,
        /// 1 Jenis, 2 Terbaru. Bawaannya menurun (Legenda ke Umum, paling baru
        /// lebih dulu); asc membalik arahnya.
        /// </summary>
        /// <summary>Kode pengurutan untuk susunan Tas hasil seretan pemain.</summary>
        public const int SortManual = -1;

        public static int CompareForSort(ItemInstance a, ItemInstance b, int mode, bool asc)
        {
            int r;
            if (mode == 2) r = a.order.CompareTo(b.order);
            else if (mode == 1)
            {
                r = a.kind.CompareTo(b.kind);
                if (r == 0) r = a.slot.CompareTo(b.slot);
                if (r == 0) r = a.rarity.CompareTo(b.rarity);
            }
            else
            {
                r = a.rarity.CompareTo(b.rarity);
                if (r == 0) r = a.kind.CompareTo(b.kind);
            }
            if (r == 0) r = a.uid.CompareTo(b.uid);
            return asc ? r : -r;
        }

        /// <summary>
        /// Merapikan tas lalu memindahkan isinya secara permanen sesuai
        /// pengurutan yang sedang aktif, sehingga tumpukan barang sama
        /// tergabung dan susunannya tetap tersimpan.
        /// </summary>
        public void SortInventory()
        {
            RestackAll();

            // Urutan hasil seretan pemain dibiarkan apa adanya.
            int mode = settings != null ? settings.invSort : 0;
            if (mode == SortManual) return;
            bool asc = settings != null && settings.invSortAscending;
            inventory.Sort(delegate (ItemInstance a, ItemInstance b) { return CompareForSort(a, b, mode, asc); });
        }

        // ============================================================
        //  Perhitungan atribut pahlawan
        // ============================================================

        /// <summary>
        /// Atribut pahlawan tanpa equipment dan gem, yaitu hasil Level dan
        /// peningkatan Gold saja. Dipakai panel STATUS TOTAL untuk memisahkan
        /// nilai dasar dari tambahan yang berasal dari item.
        /// </summary>
        public StatBlock ComputeBaseStats(int heroIndex)
        {
            return ComputeStats(heroIndex, false);
        }

        /// <summary>Atribut akhir pahlawan: Level + peningkatan Gold + equipment + gem.</summary>
        public StatBlock ComputeStats(int heroIndex)
        {
            return ComputeStats(heroIndex, true);
        }

        StatBlock ComputeStats(int heroIndex, bool includeItems)
        {
            HeroSave hs = heroes[heroIndex];
            HeroDef  def = GameDatabase.Hero(hs.Klass);
            int level = hs.Level;
            float g = 1f + GameConfig.LevelGrowthPerLvl * (level - 1);
            float g2 = GameConfig.ScaleSecondaryStats ? g : 1f;

            StatBlock sb = new StatBlock
            {
                MaxHp       = def.Hp     * g,
                Armor       = def.Armor  * g,
                Attack      = def.Attack * g,
                AttackSpeed = def.AtkSpeed   * g2,
                CritChance  = def.CritChance * g2,
                CritDamage  = def.CritDamage * g2,
                CooldownRed = 0f,
                MoveSpeed   = def.MoveSpeed  * g2,
                Dodge       = 0f
            };

            // Status dasar hanya berasal dari Level. Gold tidak lagi dapat
            // dipakai untuk menaikkan status pahlawan.

            // Equipment beserta gem pada slot dekorasinya.
            for (int s = 0; includeItems && s < hs.equipped.Length; s++)
            {
                ItemInstance it = FindItem(hs.equipped[s]);
                if (it == null || it.Kind != ItemKind.Equipment) continue;
                List<StatMod> mods = it.TotalStats();
                for (int m = 0; m < mods.Count; m++) sb.Add(mods[m].Type, mods[m].Value);
            }

            sb.Clamp();
            return sb;
        }

        /// <summary>Indeks pahlawan menurut posisi formasi (0 = terdepan).</summary>
        public int HeroAtPosition(int position)
        {
            if (formation == null || formation.Length != GameConfig.HeroCount)
                formation = new int[] { 0, 1, 2 };
            return Mathf.Clamp(formation[Mathf.Clamp(position, 0, 2)], 0, GameConfig.HeroCount - 1);
        }

        public void SwapFormation(int posA, int posB)
        {
            if (posA == posB) return;
            int tmp = formation[posA];
            formation[posA] = formation[posB];
            formation[posB] = tmp;
        }
    }
}
