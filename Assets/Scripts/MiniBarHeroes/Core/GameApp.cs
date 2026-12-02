using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Pengendali utama Mini Bar Heroes: memuat simpanan, menyiapkan kamera,
    /// arena, antarmuka, dan overlay taskbar, lalu menjalankan siklus permainan
    /// (auto-battle, hadiah, perpindahan stage, kekalahan, dan penyimpanan).
    /// </summary>
    public class GameApp : MonoBehaviour
    {
        public PlayerProfile  Profile { get; private set; }
        public BattleManager  Battle  { get; private set; }
        public UIManager      UI      { get; private set; }
        public Camera         Cam     { get; private set; }
        public TaskbarOverlay Overlay { get; private set; }

        PortalScreen   _portal;
        HeroScreen     _hero;
        StatusScreen   _status;
        CubeScreen     _cube;
        SettingsScreen _settings;
        AboutScreen    _about;
        PauseScreen    _pause;
        PanduanScreen  _panduan;
        OfflineRewardScreen _offlineScreen;
        EnsiklopediaScreen  _ensiklopedia;
        DiBalikDesainScreen _desain;
        RahasiaScreen       _rahasia;

        // Kalah dari Mr Rius: tahap yang diulang adalah tahap kampanye, bukan Portal Rahasia.
        bool _rahasiaKalah;

        // Pemberitahuan gugur di arena: sisa detik sampai tahap diulang, atau -1.
        float _gugurTimer = -1f;
        public const float GugurDelay = 6f;

        // Panduan dibuka begitu tidak ada jendela lain, misalnya sesudah Hadiah Saat Ditinggal.
        bool _bukaPanduanNanti;

        // Hadiah Saat Ditinggal yang belum diambil, dihitung sekali saat dibuka.
        OfflineReward _offline;

        float _autoSaveTimer = 20f;
        int   _lastScreenW, _lastScreenH;
        bool  _advancing;

        // ============================================================
        //  Penyiapan
        // ============================================================
        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount  = 0;
            Application.runInBackground  = true;
            InputCompat.KeepMouseWhenUnfocused();

            Profile = SaveSystem.Load();

            // Lama ditinggal dihitung tepat setelah simpanan dimuat, sebelum
            // apa pun menyimpan ulang. Setiap penyimpanan menulis jam saat ini
            // sebagai waktu terakhir bermain, sehingga bila dihitung belakangan
            // hasilnya selalu nol dan Hadiah Saat Ditinggal tidak pernah muncul.
            _offline = SaveSystem.ComputeOfflineReward(Profile);

            // Tema panel menu dipasang sebelum panel pertama digambar (2026-12-02).
            UITheme.Pakai(Profile.settings.tema);

            BuildSceneTree();
            BuildOverlay();

            AudioManager.Init(transform, Profile.settings);
            ApplySettings();

            // Jendela overlay: gaya tembus pandang, ukuran sesuai skala
            // tersimpan, lalu posisi tersimpan (atau pojok kanan bawah).
            StartCoroutine(ApplyWindowScale(false));

            // Pintasan "Jalankan saat Windows menyala" selalu menunjuk .exe ini.
            StartupRegistry.RefreshIfEnabled(Profile.settings.launchAtStartup);
        }

        /// <summary>
        /// Menyusun seluruh kerangka tetap permainan: kamera, arena, audio,
        /// kanvas, dan setiap panel menu.
        ///
        /// Bila kerangkanya sudah tersimpan di dalam scene, objek yang ada di
        /// sana dipakai kembali apa adanya, termasuk tata letak yang mungkin
        /// sudah diubah dari jendela Hierarchy. Alat Mini Bar Heroes pada menu
        /// Editor memanggil fungsi yang sama untuk menuliskan kerangka itu ke
        /// dalam scene.
        /// </summary>
        public void BuildSceneTree()
        {
            MbhSceneStamp stamp = GetComponent<MbhSceneStamp>();
            bool alreadyInScene = transform.Find("UIManager") != null;

            // Kerangka dari susunan lama dibuang lebih dulu, supaya sisa tombol
            // yang sudah tidak dipakai tidak ikut tergambar.
            if (alreadyInScene && (stamp == null || stamp.version != SceneTree.Version))
            {
                Debug.Log("[MBH] Susunan kerangka di scene sudah usang (" +
                          (stamp != null ? stamp.version.ToString() : "tanpa nomor") +
                          " bukan " + SceneTree.Version + "). Kerangka disusun ulang " +
                          "di dalam memori. Jalankan menu Mini Bar Heroes > Bangun Ulang " +
                          "Kerangka untuk menyimpannya ke scene.");

                for (int i = transform.childCount - 1; i >= 0; i--)
                    Destroy(transform.GetChild(i).gameObject);

                alreadyInScene = false;
            }

            if (stamp == null) stamp = gameObject.AddComponent<MbhSceneStamp>();
            stamp.version = SceneTree.Version;

            SceneTree.BeginBuild(alreadyInScene);
            try
            {
                BuildCamera();
                BuildBattle();
                BuildUI();

                // Koin jatuhan musuh terbang ke kotak Emas di HUD.
                Battle.CoinTarget  = UI.GoldIcon;
                Battle.CoinArrived = UI.PopGold;
            }
            finally
            {
                SceneTree.EndBuild();
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Dipanggil alat Mini Bar Heroes pada menu Editor untuk menuliskan
        /// kerangka permainan ke dalam scene tanpa menjalankan permainannya.
        /// Data simpanan asli tidak disentuh; cukup profil kosong supaya panel
        /// menu punya isi saat disusun.
        /// </summary>
        public void BuildSceneTreeForEditor()
        {
            if (Profile == null) Profile = PlayerProfile.CreateNew();
            BuildSceneTree();
        }
#endif

        void Start()
        {
            StartStage(Profile.currentDungeon, Profile.currentStage,
                       (Difficulty)Profile.selectedDifficulty);

            // Pertarungan langsung berjalan; jendela hadiah tampil di atasnya.
            if (_offline.HasReward) OpenScreen(ScreenId.Offline);

            // Panduan singkat muncul sekali, sesudah jendela hadiah ditutup.
            if (!Profile.settings.panduanDilihat) _bukaPanduanNanti = true;
        }

        void BuildCamera()
        {
            // Kamera pembersih menutupi seluruh jendela dan mengosongkannya tiap
            // frame. Tanpa ini, area di luar pita arena tidak pernah dibersihkan
            // sehingga panel yang baru ditutup meninggalkan bekas gambar.
            bool made_clearGo;
            GameObject clearGo = SceneTree.Acquire(transform, "ClearCamera", out made_clearGo);
            Camera clear = SceneTree.Comp<Camera>(clearGo);
            clear.orthographic  = true;
            clear.cullingMask   = 0;
            clear.depth         = -100;
            clear.clearFlags    = CameraClearFlags.SolidColor;
            clear.rect          = new Rect(0f, 0f, 1f, 1f);

            // Tanpa HDR, gambar disusun dalam format RGBA 8 bit. Format HDR
            // bawaan URP (R11G11B10) tidak punya kanal alfa, sehingga area yang
            // seharusnya tembus pandang di build berubah menjadi hitam pekat.
            clear.allowHDR  = false;
            clear.allowMSAA = false;
            clear.backgroundColor = GameConfig.WarnaKosongKamera(Application.isEditor);

            bool made_camGo;
            GameObject camGo = SceneTree.Acquire(transform, "MainCamera", out made_camGo);
            camGo.tag = "MainCamera";
            SceneTree.Comp<AudioListener>(camGo);

            Cam = SceneTree.Comp<Camera>(camGo);
            Cam.orthographic     = true;
            Cam.orthographicSize = GameConfig.ArenaWorldHeight * 0.5f;
            Cam.clearFlags       = CameraClearFlags.SolidColor;
            Cam.nearClipPlane    = 0.1f;
            Cam.farClipPlane     = 100f;
            Cam.allowHDR         = false;   // lihat ClearCamera: alfa harus tetap ada
            Cam.allowMSAA        = false;

            // Garis tanah berada pada y = 0, dengan sedikit ruang lantai di bawahnya.
            float groundOffset = GameConfig.GroundOffsetPx / GameConfig.PixelsPerUnit;
            Cam.transform.position = new Vector3(0f, GameConfig.ArenaWorldHeight * 0.5f - groundOffset, -10f);

            // Pembersihan warna sudah ditangani ClearCamera di atas, sehingga
            // kamera arena cukup membersihkan depth saja.
            Cam.clearFlags = CameraClearFlags.Depth;
            Cam.depth      = -50;

            // Walau hanya membersihkan depth, URP tetap mengisi pita arena
            // dengan warna latar kamera ini. Warna bawaan Unity (biru, alfa 0)
            // ditambahkan Windows ke aplikasi di belakang permainan sehingga
            // langit tampak biru (laporan pemilik 2026-12-02). Karena itu kamera
            // arena memakai warna kosong yang sama dengan ClearCamera.
            Cam.backgroundColor = GameConfig.WarnaKosongKamera(Application.isEditor);
        }

        void BuildBattle()
        {
            bool made;
            GameObject go = SceneTree.Acquire(transform, "Battle", out made);

            Battle = SceneTree.Comp<BattleManager>(go);
            Battle.Setup(Cam, Profile);

            Battle.OnProfileChanged += HandleProfileChanged;
            Battle.OnStageCleared += HandleStageCleared;
            Battle.OnDefeat       += HandleDefeat;
            Battle.OnInventoryFull += HandleInventoryFull;
            Battle.OnSecretSealFound += HandleBatuGameDev;
        }

        void BuildUI()
        {
            bool made;
            GameObject go = SceneTree.Acquire(transform, "UIManager", out made);
            UI = SceneTree.Comp<UIManager>(go);
            UI.Setup(this);

            // Baris lambang menu hanya ada di jendela Pahlawan (jendela Pilihan);
            // jendela samping tidak punya, seperti STASH dan CUBE di Taskbar Heroes.
            _hero     = New<HeroScreen>(ScreenId.Loadout,   "Pahlawan");
            _status   = New<StatusScreen>(ScreenId.Status,  "Status", false);
            _portal   = New<PortalScreen>(ScreenId.Portal,  "Portal", false);
            _cube     = New<CubeScreen>(ScreenId.Cube,      "Kubus", false);
            _settings = New<SettingsScreen>(ScreenId.Settings, "Pengaturan", false);
            _about    = New<AboutScreen>(ScreenId.About,    "Tentang", false);
            _pause    = New<PauseScreen>(ScreenId.Pause,    "Jeda", false);
            _offlineScreen = New<OfflineRewardScreen>(ScreenId.Offline, "Hadiah Saat Ditinggal", false);
            _panduan  = New<PanduanScreen>(ScreenId.Panduan, "Panduan", false);

            // Ensiklopedia, Di Balik Desain, dan jendela easter egg GameDev (2026-12-02).
            _ensiklopedia = New<EnsiklopediaScreen>(ScreenId.Ensiklopedia, "Ensiklopedia", false);
            _desain       = New<DiBalikDesainScreen>(ScreenId.DiBalikDesain, "Di Balik Desain", false);
            _rahasia      = New<RahasiaScreen>(ScreenId.Rahasia, "Temuan Rahasia", false);

#if !MBH_RILIS
            Penguji.Pasang(this);   // [Penguji] Panel Penguji untuk uji alfa; build biasa memakai simbol MBH_RILIS
#endif
        }

        T New<T>(ScreenId id, string title, bool showNav = true) where T : UIScreen, new()
        {
            T screen = new T();
            screen.Init(this, UI.ScreenLayer, id, title, showNav);
            UI.Register(screen);
            return screen;
        }

        void BuildOverlay()
        {
            Overlay = gameObject.AddComponent<TaskbarOverlay>();
            Overlay.OnWindowMoved += HandleWindowMoved;

            // Arena bergeser di dalam jendela saat diseret ke dekat tepi layar.
            Overlay.OnArenaShift += ApplyLayout;
        }

        void HandleWindowMoved(int arenaX, int y)
        {
            // Di Editor tidak ada jendela sungguhan, jadi posisinya tidak
            // disimpan. Simpanan dipakai bersama oleh Editor dan build, dan
            // posisi dari Editor hanya akan menaruh jendela build di tempat acak.
#if !UNITY_EDITOR
            Profile.settings.hasStripPos    = true;
            Profile.settings.stripX         = arenaX;
            Profile.settings.windowY        = y;
            Profile.settings.stripPosScale  = ActiveScaleIndex;
            Profile.settings.windowArenaTop = Overlay != null && Overlay.ArenaAtTop;
            SaveNow();
#endif
        }

        // ============================================================
        //  Tata letak & pengaturan
        // ============================================================
        public void ApplySettings()
        {
            AudioManager.Init(transform, Profile.settings);
            AudioManager.ApplySettings();

            if (Overlay != null) Overlay.SetAlwaysOnTop(Profile.settings.alwaysOnTop);
            TerapkanKetebalan();

            ApplyLayout();
            SaveNow();
        }

        /// <summary>
        /// Penggeser "Ketebalan game" di Pengaturan (2026-12-02): menipiskan
        /// arena saja, langsung terlihat, lalu disimpan.
        /// </summary>
        public void AturKetebalan(float k)
        {
            Profile.settings.ketebalanArena = GameConfig.RapikanKetebalan(k);
            TerapkanKetebalan();
            SaveNow();
        }

        /// <summary>Memasang ketebalan arena tersimpan ke penipis arena dan ke pembaca klik tembus.</summary>
        public void TerapkanKetebalan()
        {
            float k = GameConfig.RapikanKetebalan(Profile.settings.ketebalanArena);
            if (UI != null) UI.AturKetebalan(k);
            if (Overlay != null) Overlay.KetebalanArena = k;
        }

        /// <summary>
        /// Menyalakan atau mematikan pin dari Pengaturan. Pilihannya disimpan
        /// sehingga dipakai lagi saat permainan dibuka berikutnya.
        /// </summary>
        public void SetAlwaysOnTop(bool on)
        {
            Profile.settings.alwaysOnTop = on;
            if (Overlay != null) Overlay.SetAlwaysOnTop(on);
            SaveNow();

            Toast(on ? "Game selalu tampil di atas jendela lain."
                     : "Game tidak lagi selalu di atas, jadi bisa tertutup aplikasi lain.",
                  on ? UITheme.Gold : UITheme.TextDim);
        }

        /// <summary>
        /// Mengganti skala tampilan dari Pengaturan (0 = 1x, 1 = 1,5x, 2 = 2x).
        /// Pilihan langsung disimpan sehingga dipakai lagi saat permainan
        /// dibuka berikutnya.
        /// </summary>
        public void SetDisplayScale(int index)
        {
            index = GameConfig.ClampDisplayScale(index);
            if (index == Profile.settings.displayScale) return;

            Profile.settings.displayScale = index;
            SaveNow();

#if UNITY_EDITOR
            // Ukuran jendela Game di Editor hanya bisa diganti dari Editor,
            // lewat ukuran siap pakai MBH 1x, MBH 1,5x, dan MBH 2x.
            Vector2Int size = GameConfig.WindowSizeForScale(index);
            Toast("Di Editor, ganti ukuran tampilan ke \"MBH " +
                  GameConfig.DisplayScaleNames[index] + "\" (" + size.x + " x " + size.y + ").",
                  UITheme.Gold);
#else
            StartCoroutine(ApplyWindowScale(true));
#endif
        }

        /// <summary>
        /// Menyesuaikan ukuran jendela overlay dengan skala tersimpan.
        ///
        /// Saat permainan dibuka, jendela ditempatkan pada posisi tersimpan.
        /// Saat skala diganti dari Pengaturan, pita arena tetap menempel ke
        /// tepi layar terdekat. Seluruh isi permainan kemudian menyesuaikan
        /// diri lewat ApplyLayout karena skalanya dihitung dari lebar jendela.
        /// </summary>
        IEnumerator ApplyWindowScale(bool keepNearestEdge)
        {
#if UNITY_EDITOR
            yield break;
#else
            int index = FittingScale(Profile.settings.displayScale);
            ActiveScaleIndex = index;

            // Sejak 2026-11-07 jendela overlay selebar layar, supaya jendela menu
            // bisa selalu ditaruh di tengah arena di mana pun arenanya. Bagian
            // yang kosong tetap tembus pandang dan tembus klik.
            Vector2Int want = new Vector2Int(TaskbarOverlay.ScreenWidthPx(),
                                             GameConfig.WindowSizeForScale(index).y);

            if (!keepNearestEdge && Overlay != null)
            {
                // Sisi pita dikembalikan dulu, sebab letak jendela tersimpan
                // dihitung dari sisi itu.
                Overlay.InitArenaAtTop(Profile.settings.windowArenaTop);
                _menusBelow = Profile.settings.windowArenaTop;
                if (UI != null) UI.SetMenusBelow(_menusBelow);
            }

            int nx = 0, ny = 0;
            if (keepNearestEdge && Overlay != null)
                Overlay.PositionAfterResize(want.y, GameConfig.ArenaWidthForScale(index),
                                            GameConfig.ArenaHeightForScale(index), out nx, out ny);

            if (Screen.width != want.x || Screen.height != want.y)
            {
                Screen.SetResolution(want.x, want.y, FullScreenMode.Windowed);

                // Menunggu sampai ukurannya benar-benar berubah, maksimal 30 frame.
                for (int i = 0; i < 30 && (Screen.width != want.x || Screen.height != want.y); i++)
                    yield return null;
            }
            yield return null;

            ApplyLayout();

            if (Overlay != null)
            {
                Overlay.Apply(Screen.width, Screen.height);
                GameSettings st = Profile.settings;

                if (keepNearestEdge)
                {
                    Overlay.PlaceAt(nx, ny);
                }
                else if (st.hasStripPos)
                {
                    int posScale = GameConfig.ClampDisplayScale(st.stripPosScale);
                    if (posScale == index)
                        Overlay.PlaceWindow(st.stripX, st.windowY, true);
                    else
                        Overlay.PlaceSavedFromOtherSize(st.stripX, st.windowY,
                                                        GameConfig.ArenaWidthForScale(posScale),
                                                        GameConfig.WindowSizeForScale(posScale).y,
                                                        GameConfig.ArenaHeightForScale(posScale));
                }
                else if (st.hasWindowPos)
                {
                    // Simpanan sebelum 2026-11-06: arena selebar jendela 1220 x 780
                    // (pada 2x) dengan pita setinggi 180, memakai faktor skala lama.
                    // Posisi lama -1 berarti milik jendela 2x.
                    int lamaIdx = st.windowPosScale < 0 ? GameConfig.LegacyScaleFactors.Length - 1
                                                        : Mathf.Clamp(st.windowPosScale, 0, GameConfig.LegacyScaleFactors.Length - 1);
                    float f = GameConfig.LegacyScaleFactors[lamaIdx];
                    Overlay.PlaceSavedFromOtherSize(st.windowX, st.windowY, Mathf.RoundToInt(1220 * f),
                                                    Mathf.RoundToInt(780 * f), Mathf.RoundToInt(180 * f));
                }
                else
                {
                    Overlay.PlaceWindow(0, 0, false);
                }

                Debug.Log("[MBH] Jendela overlay " + Screen.width + " x " + Screen.height +
                          " di (" + Overlay.WindowX + ", " + Overlay.WindowY + "), arena di x " +
                          Overlay.ArenaX + " (geser " + Overlay.ArenaOffsetPx + "), skala " +
                          GameConfig.DisplayScaleNames[index] +
                          (index != Profile.settings.displayScale ? " (pilihan " +
                           GameConfig.DisplayScaleNames[GameConfig.ClampDisplayScale(Profile.settings.displayScale)] +
                           " tidak muat di layar)" : "") +
                          ", gaya overlay " + (Overlay.Applied ? "terpasang." : "GAGAL dipasang."));
            }
#endif
        }

        /// <summary>
        /// Indeks skala yang sedang dipakai. Bisa lebih kecil daripada pilihan
        /// pemain bila layarnya terlalu pendek untuk jendela menu.
        /// </summary>
        public int ActiveScaleIndex { get; private set; } = GameConfig.DefaultDisplayScale;

        /// <summary>
        /// Skala terbesar, sampai pilihan pemain, yang jendelanya (arena beserta
        /// ruang jendela menu) masih muat di area kerja layar. Pilihan pemain
        /// tetap tersimpan, sehingga di layar yang lebih besar ukurannya kembali.
        /// </summary>
        public static int FittingScale(int wanted)
        {
            int index = GameConfig.ClampDisplayScale(wanted);
            int tinggi = TaskbarOverlay.WorkAreaHeightPx();
            while (index > 0 && GameConfig.WindowSizeForScale(index).y > tinggi) index--;
            return index;
        }

        /// <summary>
        /// Skala tata letak. Di build diambil dari skala yang sedang dipakai,
        /// sebab jendelanya selebar layar. Di Editor dihitung dari lebar jendela
        /// Game, yang diperlakukan sebagai bidang rancangan 1220 satuan.
        /// </summary>
        float ActiveScale
        {
            get
            {
#if UNITY_EDITOR
                // Di Editor, jendela Game diperlakukan sebagai jendela rancangan 1220 satuan.
                float w = Mathf.Max(1f, Screen.width);
                return Mathf.Clamp(w / GameConfig.WindowWidthPx, 0.5f, 2f);
#else
                // Di build jendela selebar layar, jadi skala diambil dari pilihan pemain.
                return GameConfig.DisplayScaleFactors[GameConfig.ClampDisplayScale(ActiveScaleIndex)];
#endif
            }
        }

        /// <summary>
        /// Menyesuaikan kanvas, pita arena, dan jendela overlay dengan ukuran
        /// jendela yang sedang berlaku.
        /// </summary>
        void ApplyLayout()
        {
            float scale = ActiveScale;

            if (UI != null) UI.SetScale(scale);

            float barPx   = GameConfig.ArenaHeightPx * scale;
            float arenaPx = GameConfig.ArenaWidthPx * scale;
            float w       = Mathf.Max(1f, Screen.width);
            float frac    = Mathf.Clamp(barPx / Mathf.Max(1f, Screen.height), 0.05f, 1f);

            if (Overlay != null)
            {
                Overlay.ArenaHeightPx = Mathf.RoundToInt(barPx);
                Overlay.ArenaWidthPx  = Mathf.RoundToInt(arenaPx);
            }

            // Arena lebih sempit daripada jendela; letaknya di dalam jendela
            // ditentukan overlay (rata kanan, kecuali di dekat tepi kiri layar).
            float offset = Overlay != null ? Overlay.ArenaOffsetPx : w - arenaPx;
            offset = Mathf.Clamp(offset, 0f, Mathf.Max(0f, w - arenaPx));

            // Pita arena digambar di tepi bawah jendela, atau di tepi atas bila
            // jendela menu sedang terbuka ke bawah.
            bool bawah = UI != null && UI.MenusBelow;
            if (Cam != null)
                Cam.rect = new Rect(offset / w, bawah ? 1f - frac : 0f, Mathf.Clamp(arenaPx / w, 0.05f, 1f), frac);

            if (UI != null) UI.SetArenaOffset(offset / scale);

            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;

            if (Battle != null) Battle.RecalculateBounds();
        }

        bool _menusBelow;

        /// <summary>
        /// Menentukan jendela menu terbuka ke atas atau ke bawah pita arena.
        /// Bila pita diseret ke bagian atas layar sehingga ruang di atasnya
        /// tidak cukup untuk jendela menu, seluruh menu pindah ke bawah pita.
        /// </summary>
        void UpdateMenuSide()
        {
#if !UNITY_EDITOR
            if (Overlay == null || UI == null) return;

            // Selama jendela sedang diseret, susunannya dibiarkan. Menukar sisi
            // di tengah seretan membuat titik acuan seretan tidak cocok lagi,
            // dan jendelanya melompat menempel ke tepi layar.
            if (Overlay.IsDragging) return;

            float butuh = (GameConfig.MenuHeightPx + GameConfig.MenuTopGapPx) * ActiveScale;
            float atas  = Overlay.StripTopOnScreen;
            float bawah = Overlay.ScreenHeightPx - (Overlay.StripTopOnScreen + Overlay.ArenaHeightPx);

            bool keBawah = atas < butuh && bawah > atas;
            if (keBawah == _menusBelow) return;

            _menusBelow = keBawah;
            Overlay.SetArenaAtTop(keBawah);
            UI.SetMenusBelow(keBawah);
            ApplyLayout();
#endif
        }

        float _inventoryWarnTimer;

        void HandleInventoryFull()
        {
            if (_inventoryWarnTimer > 0f) return;
            _inventoryWarnTimer = 15f;
            Toast("Tas penuh (" + GameConfig.InventoryCapacity + "/" +
                  GameConfig.InventoryCapacity + "). Peti Harta yang jatuh akan hilang. " +
                  "Kosongkan Tas lewat Kubus.", UITheme.Bad);
        }

        // ============================================================
        //  Offline Reward (Persamaan 3.1)
        // ============================================================
        /// <summary>Hadiah Saat Ditinggal yang sedang menunggu diambil.</summary>
        public OfflineReward PendingOfflineReward { get { return _offline; } }

        /// <summary>
        /// Menambahkan Hadiah Saat Ditinggal ke simpanan: Emas, dan Pengalaman
        /// penuh untuk setiap pahlawan. Dipanggil tombol AMBIL HADIAH, saat
        /// jendelanya ditutup dengan cara lain, dan saat permainan ditutup,
        /// sehingga hadiahnya tidak pernah hilang. Hanya berlaku sekali.
        /// </summary>
        public void ClaimOfflineReward()
        {
            if (!_offline.HasReward) return;
            OfflineReward r = _offline;
            _offline = new OfflineReward();

            Profile.gold            += r.Gold;
            Profile.totalGoldEarned += r.Gold;
            for (int i = 0; i < Profile.heroes.Length; i++)
            {
                HeroSave hs = Profile.heroes[i];
                if (hs != null) hs.exp = Mathf.Min(GameConfig.MaxCumulativeExp, hs.exp + r.Exp);
            }

            // Tingkat pahlawan bisa naik, jadi status di arena ikut diperbarui.
            if (Battle != null) Battle.RefreshHeroStats();
            if (UI != null)
            {
                UI.RefreshHud();
                UI.Toast("Hadiah Saat Ditinggal diambil: +" + UIKit.FormatNumber(r.Gold) +
                         " Emas, +" + UIKit.FormatNumber(r.Exp) + " Pengalaman", UITheme.Gold);
            }
            AudioManager.PlayCoin();
            SaveNow();
        }

        // ============================================================
        //  Alur stage
        // ============================================================

        /// <summary>
        /// Permintaan memulai stage dari Portal. Stage bos hanya dapat dimasuki
        /// bila pemain memiliki Batu Segel yang sesuai, tetapi Batu Segel baru
        /// dikonsumsi setelah stage bos berhasil dituntaskan (Tabel 3.1).
        /// </summary>
        public void RequestStage(int dungeon, int stage, Difficulty diff)
        {
            if (stage == GameConfig.BossStageIndex && !HasSealFor(dungeon))
            {
                SealStone seal = (SealStone)Mathf.Clamp(dungeon - 1, 0, 2);
                Toast("Tahap bos butuh " + GameDatabase.SealNames[(int)seal] +
                      ". Cari dari Peti Harta.", UITheme.Bad);
                return;
            }

            Profile.selectedDifficulty = (int)diff;
            StartStage(dungeon, stage, diff);
            CloseScreen();
        }

        bool HasSealFor(int dungeon)
        {
            SealStone seal = (SealStone)Mathf.Clamp(dungeon - 1, 0, 2);
            return Profile.CountSeal(seal) > 0;
        }

        public void StartStage(int dungeon, int stage, Difficulty diff)
        {
            Profile.currentDungeon     = dungeon;
            Profile.currentStage       = stage;
            Profile.selectedDifficulty = (int)diff;

            _advancing = false;
            Time.timeScale = 1f;

            _gugurTimer = -1f;
            if (UI != null) UI.HideGugur();

            Battle.StartStage(dungeon, stage, diff);
            SaveNow();
        }

        public void RestartCurrentStage()
        {
            UI.HideAllScreens();
            Time.timeScale = 1f;

            // Mengulang dari menu Jeda saat melawan Mr Rius mengulang pertarungannya.
            // Setelah kalah, pemain kembali ke tahap kampanye dan masuk lagi lewat Portal.
            if (Battle.IsSecretStage && !_rahasiaKalah && Profile.batuGameDev && !Profile.mrRiusKalah)
            {
                StartSecretStage();
                return;
            }

            StartStage(Profile.currentDungeon, Profile.currentStage,
                       (Difficulty)Profile.selectedDifficulty);
        }

        // ============================================================
        //  Easter egg GameDev: Batu Segel GameDev dan Mr Rius (2026-12-02)
        // ============================================================

        /// <summary>Tombol LAWAN di Portal Rahasia.</summary>
        public void RequestSecretStage()
        {
            if (!Profile.batuGameDev)
            {
                Toast("Portal Rahasia butuh " + GameDatabase.SealNames[(int)SealStone.GameDev] + ".", UITheme.Bad);
                return;
            }
            if (Profile.mrRiusKalah)
            {
                Toast(GameConfig.MrRiusNama + " sudah dikalahkan. Ia hanya bisa dikalahkan sekali.", UITheme.Gold);
                return;
            }
            StartSecretStage();
            CloseScreen();
        }

        /// <summary>
        /// Memulai pertarungan Mr Rius. Tahap kampanye yang tersimpan tidak
        /// diubah, sehingga setelah menang atau kalah pemain kembali ke sana.
        /// Batu Segel GameDev tidak terpakai.
        /// </summary>
        void StartSecretStage()
        {
            _advancing = false;
            _rahasiaKalah = false;
            Time.timeScale = 1f;

            _gugurTimer = -1f;
            if (UI != null) UI.HideGugur();

            Battle.StartSecretStage();
            Toast("Memasuki Portal Rahasia. " + GameConfig.MrRiusNama + " menunggu!", UITheme.Good);
            SaveNow();
        }

        /// <summary>Batu Segel GameDev baru saja jatuh: tampilkan jendela Temuan Rahasia.</summary>
        void HandleBatuGameDev()
        {
            Toast(GameDatabase.SealNames[(int)SealStone.GameDev] + " ditemukan! Portal Rahasia terbuka.",
                  UITheme.Good);
            if (_rahasia != null) _rahasia.SiapkanTemuan();
            OpenScreen(ScreenId.Rahasia);
        }

        /// <summary>Membuka jendela Portal langsung pada tab Portal Rahasia.</summary>
        public void BukaPortalRahasia()
        {
            if (_portal != null) _portal.PilihRahasia();
            OpenScreen(ScreenId.Portal);
        }

        /// <summary>Tombol KISAH di jendela Pahlawan: Ensiklopedia pada pahlawan itu.</summary>
        public void BukaKisahPahlawan(HeroClass k)
        {
            if (_ensiklopedia != null) _ensiklopedia.PilihPahlawan(k);
            OpenScreen(ScreenId.Ensiklopedia);
        }

        /// <summary>
        /// Mengganti tema panel menu dari Pengaturan. Tema Hijau GameDev baru
        /// bisa dipilih setelah Mr Rius dikalahkan.
        /// </summary>
        public void GantiTema(int tema)
        {
            if (tema == GameConfig.TemaHijau && !Profile.mrRiusKalah)
            {
                Toast("Tema Hijau masih terkunci. Temukan rahasia pembuat game untuk membukanya.", UITheme.Bad);
                return;
            }
            Profile.settings.tema = tema;
            TerapkanTema();
            SaveNow();
        }

        /// <summary>Memasang tema yang tersimpan di profil dan menggambar ulang seluruh panel.</summary>
        public void TerapkanTema()
        {
            UITheme.Pakai(Profile.settings.tema);
            UISpriteFactory.GambarUlangTema();
            if (UI != null)
            {
                UI.RefreshHud();
                UI.RefreshVisibleScreens();
            }
        }

        void HandleStageCleared()
        {
            // Mr Rius dikalahkan: hadiah kemenangan pertama adalah Tema Hijau GameDev
            // untuk seluruh panel menu, langsung dipasang.
            if (Battle.IsSecretStage)
            {
                Profile.settings.tema = GameConfig.TemaHijau;
                TerapkanTema();
                SaveNow();
                Toast(GameConfig.MrRiusNama + " dikalahkan! Tema Hijau GameDev terbuka.", UITheme.Good);

                if (_rahasia != null) _rahasia.SiapkanMenang();
                OpenScreen(ScreenId.Rahasia);

                if (!_advancing)
                {
                    _advancing = true;
                    StartCoroutine(AdvanceAfterDelay(2.5f));
                }
                return;
            }

            // Batu Segel baru hilang setelah stage bos benar-benar dituntaskan.
            if (Battle.IsBossStage && GameConfig.ConsumeSealOnClear)
            {
                SealStone seal = (SealStone)Mathf.Clamp(Battle.Dungeon - 1, 0, 2);
                if (Profile.ConsumeSeal(seal))
                    Toast(GameDatabase.SealNames[(int)seal] + " terpakai.", UITheme.Gold);
            }

            Toast("Tahap " + Battle.Dungeon + "-" + Battle.Stage + " selesai   +" +
                  UIKit.FormatNumber(Battle.GoldThisStage) + " Emas", UITheme.Good);

            if (!_advancing)
            {
                _advancing = true;
                StartCoroutine(AdvanceAfterDelay(2.5f));
            }
        }

        IEnumerator AdvanceAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            AdvanceToNextStage();
        }

        void AdvanceToNextStage()
        {
            // Selesai melawan Mr Rius: kembali ke tahap kampanye yang ditinggalkan.
            if (Battle.IsSecretStage)
            {
                StartStage(Profile.currentDungeon, Profile.currentStage, (Difficulty)Profile.selectedDifficulty);
                return;
            }

            int dungeon = Profile.currentDungeon;
            int stage   = Profile.currentStage;
            Difficulty diff = (Difficulty)Profile.selectedDifficulty;

            int nextDungeon = dungeon;
            int nextStage   = stage + 1;

            if (nextStage > GameConfig.StagesPerDungeon)
            {
                nextStage = 1;
                nextDungeon = dungeon + 1;
            }

            if (nextDungeon > GameConfig.DungeonCount)
            {
                Profile.RefreshDifficultyUnlock();
                if ((int)diff < Profile.difficultyUnlocked)
                {
                    Difficulty nd = (Difficulty)((int)diff + 1);
                    Toast("Semua tahap selesai. Tingkat " + UIManager.DifficultyName(nd) + " terbuka.",
                          UITheme.Gold);
                    StartStage(1, 1, nd);
                }
                else
                {
                    Toast("Semua tahap sudah selesai. Pilih tahap mana saja di Portal untuk mengulang.",
                          UITheme.Gold);
                    OpenScreen(ScreenId.Portal);
                    StartStage(dungeon, stage, diff);
                }
                return;
            }

            // Stage bos tidak pernah dimasuki otomatis; pemain memilihnya
            // sendiri dari Portal agar Batu Segel tidak terpakai di luar rencana.
            if (nextStage == GameConfig.BossStageIndex)
            {
                SealStone seal = (SealStone)Mathf.Clamp(nextDungeon - 1, 0, 2);
                bool ready = Profile.CountSeal(seal) > 0;
                Toast(ready
                    ? "Tahap " + nextDungeon + "-10 sudah terbuka. Pilih di Portal untuk melawan bos."
                    : "Tahap bos " + nextDungeon + "-10 butuh " + GameDatabase.SealNames[(int)seal] +
                      ". Kumpulkan dulu dari Peti Harta.",
                    UITheme.Gold);
                StartStage(dungeon, stage, diff);
                return;
            }

            StartStage(nextDungeon, nextStage, diff);
        }

        void HandleDefeat()
        {
            // Kalah pada stage bos mengembalikan pemain ke stage 9. Untuk
            // menantang bos lagi, pemain harus memilih sendiri stage X-10 dari
            // Portal. Batu Segel tidak hilang karena stage bos belum tuntas.
            if (Battle.IsSecretStage)
            {
                // Batu Segel GameDev tidak hilang; pemain boleh masuk lagi lewat Portal.
                _rahasiaKalah = true;
                Toast("Kalah dari " + GameConfig.MrRiusNama + ". Batu Segel GameDev tetap ada; " +
                      "masuk lagi lewat Portal Rahasia.", UITheme.Bad);
            }
            else if (Battle.IsBossStage)
            {
                Profile.currentStage = GameConfig.BossStageIndex - 1;
                Toast("Kalah dari bos. Kembali ke tahap " + Battle.Dungeon + "-" +
                      Profile.currentStage + ". Pilih tahap " + Battle.Dungeon +
                      "-10 di Portal untuk mencoba lagi.", UITheme.Bad);
            }

            // Pemberitahuan kecil di arena menggantikan jendela Gugur; ringkasan
            // tahapnya muncul saat kursor diarahkan ke pemberitahuan itu.
            BattleManager b = Battle;
            string ringkasan =
                "Tahap tercapai: " + (b.IsSecretStage ? "Portal Rahasia (" + GameConfig.MrRiusNama + ")"
                                     : b.Dungeon + "-" + b.Stage + "  " + UIManager.DifficultyName(b.Diff)) + "\n" +
                "Musuh dikalahkan: " + (b.IsBossStage ? b.KillsThisStage.ToString()
                                                     : b.KillsThisStage + " / " + b.QuotaTotal) + "\n" +
                "Emas didapat: " + UIKit.FormatNumber(b.GoldThisStage) + "\n" +
                "Pengalaman didapat: " + UIKit.FormatNumber(b.ExpThisStage) + "\n" +
                "Peti Harta didapat: " + b.ChestsThisStage + "\n\n" +
                "Emas, Pengalaman, perlengkapan, dan Batu Magis tetap tersimpan.";
            _gugurTimer = GugurDelay;
            UI.ShowGugur(ringkasan, Mathf.CeilToInt(GugurDelay));
        }

        // ============================================================
        //  Layar
        // ============================================================
        public void OpenScreen(ScreenId id)
        {
            UI.ShowScreen(id);

            // Jeda dan Panduan menghentikan pertarungan selama terbuka.
            Time.timeScale = (id == ScreenId.Pause || id == ScreenId.Panduan) ? 0f : 1f;
        }

        /// <summary>Dipanggil jendela Panduan saat ditutup: panduan tidak muncul sendiri lagi.</summary>
        public void PanduanSelesai()
        {
            if (Profile.settings.panduanDilihat) return;
            Profile.settings.panduanDilihat = true;
            SaveNow();
        }

        /// <summary>
        /// Lambang menu di jendela Pahlawan: membuka jendelanya, atau bila sudah
        /// terbuka, menutup jendela samping itu saja tanpa menutup jendela lain.
        /// </summary>
        public void ToggleScreen(ScreenId id)
        {
            if (!UI.IsScreenVisible(id)) OpenScreen(id);
            else if (UIScreen.SlotOf(id) != 0) HideScreen(id);
            else CloseScreen();
        }

        /// <summary>Menutup satu jendela samping saja; jendela lain tetap terbuka.</summary>
        public void HideScreen(ScreenId id)
        {
            UI.HideScreen(id);
        }

        /// <summary>
        /// Tombol panah pada pita arena: membuka jendela HERO bila belum ada
        /// panel yang terbuka, atau menutup panel yang sedang tampil sehingga
        /// tampilan kembali bersih hanya berisi arena.
        /// </summary>
        public void ToggleMenu()
        {
            if (UI.AnyScreenVisible()) CloseScreen();
            else OpenScreen(ScreenId.Loadout);
        }

        public void CloseScreen()
        {
            UI.HideAllScreens();
            Time.timeScale = 1f;
        }

        public void Toast(string message, Color color)
        {
            if (UI != null) UI.Toast(message, color);
        }

        /// <summary>
        /// Dipanggil pertarungan setiap kali isi simpanan berubah, misalnya
        /// ketika Peti Harta atau Emas jatuh. Jendela yang sedang terbuka ikut
        /// disegarkan supaya barang baru langsung terlihat di tas.
        /// </summary>
        void HandleProfileChanged()
        {
            if (UI == null) return;
            UI.RefreshHud();
            UI.RefreshVisibleScreens();
        }

        public void OnLoadoutChanged()
        {
            if (Battle != null) Battle.RefreshHeroStats();
            SaveNow();
        }

        public void SaveNow() { SaveSystem.Save(Profile); }

        public void ResetProgress()
        {
            SaveSystem.DeleteSave();
            Profile = PlayerProfile.CreateNew();

            Battle.SetProfile(Profile);
            TerapkanTema();
            TerapkanKetebalan();
            Toast("Data simpanan dihapus. Game dimulai dari awal.", UITheme.Gold);
            CloseScreen();
            StartStage(1, 1, Difficulty.Easy);
        }

        public void QuitGame()
        {
            SaveNow();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ============================================================
        //  Siklus
        // ============================================================
        void Update()
        {
            if (_lastScreenW != Screen.width || _lastScreenH != Screen.height)
                ApplyLayout();

            // Esc membuka atau menutup Pause Menu (Tabel 3.2).
            if (InputCompat.EscapePressedThisFrame)
            {
                if (UI.IsScreenVisible(ScreenId.Pause)) CloseScreen();
                else if (UI.AnyScreenVisible())         CloseScreen();
                else                                    OpenScreen(ScreenId.Pause);
            }

            UpdateMenuSide();

            if (Overlay != null)
            {
                Overlay.PanelOpen     = UI.AnyScreenVisible();
                Overlay.PanelRectPx   = UI.VisibleScreenRectPx();

                // Posisi kursor dibaca dari jendela, bukan dari Unity, sebab
                // Unity tidak menerima gerakan tetikus saat jendela sedang
                // tembus klik.
                Vector2 kursor = Overlay.CursorPx;
                Overlay.PointerOverUI    = UI.PointerOverControl(kursor);
                Overlay.PointerOverPanel = UI.PointerOverPanel(kursor);
            }

            if (_inventoryWarnTimer > 0f) _inventoryWarnTimer -= Time.unscaledDeltaTime;

            // Pemberitahuan gugur: tahap diulang sendiri. Waktunya ikut berhenti selama Jeda.
            if (_gugurTimer > 0f)
            {
                _gugurTimer -= Time.deltaTime;
                UI.SetGugurCountdown(Mathf.Max(0, Mathf.CeilToInt(_gugurTimer)));
                if (_gugurTimer <= 0f) RestartCurrentStage();
            }

            if (_offlineScreen != null) _offlineScreen.Tick(Time.unscaledDeltaTime);

            if (_bukaPanduanNanti && !UI.AnyScreenVisible())
            {
                _bukaPanduanNanti = false;
                OpenScreen(ScreenId.Panduan);
            }

            UpdatePetiOtomatis();

            _autoSaveTimer -= Time.unscaledDeltaTime;
            if (_autoSaveTimer <= 0f)
            {
                _autoSaveTimer = 20f;
                SaveNow();
            }
        }

        // ============================================================
        //  Peti Harta terbuka sendiri (2026-11-06)
        // ============================================================
        /// <summary>Lama sebuah Peti Harta menunggu di Tas sebelum terbuka sendiri.</summary>
        public const float PetiOtomatisDetik = 40f;

        // Waktu permainan (Time.time) saat setiap peti pertama kali terlihat di
        // Tas. Hanya selama sesi berjalan; peti dari simpanan mulai menunggu
        // saat permainan dibuka.
        readonly Dictionary<int, float> _petiSejak = new Dictionary<int, float>();
        readonly List<int> _petiHapus = new List<int>();
        float _petiCek;

        /// <summary>Sisa detik sampai Peti Harta berikutnya terbuka sendiri, atau -1 bila tidak ada peti.</summary>
        public float PetiOtomatisSisa { get; private set; } = -1f;

        /// <summary>
        /// Membuka Peti Harta yang sudah 40 detik di Tas tanpa dibuka pemain.
        /// Waktunya memakai jam permainan, jadi ikut berhenti selama Jeda dan
        /// Panduan. Peti bertumpuk dari simpanan lama tidak dibuka saat Tas
        /// penuh, sebab membukanya tidak membebaskan petak dan isinya akan hilang.
        /// </summary>
        void UpdatePetiOtomatis()
        {
            _petiCek -= Time.deltaTime;
            if (_petiCek > 0f || Profile == null) return;

            // Selama barang diseret, isi Tas tidak diubah supaya seretannya tidak batal.
            if (ItemDrag.Current != null) return;
            _petiCek = 0.25f;

            float now = Time.time;
            List<ItemInstance> inv = Profile.inventory;
            for (int i = 0; i < inv.Count; i++)
                if (inv[i].Kind == ItemKind.PetiHarta && !_petiSejak.ContainsKey(inv[i].uid))
                    _petiSejak[inv[i].uid] = now;

            _petiHapus.Clear();
            foreach (KeyValuePair<int, float> kv in _petiSejak)
                if (Profile.FindItem(kv.Key) == null) _petiHapus.Add(kv.Key);
            for (int i = 0; i < _petiHapus.Count; i++) _petiSejak.Remove(_petiHapus[i]);

            float sisa = -1f;
            int dibuka = 0, hilang = 0;
            ItemInstance hadiahTerakhir = null;
            for (int i = inv.Count - 1; i >= 0; i--)
            {
                if (i >= inv.Count) continue;
                ItemInstance it = inv[i];
                if (it.Kind != ItemKind.PetiHarta) continue;

                float tunggu = PetiOtomatisDetik - (now - _petiSejak[it.uid]);
                if (tunggu > 0f)
                {
                    if (sisa < 0f || tunggu < sisa) sisa = tunggu;
                    continue;
                }
                if (it.count > 1 && Profile.InventoryFull) continue;

                ChestType type = it.Chest;
                Profile.RemoveOne(it.uid);
                ItemInstance hadiah = LootSystem.OpenChest(type, Profile.currentDungeon);
                if (Profile.AddItem(hadiah)) { dibuka++; hadiahTerakhir = hadiah; }
                else hilang++;
            }
            PetiOtomatisSisa = sisa;
            if (_hero != null && _hero.Visible) _hero.RefreshPeti();

            if (dibuka + hilang == 0) return;
            if (hilang > 0)
                Toast((dibuka + hilang) + " Peti Harta dibuka otomatis, " + hilang +
                      " hadiah hilang karena Tas penuh.", UITheme.Bad);
            else if (dibuka == 1)
                Toast("Peti Harta dibuka otomatis: " + hadiahTerakhir.DisplayName() + ".", UITheme.Good);
            else
                Toast(dibuka + " Peti Harta dibuka otomatis.", UITheme.Good);
            AudioManager.PlayChest();
            SaveNow();
            UI.RefreshVisibleScreens();
        }

        void OnApplicationQuit()
        {
            // Hadiah yang belum sempat diambil tetap masuk sebelum disimpan.
            ClaimOfflineReward();
            SaveNow();
        }

        void OnApplicationPause(bool paused) { if (paused) SaveNow(); }
    }
}
