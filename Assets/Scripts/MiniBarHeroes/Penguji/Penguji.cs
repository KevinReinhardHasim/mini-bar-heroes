using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Panel Penguji untuk uji alfa: alat bantu memperagakan permainan di depan
    /// dosen tanpa harus mengumpulkan Emas, barang, atau kemajuan lebih dulu.
    ///
    /// Seluruh alat ini berada di folder Penguji. Di luar folder hanya ada empat
    /// titik sambung bertanda [Penguji]: ScreenId.Penguji, satu baris pada
    /// UIScreen.SlotOf, satu baris pada GameApp.BuildUI, dan nama berkas
    /// simpanan yang bisa diganti pada SaveSystem. Untuk menghapus alat ini,
    /// hapus folder Penguji beserta keempat titik sambung itu, lalu bangun ulang
    /// kerangka scene.
    ///
    /// Selama Mode Uji menyala, permainan memakai berkas simpanan uji
    /// tersendiri, sehingga kemajuan asli pemain tidak pernah tersentuh.
    /// </summary>
    public static class Penguji
    {
        /// <summary>Berkas simpanan khusus Mode Uji.</summary>
        public const string BerkasUji = "minibarheroes_uji.json";

        public static bool  ModeUji      { get; private set; }
        public static float Kecepatan    { get; private set; }
        public static bool  Kebal        { get; private set; }
        public static bool  TanpaJeda    { get; private set; }

        /// <summary>Jeda kemampuan selama "Jeda kemampuan 1 detik" menyala.</summary>
        public const float JedaSingkat = 1f;

        static GameApp _app;
        static PanelPenguji _panel;

        // Batu Segel dikembalikan bila tahap bos dimasuki lewat Lompat ke tahap.
        static bool _lompatBos;
        static int  _segelSebelum;

        /// <summary>
        /// Setiap kali permainan dijalankan, Mode Uji selalu mati dan simpanan
        /// utama yang dipakai, walau permainan terakhir ditutup saat Mode Uji
        /// menyala.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void SetelAwal()
        {
            SaveSystem.FileName = SaveSystem.MainFileName;
            ModeUji   = false;
            Kecepatan = 1f;
            Kebal     = false;
            TanpaJeda = false;
            _lompatBos = false;
        }

        /// <summary>Dipanggil GameApp.BuildUI: mendaftarkan panel dan pengendalinya.</summary>
        public static void Pasang(GameApp app)
        {
            _app = app;
            if (Kecepatan <= 0f) Kecepatan = 1f;

            _panel = new PanelPenguji();
            _panel.Init(app, app.UI.ScreenLayer, ScreenId.Penguji, "Panel Penguji", false);
            app.UI.Register(_panel);

            PengujiKendali.BuatChip(app.UI.HudLayer);

            // Pengendali hanya dipasang saat bermain, supaya tidak ikut tersimpan
            // ke dalam scene ketika kerangka ditulis dari Editor.
            if (Application.isPlaying)
            {
                SceneTree.Comp<PengujiKendali>(app.gameObject).Init(app, _panel);
                app.Battle.OnStageCleared -= KembalikanSegel;
                app.Battle.OnStageCleared += KembalikanSegel;
            }
        }

        // ============================================================
        //  Mode Uji
        // ============================================================
        public static void SetModeUji(bool nyala)
        {
            if (_app == null || nyala == ModeUji) return;

            // Simpanan yang sedang dipakai ditulis dulu ke berkasnya sendiri.
            _app.SaveNow();

            PlayerProfile p;
            if (nyala)
            {
                // Simpanan uji selalu dibuat dari salinan kemajuan asli saat ini.
                p = Salin(_app.Profile);
                SaveSystem.FileName = BerkasUji;
                ModeUji = true;
            }
            else
            {
                SaveSystem.FileName = SaveSystem.MainFileName;
                p = SaveSystem.Load();
                ModeUji = false;
                MatikanSemuaEfek();
            }

            PakaiProfil(p);
            _app.Toast(nyala ? "Mode Uji menyala. Game memakai simpanan uji; kemajuan asli aman."
                             : "Mode Uji mati. Kemajuan asli dimuat kembali.",
                       nyala ? UITheme.Bad : UITheme.Good);
        }

        /// <summary>Simpanan uji diganti salinan baru dari kemajuan asli.</summary>
        public static void SalinUlangDariAsli()
        {
            if (!SiapUji()) return;
            SaveSystem.FileName = SaveSystem.MainFileName;
            PlayerProfile asli = SaveSystem.Load();
            SaveSystem.FileName = BerkasUji;

            PakaiProfil(asli);
            _app.Toast("Simpanan uji disalin ulang dari kemajuan asli.", UITheme.Gold);
        }

        /// <summary>Simpanan uji diganti profil baru; pengaturan jendela tetap dipakai.</summary>
        public static void MulaiDariAwal()
        {
            if (!SiapUji()) return;
            PlayerProfile baru = PlayerProfile.CreateNew();
            baru.settings = JsonUtility.FromJson<GameSettings>(JsonUtility.ToJson(_app.Profile.settings));

            PakaiProfil(baru);
            _app.Toast("Simpanan uji dimulai dari awal.", UITheme.Gold);
        }

        static PlayerProfile Salin(PlayerProfile p)
        {
            return JsonUtility.FromJson<PlayerProfile>(JsonUtility.ToJson(p));
        }

        /// <summary>Mengganti profil yang sedang dimainkan lalu memulai ulang tahapnya.</summary>
        static void PakaiProfil(PlayerProfile p)
        {
            AturProfil(_app, p);
            _app.Battle.SetProfile(p);
            _app.ApplySettings();
            _app.TerapkanTema();
            _app.StartStage(p.currentDungeon, p.currentStage, (Difficulty)p.selectedDifficulty);
            Segarkan();
        }

        static bool SiapUji()
        {
            return _app != null && ModeUji;
        }

        static void Segarkan()
        {
            if (_app == null) return;
            _app.SaveNow();
            _app.UI.RefreshHud();
            _app.UI.RefreshVisibleScreens();
        }

        /// <summary>
        /// Saat permainan ditutup dengan Mode Uji menyala, simpanan utama tidak
        /// ikut tertulis. Waktu bermain terakhirnya diperbarui supaya pembukaan
        /// berikutnya tidak memberi Hadiah Saat Ditinggal untuk lama peragaan.
        /// </summary>
        public static void SaatKeluar()
        {
            if (!ModeUji) return;
            try
            {
                string path = SaveSystem.PathOf(SaveSystem.MainFileName);
                if (!System.IO.File.Exists(path)) return;
                PlayerProfile asli = JsonUtility.FromJson<PlayerProfile>(System.IO.File.ReadAllText(path));
                if (asli == null) return;
                asli.lastPlayedUtc = System.DateTime.UtcNow.ToString("o");
                System.IO.File.WriteAllText(path, JsonUtility.ToJson(asli, true));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Penguji] Gagal memperbarui simpanan utama: " + e.Message);
            }
        }

        // ============================================================
        //  Sumber daya
        // ============================================================
        public static void TambahEmas(long jumlah)
        {
            if (!SiapUji()) return;
            _app.Profile.gold += jumlah;
            Segarkan();
            _app.Toast("+" + UIKit.FormatNumber(jumlah) + " Emas", UITheme.Gold);
        }

        public static void NaikTingkat(int heroIndex, int tambah)
        {
            if (!SiapUji()) return;
            HeroSave hs = _app.Profile.heroes[heroIndex];
            int target = Mathf.Min(GameConfig.MaxHeroLevel, hs.Level + tambah);
            AturTingkat(hs, target);
        }

        public static void TingkatMaks(int heroIndex)
        {
            if (!SiapUji()) return;
            AturTingkat(_app.Profile.heroes[heroIndex], GameConfig.MaxHeroLevel);
        }

        static void AturTingkat(HeroSave hs, int tingkat)
        {
            // Sedikit kelebihan supaya pembulatan tidak menurunkan satu tingkat.
            float exp = Mathf.Min(GameConfig.MaxCumulativeExp, GameConfig.CumulativeExp(tingkat) + 1f);
            hs.exp = Mathf.Max(hs.exp, exp);
            _app.Battle.RefreshHeroStats();
            Segarkan();
            _app.Toast(GameDatabase.Hero(hs.Klass).Name + " kini Tingkat " + hs.Level + ".", UITheme.Good);
        }

        public static void TambahSegel(SealStone s, int jumlah)
        {
            if (!SiapUji()) return;
            int masuk = 0;
            for (int i = 0; i < jumlah; i++)
                if (_app.Profile.AddItem(ItemInstance.NewSeal(s))) masuk++;
            Selesai(masuk, jumlah, GameDatabase.SealNames[(int)s]);
        }

        // ── Easter egg GameDev (2026-12-02) ─────────────────────────
        public static void BeriBatuGameDev()
        {
            if (!SiapUji()) return;
            if (_app.Profile.batuGameDev)
            {
                _app.Toast(GameDatabase.SealNames[(int)SealStone.GameDev] + " sudah dimiliki.", UITheme.TextDim);
                return;
            }
            _app.Battle.BeriBatuGameDev(Vector3.zero);
            Segarkan();
        }

        public static void LawanMrRius()
        {
            if (!SiapUji()) return;
            if (_app.Profile.mrRiusKalah)
            {
                _app.Toast(GameConfig.MrRiusNama + " sudah dikalahkan. Tekan ULANG RAHASIA dulu.", UITheme.Bad);
                return;
            }
            if (!_app.Profile.batuGameDev) _app.Profile.BeriBatuGameDev();
            _app.RequestSecretStage();
        }

        /// <summary>Menghapus Batu Segel GameDev, status Mr Rius, dan Tema Hijau dari simpanan uji.</summary>
        public static void UlangRahasia()
        {
            if (!SiapUji()) return;
            PlayerProfile p = _app.Profile;
            for (int i = p.inventory.Count - 1; i >= 0; i--)
                if (p.inventory[i].Permanen) p.inventory.RemoveAt(i);
            p.batuGameDev = false;
            p.mrRiusKalah = false;
            p.settings.tema = GameConfig.TemaKlasik;
            _app.TerapkanTema();
            Segarkan();
            _app.Toast("Easter egg GameDev dikembalikan ke awal.", UITheme.Good);
        }

        public static void TambahPeti(ChestType c, int jumlah)
        {
            if (!SiapUji()) return;
            int masuk = 0;
            for (int i = 0; i < jumlah; i++)
                if (_app.Profile.AddItem(ItemInstance.NewChest(c))) masuk++;
            Selesai(masuk, jumlah, c == ChestType.Bos ? "Peti Harta Bos" : "Peti Harta Biasa");
        }

        public static void BeriBarang(int pilihan, Rarity r, int jumlah)
        {
            if (!SiapUji()) return;
            int masuk = 0;
            for (int i = 0; i < jumlah; i++)
                if (_app.Profile.AddItem(BuatBarang(pilihan, r))) masuk++;
            Selesai(masuk, jumlah, GameDatabase.RarityNames[(int)r] + " " + NamaBarang(pilihan));
        }

        static void Selesai(int masuk, int jumlah, string nama)
        {
            Segarkan();
            if (masuk == jumlah)
                _app.Toast("+" + jumlah + " " + nama + " masuk ke Tas.", UITheme.Good);
            else
                _app.Toast("Tas penuh: hanya " + masuk + " dari " + jumlah + " " + nama + " yang masuk.", UITheme.Bad);
        }

        // Pilihan barang: tiga senjata, empat pelindung, lalu enam Batu Magis.
        static readonly EquipSlot[] SlotPilihan =
        {
            EquipSlot.Senjata, EquipSlot.Senjata, EquipSlot.Senjata,
            EquipSlot.PelindungKepala, EquipSlot.Baju, EquipSlot.SarungTangan, EquipSlot.Sepatu
        };

        static readonly HeroClass[] KelasPilihan =
        {
            HeroClass.Thrower, HeroClass.Warrior, HeroClass.Tanker,
            HeroClass.Tanker, HeroClass.Tanker, HeroClass.Tanker, HeroClass.Tanker
        };

        public static int JumlahPilihanBarang
        {
            get { return SlotPilihan.Length + System.Enum.GetValues(typeof(GemType)).Length; }
        }

        public static ItemInstance BuatBarang(int pilihan, Rarity r)
        {
            if (pilihan < SlotPilihan.Length)
                return ItemInstance.NewEquipment(SlotPilihan[pilihan], KelasPilihan[pilihan], r);
            return ItemInstance.NewGem((GemType)(pilihan - SlotPilihan.Length), r);
        }

        public static string NamaBarang(int pilihan)
        {
            if (pilihan < SlotPilihan.Length)
                return GameDatabase.EquipName(SlotPilihan[pilihan], KelasPilihan[pilihan]);
            return "Batu Magis " + GameDatabase.GemNames[pilihan - SlotPilihan.Length];
        }

        // ============================================================
        //  Kemajuan
        // ============================================================
        /// <summary>Menandai seluruh tahap tuntas sampai tingkat kesulitan tertentu.</summary>
        public static void BukaKemajuan(Difficulty sampai)
        {
            if (!SiapUji()) return;
            PlayerProfile p = _app.Profile;
            for (int k = 0; k <= (int)sampai; k++)
                for (int d = 1; d <= GameConfig.DungeonCount; d++)
                    for (int s = 1; s <= GameConfig.StagesPerDungeon; s++)
                        p.SetCleared((Difficulty)k, d, s);
            p.RefreshDifficultyUnlock();
            Segarkan();
            _app.Toast("Semua tahap sampai tingkat " + UIManager.DifficultyName(sampai) + " ditandai selesai.",
                       UITheme.Good);
        }

        /// <summary>Memainkan tahap mana pun, termasuk tahap bos tanpa Batu Segel.</summary>
        public static void LompatKeTahap(int dungeon, int stage, Difficulty diff)
        {
            if (!SiapUji()) return;
            _lompatBos = stage == GameConfig.BossStageIndex;
            if (_lompatBos) _segelSebelum = _app.Profile.CountSeal(SegelBabak(dungeon));

            _app.StartStage(dungeon, stage, diff);
            Segarkan();
            _app.Toast("Tahap " + dungeon + "-" + stage + " " + UIManager.DifficultyName(diff) + " dimulai.",
                       UITheme.Gold);
        }

        static SealStone SegelBabak(int dungeon)
        {
            return (SealStone)Mathf.Clamp(dungeon - 1, 0, 2);
        }

        /// <summary>Batu Segel yang terpakai pada tahap bos hasil lompatan dikembalikan.</summary>
        static void KembalikanSegel()
        {
            if (!_lompatBos || _app == null || !_app.Battle.IsBossStage) return;
            _lompatBos = false;

            SealStone seal = SegelBabak(_app.Battle.Dungeon);
            if (_app.Profile.CountSeal(seal) < _segelSebelum)
            {
                _app.Profile.AddItem(ItemInstance.NewSeal(seal));
                _app.SaveNow();
            }
        }

        // ============================================================
        //  Pertarungan
        // ============================================================
        public static void SetKecepatan(float x)
        {
            if (!SiapUji()) return;
            Kecepatan = Mathf.Max(1f, x);
            if (Time.timeScale > 0f) Time.timeScale = Kecepatan;
        }

        public static void SetKebal(bool nyala)
        {
            if (!SiapUji() && nyala) return;
            Kebal = nyala;
            if (!nyala) PulihkanNyawa();
        }

        public static void SetTanpaJeda(bool nyala)
        {
            if (!SiapUji() && nyala) return;
            TanpaJeda = nyala;
            if (!nyala) PulihkanJeda();
        }

        static void MatikanSemuaEfek()
        {
            Kecepatan = 1f;
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            SetKebal(false);
            SetTanpaJeda(false);
            _lompatBos = false;
        }

        /// <summary>Seluruh sisa musuh dalam kuota dianggap kalah, atau bos langsung kalah.</summary>
        public static void MenangkanTahap()
        {
            if (!SiapUji() || !_app.Battle.IsRunning) return;
            BattleManager b = _app.Battle;

            List<Unit> musuh = b.LivingEnemyUnits();
            for (int i = 0; i < musuh.Count; i++)
                if (musuh[i] != null) musuh[i].ApplyDamage(float.MaxValue);

            if (!b.IsBossStage)
                Setel(typeof(BattleManager), "KillsThisStage", b, b.QuotaTotal);
        }

        public static void KalahkanPahlawan()
        {
            if (!SiapUji() || !_app.Battle.IsRunning) return;
            SetKebal(false);
            List<Unit> heroes = _app.Battle.LivingHeroUnits();
            for (int i = 0; i < heroes.Count; i++)
                if (heroes[i] != null) heroes[i].ApplyDamage(float.MaxValue);
        }

        public static bool BosSiapLedakan
        {
            get
            {
                BossUnit boss = _app != null ? _app.Battle.Boss : null;
                return boss != null && !boss.IsDead && boss.IntroDone && _app.Battle.IsRunning;
            }
        }

        /// <summary>Jeda Ledakan bos dihabiskan, sehingga Ledakan keluar pada penilaian berikutnya.</summary>
        public static void PaksaLedakan()
        {
            if (!SiapUji() || !BosSiapLedakan) return;
            Setel(typeof(BossUnit), "_cdLedakan", _app.Battle.Boss, 0f);
            _app.Toast("Bos akan melepas Ledakan.", UITheme.Bad);
        }

        // Dipanggil setiap frame oleh PengujiKendali.
        internal static void TerapkanEfek()
        {
            if (_app == null || _app.Battle == null) return;

            if (ModeUji && !Mathf.Approximately(Kecepatan, 1f) && Time.timeScale > 0f)
                Time.timeScale = Kecepatan;

            if (!ModeUji) return;
            List<Unit> heroes = _app.Battle.LivingHeroUnits();
            for (int i = 0; i < heroes.Count; i++)
            {
                HeroUnit h = heroes[i] as HeroUnit;
                if (h == null) continue;

                // Nyawa dibuat sangat besar; bilah Nyawa tetap tampil penuh.
                if (Kebal) h.Hp = NyawaKebal;
                if (TanpaJeda) PendekkanJeda(h);
            }
        }

        const float NyawaKebal = 1e9f;

        static void PulihkanNyawa()
        {
            if (_app == null || _app.Battle == null) return;
            List<Unit> heroes = _app.Battle.LivingHeroUnits();
            for (int i = 0; i < heroes.Count; i++)
                if (heroes[i] != null) heroes[i].Hp = Mathf.Min(heroes[i].Hp, heroes[i].Stats.MaxHp);
        }

        // Jeda asli setiap pahlawan, untuk dikembalikan saat alat dimatikan.
        static readonly Dictionary<HeroUnit, Vector2> JedaAsli = new Dictionary<HeroUnit, Vector2>();

        static void PendekkanJeda(HeroUnit h)
        {
            if (!JedaAsli.ContainsKey(h))
                JedaAsli[h] = new Vector2(Ambil(h, "_cd0Max"), Ambil(h, "_cd1Max"));

            Vector2 asli = JedaAsli[h];
            Setel(typeof(HeroUnit), "_cd0Max", h, Mathf.Min(asli.x, JedaSingkat));
            Setel(typeof(HeroUnit), "_cd1Max", h, Mathf.Min(asli.y, JedaSingkat));
            Setel(typeof(HeroUnit), "_cd0", h, Mathf.Min(Ambil(h, "_cd0"), JedaSingkat));
            Setel(typeof(HeroUnit), "_cd1", h, Mathf.Min(Ambil(h, "_cd1"), JedaSingkat));
        }

        static void PulihkanJeda()
        {
            foreach (KeyValuePair<HeroUnit, Vector2> kv in JedaAsli)
            {
                if (kv.Key == null) continue;
                Setel(typeof(HeroUnit), "_cd0Max", kv.Key, kv.Value.x);
                Setel(typeof(HeroUnit), "_cd1Max", kv.Key, kv.Value.y);
            }
            JedaAsli.Clear();
        }

        // ============================================================
        //  Simulasi
        // ============================================================
        /// <summary>Jendela Hadiah Saat Ditinggal seolah permainan ditutup selama detik ini.</summary>
        public static void SimulasiHadiah(float detik)
        {
            if (!SiapUji()) return;

            float cap = GameConfig.OfflineCapHours * 3600f;
            float rasio = Mathf.Clamp01(detik / cap);
            OfflineReward r = new OfflineReward
            {
                HasReward = true,
                Seconds   = Mathf.Min(detik, cap),
                Gold      = (long)Mathf.Floor(GameConfig.OfflineMaxGold * rasio),
                Exp       = (long)Mathf.Floor(GameConfig.OfflineMaxExp * rasio)
            };

            Setel(typeof(GameApp), "_offline", _app, r);
            _app.OpenScreen(ScreenId.Offline);
        }

        // ============================================================
        //  Akses ke bagian dalam permainan
        //
        //  Alat uji tidak menambah fungsi baru ke kelas permainan. Nilai yang
        //  tertutup diubah lewat refleksi; pemeriksa otomatis memastikan
        //  seluruh nama di bawah ini masih ada.
        // ============================================================
        const BindingFlags Semua = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>Nama anggota kelas permainan yang dipakai alat ini.</summary>
        public static readonly string[,] Sambungan =
        {
            { "GameApp",       "Profile" },
            { "GameApp",       "_offline" },
            { "BattleManager", "KillsThisStage" },
            { "BossUnit",      "_cdLedakan" },
            { "HeroUnit",      "_cd0" },
            { "HeroUnit",      "_cd1" },
            { "HeroUnit",      "_cd0Max" },
            { "HeroUnit",      "_cd1Max" }
        };

        /// <summary>Daftar sambungan yang tidak ditemukan lagi; kosong bila semuanya utuh.</summary>
        public static List<string> PeriksaSambungan()
        {
            List<string> hilang = new List<string>();
            for (int i = 0; i < Sambungan.GetLength(0); i++)
            {
                System.Type t = typeof(GameApp).Assembly.GetType("MiniBarHeroes." + Sambungan[i, 0]);
                string n = Sambungan[i, 1];
                bool ada = t != null && (t.GetField(n, Semua) != null ||
                                         (t.GetProperty(n, Semua) != null &&
                                          t.GetProperty(n, Semua).GetSetMethod(true) != null));
                if (!ada) hilang.Add(Sambungan[i, 0] + "." + n);
            }
            return hilang;
        }

        static void AturProfil(GameApp app, PlayerProfile p)
        {
            Setel(typeof(GameApp), "Profile", app, p);
        }

        static void Setel(System.Type t, string nama, object target, object nilai)
        {
            FieldInfo f = t.GetField(nama, Semua);
            if (f != null) { f.SetValue(target, nilai); return; }

            PropertyInfo p = t.GetProperty(nama, Semua);
            MethodInfo set = p != null ? p.GetSetMethod(true) : null;
            if (set != null) { set.Invoke(target, new[] { nilai }); return; }

            Debug.LogError("[Penguji] " + t.Name + "." + nama + " tidak ditemukan.");
        }

        static float Ambil(object target, string nama)
        {
            FieldInfo f = target.GetType().GetField(nama, Semua);
            return f != null ? (float)f.GetValue(target) : 0f;
        }
    }
}
