using System.Collections;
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
        DeathScreen    _death;
        OfflineRewardScreen _offlineScreen;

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
#if UNITY_EDITOR
            clear.backgroundColor = new Color(0.05f, 0.04f, 0.07f, 1f);
#else
            clear.backgroundColor = new Color(0f, 0f, 0f, 0f);
#endif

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
            _death    = New<DeathScreen>(ScreenId.Death,    "Gugur", false);
            _offlineScreen = New<OfflineRewardScreen>(ScreenId.Offline, "Hadiah Saat Ditinggal", false);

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
        }

        void HandleWindowMoved(int x, int y)
        {
            // Di Editor tidak ada jendela sungguhan, jadi posisinya tidak
            // disimpan. Simpanan dipakai bersama oleh Editor dan build, dan
            // posisi dari Editor hanya akan menaruh jendela build di tempat acak.
#if !UNITY_EDITOR
            Profile.settings.hasWindowPos   = true;
            Profile.settings.windowX        = x;
            Profile.settings.windowY        = y;
            Profile.settings.windowPosScale = Profile.settings.displayScale;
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

            ApplyLayout();
            SaveNow();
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

            Toast(on ? "Permainan selalu di atas jendela lain."
                     : "Pin dimatikan. Permainan dapat tertutup aplikasi lain.",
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
            int index = GameConfig.ClampDisplayScale(Profile.settings.displayScale);
            Vector2Int want = GameConfig.WindowSizeForScale(index);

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
                Overlay.PositionAfterResize(want.x, want.y, GameConfig.ArenaHeightForScale(index),
                                            out nx, out ny);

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

                // Simpanan lama mencatat posisi untuk jendela 2x.
                int posScale = st.windowPosScale < 0 ? GameConfig.DisplayScaleNames.Length - 1
                                                     : st.windowPosScale;

                if (keepNearestEdge)
                {
                    Overlay.PlaceAt(nx, ny);
                }
                else if (st.hasWindowPos && posScale != index)
                {
                    Vector2Int old = GameConfig.WindowSizeForScale(posScale);
                    Overlay.PlaceSavedFromOtherSize(st.windowX, st.windowY, old.x, old.y,
                                                    GameConfig.ArenaHeightForScale(posScale));
                }
                else
                {
                    Overlay.PlaceWindow(st.windowX, st.windowY, st.hasWindowPos);
                }

                Debug.Log("[MBH] Jendela overlay " + Screen.width + " x " + Screen.height +
                          " di (" + Overlay.WindowX + ", " + Overlay.WindowY + "), skala " +
                          GameConfig.DisplayScaleNames[index] + ", gaya overlay " +
                          (Overlay.Applied ? "terpasang." : "GAGAL dipasang."));
            }
#endif
        }

        /// <summary>
        /// Skala tata letak, dihitung dari lebar jendela yang sedang dipakai.
        /// Antarmuka selalu disusun pada bidang rancangan 1220 x 780 satuan,
        /// sehingga tetap utuh walau jendela Game di dalam Editor berukuran
        /// lain.
        /// </summary>
        float ActiveScale
        {
            get
            {
                float w = Mathf.Max(1f, Screen.width);
                return Mathf.Clamp(w / GameConfig.ArenaWidthPx, 0.5f, 2f);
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

            float barPx = GameConfig.ArenaHeightPx * scale;
            float frac  = Mathf.Clamp(barPx / Mathf.Max(1f, Screen.height), 0.05f, 1f);

            // Pita arena digambar di tepi bawah jendela, atau di tepi atas bila
            // jendela menu sedang terbuka ke bawah.
            bool bawah = UI != null && UI.MenusBelow;
            if (Cam != null) Cam.rect = new Rect(0f, bawah ? 1f - frac : 0f, 1f, frac);

            if (Overlay != null) Overlay.ArenaHeightPx = Mathf.RoundToInt(barPx);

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
                  GameConfig.InventoryCapacity + "). Peti Harta yang jatuh akan hilang " +
                  "sampai Tas dikosongkan lewat Kubus.", UITheme.Bad);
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
                UI.Toast("Hadiah Saat Ditinggal diambil   +" + UIKit.FormatNumber(r.Gold) +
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
                Toast("Tahap bos memerlukan " + GameDatabase.SealNames[(int)seal] +
                      ". Peroleh dari Peti Harta.", UITheme.Bad);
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

            Battle.StartStage(dungeon, stage, diff);
            SaveNow();
        }

        public void RestartCurrentStage()
        {
            UI.HideAllScreens();
            Time.timeScale = 1f;
            StartStage(Profile.currentDungeon, Profile.currentStage,
                       (Difficulty)Profile.selectedDifficulty);
        }

        void HandleStageCleared()
        {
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
                    Toast("Seluruh tahap tuntas. Tingkat " + UIManager.DifficultyName(nd) + " terbuka.",
                          UITheme.Gold);
                    StartStage(1, 1, nd);
                }
                else
                {
                    Toast("Seluruh tahap telah dituntaskan. Pilih tahap mana pun dari Portal untuk mengulang.",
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
                    ? "Tahap " + nextDungeon + "-10 siap. Pilih dari Portal untuk melawan bos."
                    : "Tahap bos " + nextDungeon + "-10 memerlukan " + GameDatabase.SealNames[(int)seal] +
                      ". Kumpulkan dari Peti Harta terlebih dahulu.",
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
            if (Battle.IsBossStage)
            {
                Profile.currentStage = GameConfig.BossStageIndex - 1;
                Toast("Kalah melawan bos. Kembali ke tahap " + Battle.Dungeon + "-" +
                      Profile.currentStage + ". Pilih tahap " + Battle.Dungeon +
                      "-10 dari Portal untuk mencoba lagi.", UITheme.Bad);
            }
            OpenScreen(ScreenId.Death);
        }

        // ============================================================
        //  Layar
        // ============================================================
        public void OpenScreen(ScreenId id)
        {
            UI.ShowScreen(id);
            Time.timeScale = (id == ScreenId.Pause) ? 0f : 1f;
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
            Toast("Data simpanan dihapus. Permainan dimulai dari awal.", UITheme.Gold);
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

            if (_death != null) _death.Tick(Time.unscaledDeltaTime);

            _autoSaveTimer -= Time.unscaledDeltaTime;
            if (_autoSaveTimer <= 0f)
            {
                _autoSaveTimer = 20f;
                SaveNow();
            }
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
