using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Pengelola antarmuka.
    ///
    /// Tampilan bawaan hanya berupa pita arena dengan beberapa chip kecil di
    /// sudutnya, persis seperti Taskbar Heroes, sehingga ruang bertarung tetap
    /// lega. Satu tombol panah ke atas membuka jendela menu, dan setiap panel
    /// memiliki baris navigasi sendiri untuk berpindah menu atau menutupnya.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public Canvas        Canvas;
        public CanvasScaler  Scaler;
        public RectTransform ScreenLayer;
        public RectTransform HudLayer;

        /// <summary>
        /// True bila jendela menu terbuka ke bawah pita arena, yaitu ketika
        /// pita sedang berada di bagian atas layar.
        /// </summary>
        public bool MenusBelow { get; private set; }

        GameApp _app;

        Text   _stageText, _enemyText, _goldText;
        Image  _bossBarFill, _bossChipImage, _fullChipImage;
        Text   _bossText;
        RectTransform _bossChip, _fullChip;
        Button _menuButton;

        // Pemberitahuan gugur di tengah atas arena (menggantikan jendela Gugur).
        Image  _gugurChip;
        Text   _gugurHitung;
        Button _gugurUlangi;

        // Jarak tepi kiri arena dari tepi kiri kanvas, dalam satuan rancangan.
        float _arenaOffset = GameConfig.WindowWidthPx - GameConfig.ArenaWidthPx;

        // Lebar kanvas saat jendela menu terakhir disusun; bila berubah, disusun ulang.
        float _susunLebar;

        Text  _toast;
        float _toastTimer;
        float _hudTimer;

        // Angka "+N" di kotak Emas setiap kali koin jatuhan musuh tiba.
        Text  _goldPop;
        float _goldPopTimer;
        long  _goldPopSum;
        const float GoldPopSeconds = 1.2f;

        /// <summary>Ikon koin di kotak Emas; tujuan terbang koin jatuhan musuh.</summary>
        public RectTransform GoldIcon { get; private set; }

        readonly Dictionary<ScreenId, UIScreen> _screens = new Dictionary<ScreenId, UIScreen>();

        // ============================================================
        //  Penyiapan
        // ============================================================
        public void Setup(GameApp app)
        {
            _app = app;

            bool madeCanvas;
            GameObject canvasGo = SceneTree.Acquire(transform, SceneTree.UiRootName,
                                                    out madeCanvas, typeof(RectTransform));

            Canvas = SceneTree.Comp<Canvas>(canvasGo);
            Canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 100;

            Scaler = SceneTree.Comp<CanvasScaler>(canvasGo);
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            Scaler.scaleFactor = 1f;

            SceneTree.Comp<GraphicRaycaster>(canvasGo);

            EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                bool madeEs;
                GameObject esGo = SceneTree.Acquire(transform, "EventSystem", out madeEs);
                eventSystem = SceneTree.Comp<EventSystem>(esGo);
            }
            EnsureInputModule(eventSystem);

            ScreenLayer = UIKit.NewRect(canvasGo.transform, "Screens");
            UIKit.Stretch(ScreenLayer, 0f, 0f, 0f, 0f);

            HudLayer = UIKit.NewRect(canvasGo.transform, "Hud");
            PlaceHudLayer();

            BuildHud();
            BuildKetebalan();
            BuildToast(canvasGo.transform);
            UITooltip.Create(canvasGo.transform);
        }

        /// <summary>
        /// Memastikan EventSystem selalu memakai modul input yang benar, dalam
        /// keadaan menyala, dan sudah memiliki aksi. Pemeriksaan ini tetap
        /// dijalankan walaupun EventSystem-nya berasal dari scene yang
        /// tersimpan, sebab EventSystem lama tanpa aksi membuat seluruh klik
        /// antarmuka tidak berfungsi.
        /// </summary>
        static void EnsureInputModule(EventSystem es)
        {
            if (es == null) return;
            es.enabled = true;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            // Modul lama tidak dapat dipakai bersama Input System package.
            StandaloneInputModule modulLama = es.GetComponent<StandaloneInputModule>();
            if (modulLama != null)
            {
                if (Application.isPlaying) Destroy(modulLama);
                else                       DestroyImmediate(modulLama);
            }

            UnityEngine.InputSystem.UI.InputSystemUIInputModule module =
                SceneTree.Comp<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(es.gameObject);
            module.enabled = true;

            // Aksi Point dipakai untuk menyorot tombol, sedangkan Left Click
            // dipakai untuk menekannya. Bila salah satunya hilang, tombol masih
            // menyala saat disorot tetapi tidak dapat diklik, jadi seluruh aksi
            // bawaan dipasang ulang.
            bool aksiHilang = module.actionsAsset == null ||
                              module.point == null     || module.point.action == null ||
                              module.leftClick == null || module.leftClick.action == null;

            if (aksiHilang)
            {
                module.AssignDefaultActions();
                Debug.Log("[MBH] Aksi input pada EventSystem dipasang ulang karena belum lengkap.");
            }
#else
            SceneTree.Comp<StandaloneInputModule>(es.gameObject).enabled = true;
#endif
        }

        /// <summary>
        /// Tinggi kanvas dalam satuan antarmuka. Dipakai panel agar ukurannya
        /// benar pada Window Scale mana pun, sebab Screen.height berupa piksel
        /// layar sedangkan tata letak antarmuka memakai satuan kanvas.
        /// </summary>
        public float CanvasHeight
        {
            get
            {
                RectTransform rt = Canvas != null ? Canvas.transform as RectTransform : null;
                return rt != null && rt.rect.height > 1f
                     ? rt.rect.height : UnityEngine.Screen.height;
            }
        }

        public void SetScale(float scale)
        {
            if (Scaler == null) return;

            float baru = Mathf.Clamp(scale, 0.5f, 2f);
            if (Mathf.Approximately(baru, Scaler.scaleFactor)) return;

            Scaler.scaleFactor = baru;

            // Ukuran huruf ikut berubah, jadi Unity menyusun ulang lembar
            // hurufnya. Tanpa disegarkan, sebagian tulisan masih memakai lembar
            // lama dan terlihat buram atau kacau sampai permainan dibuka ulang.
            SegarkanTulisan();
        }

        /// <summary>
        /// Menyuruh seluruh tulisan menggambar ulang dirinya. Dipakai setelah
        /// skala berubah dan setelah Unity menyusun ulang lembar huruf.
        /// </summary>
        public void SegarkanTulisan()
        {
            if (Canvas == null) return;

            Text[] semua = Canvas.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < semua.Length; i++)
            {
                if (semua[i] == null) continue;
                semua[i].FontTextureChanged();
                semua[i].SetAllDirty();
            }
            Canvas.ForceUpdateCanvases();
        }

        void OnEnable()
        {
            Font.textureRebuilt += LembarHurufBerubah;
        }

        void OnDisable()
        {
            Font.textureRebuilt -= LembarHurufBerubah;
        }

        // Lembar huruf disusun ulang Unity di tengah proses menggambar ulang
        // antarmuka. Menyegarkan tulisan saat itu juga ditolak Unity dengan
        // galat "already inside a graphic rebuild loop", dan galat itu membuat
        // Play Mode berhenti bila Error Pause menyala. Jadi penyegarannya
        // ditunda ke LateUpdate.
        bool _segarkanNanti;

        void LembarHurufBerubah(Font f)
        {
            if (f == UIFonts.Runtime) _segarkanNanti = true;
        }

        void LateUpdate()
        {
            if (!_segarkanNanti) return;
            _segarkanNanti = false;
            SegarkanTulisan();
        }

        public void Register(UIScreen screen) { _screens[screen.Id] = screen; }

        /// <summary>
        /// Memindahkan HUD dan seluruh jendela menu ke sisi lain pita arena.
        /// Dipanggil GameApp ketika pita diseret ke bagian atas layar, dan
        /// ketika pita kembali turun.
        /// </summary>
        public void SetMenusBelow(bool below)
        {
            MenusBelow = below;
            PlaceHudLayer();

            SusunJendela();
            PlaceToast();
        }

        /// <summary>
        /// Letak arena di dalam jendela, dalam satuan rancangan dari tepi kiri
        /// kanvas. HUD menempel pada arena, jadi ikut bergeser.
        /// </summary>
        public void SetArenaOffset(float units)
        {
            if (Mathf.Abs(units - _arenaOffset) < 0.01f) return;
            _arenaOffset = units;
            PlaceHudLayer();
            SusunJendela();
            PlaceToast();
        }

        /// <summary>HUD selebar arena, di tepi bawah kanvas (atau tepi atas bila menu terbuka ke bawah).</summary>
        // ============================================================
        //  Ketebalan arena (2026-12-02)
        // ============================================================
        Image    _ketebalan;
        Material _ketebalanMat;

        /// <summary>Ketebalan arena yang sedang berlaku, 0,2 sampai 1.</summary>
        public float KetebalanArena { get; private set; } = GameConfig.KetebalanBawaan;

        /// <summary>
        /// Penipis arena: satu Image seluas pita arena, anak terakhir lapisan
        /// HUD, dengan shader MbhKetebalan. Image ini mengalikan seluruh isi
        /// pita yang sudah tergambar (kamera arena dan HUD) dengan ketebalan,
        /// sedangkan jendela menu berada di luar pita sehingga tetap pekat.
        /// Di scene Image ini selalu tersimpan mati dan tanpa material.
        /// </summary>
        void BuildKetebalan()
        {
            _ketebalan = UIKit.NewImage(HudLayer, "Ketebalan", null, Color.white);
            UIKit.Stretch(_ketebalan, 0f, 0f, 0f, 0f);
            _ketebalan.raycastTarget = false;
            _ketebalan.enabled = false;
            _ketebalan.transform.SetAsLastSibling();
        }

        /// <summary>Memasang ketebalan arena (0,2 sampai 1); 1 berarti penipis dimatikan.</summary>
        public void AturKetebalan(float k)
        {
            KetebalanArena = GameConfig.RapikanKetebalan(k);
            if (_ketebalan == null || !Application.isPlaying) return;

            bool aktif = KetebalanArena < 0.999f;
            if (aktif && _ketebalanMat == null)
            {
                Shader sh = Resources.Load<Shader>(GameConfig.KetebalanShader);
                if (sh != null)
                {
                    _ketebalanMat = new Material(sh);
                    _ketebalanMat.name = "Ketebalan";
                    _ketebalanMat.hideFlags = HideFlags.DontSave;
                }
                else Debug.LogWarning("[MBH] Shader ketebalan tidak ditemukan: " + GameConfig.KetebalanShader);
            }
            aktif = aktif && _ketebalanMat != null;

            _ketebalan.material = aktif ? _ketebalanMat : null;
            _ketebalan.color    = new Color(1f, 1f, 1f, KetebalanArena);
            _ketebalan.enabled  = aktif;
            if (aktif) _ketebalan.transform.SetAsLastSibling();
        }

        void PlaceHudLayer()
        {
            if (HudLayer == null) return;
            float sisi = MenusBelow ? 1f : 0f;
            HudLayer.anchorMin = new Vector2(0f, sisi);
            HudLayer.anchorMax = new Vector2(0f, sisi);
            HudLayer.pivot     = new Vector2(0f, sisi);
            HudLayer.anchoredPosition = new Vector2(_arenaOffset, 0f);
            HudLayer.sizeDelta = new Vector2(GameConfig.ArenaWidthPx, GameConfig.ArenaHeightPx);
        }

        public UIScreen Screen(ScreenId id)
        {
            UIScreen s;
            return _screens.TryGetValue(id, out s) ? s : null;
        }

        /// <summary>
        /// Membuka satu jendela pada tempatnya.
        ///
        /// Jendela samping (kiri atau kanan) selalu ditemani jendela Pahlawan di
        /// tengah dan menggantikan jendela lain yang menempati sisi yang sama.
        /// Pahlawan membiarkan jendela samping tetap terbuka, sedangkan Jeda dan
        /// Gugur selalu tampil sendirian.
        /// </summary>
        public void ShowScreen(ScreenId id)
        {
            UIScreen s = Screen(id);
            if (s == null) return;           // menu tanpa panel diabaikan

            if (s.Slot == 0)
            {
                bool keepSides = id == ScreenId.Loadout;
                foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens)
                    if (kv.Key != id && (!keepSides || kv.Value.Slot == 0)) kv.Value.Hide();
            }
            else
            {
                foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens)
                {
                    if (kv.Key == id) continue;
                    bool sameSide  = kv.Value.Slot == s.Slot;
                    bool otherMain = kv.Value.Slot == 0 && kv.Key != ScreenId.Loadout;
                    if (sameSide || otherMain) kv.Value.Hide();
                }

                UIScreen main = Screen(ScreenId.Loadout);
                if (main != null && !main.Visible) main.Show();
            }

            s.Show();
            AfterWindowsChanged();
        }

        /// <summary>Menutup satu jendela saja; jendela lain tetap terbuka.</summary>
        public void HideScreen(ScreenId id)
        {
            UIScreen s = Screen(id);
            if (s == null || !s.Visible) return;
            s.Hide();
            AfterWindowsChanged();
        }

        public void HideAllScreens()
        {
            foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens) kv.Value.Hide();
            AfterWindowsChanged();
        }

        void AfterWindowsChanged()
        {
            UIScreen main = Screen(ScreenId.Loadout);
            if (main != null && main.Visible) main.RefreshNav();
            RefreshMenuButton();
            SusunJendela();
            PlaceToast();
        }

        /// <summary>Lebar kanvas dalam satuan rancangan.</summary>
        public float CanvasWidth
        {
            get
            {
                RectTransform rt = Canvas != null ? Canvas.transform as RectTransform : null;
                return rt != null && rt.rect.width > 1f ? rt.rect.width : UnityEngine.Screen.width;
            }
        }

        /// <summary>
        /// Menempatkan semua jendela menu menurut letak arena: jendela tengah di
        /// tengah arena, jendela samping di sisinya (lihat UIScreen.SusunX).
        /// Jendela yang tertutup ikut diberi letak, supaya langsung tepat saat dibuka.
        /// </summary>
        public void SusunJendela()
        {
            bool kiriBuka = false, kananBuka = false;
            foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens)
            {
                if (!kv.Value.Visible) continue;
                if (kv.Value.Slot < 0) kiriBuka = true;
                if (kv.Value.Slot > 0) kananBuka = true;
            }

            float cw = CanvasWidth, tengahArena = _arenaOffset + GameConfig.ArenaWidthPx * 0.5f;
            float tengah, kiri, kanan, abaikan, kiriSendiri, kananSendiri;
            UIScreen.SusunX(cw, tengahArena, kiriBuka, kananBuka, out tengah, out kiri, out kanan);

            // Jendela yang sedang tertutup diberi letak seolah ia satu-satunya jendela samping.
            UIScreen.SusunX(cw, tengahArena, true, false, out abaikan, out kiriSendiri, out abaikan);
            UIScreen.SusunX(cw, tengahArena, false, true, out abaikan, out abaikan, out kananSendiri);

            foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens)
            {
                UIScreen s = kv.Value;
                if (s.Slot == 0)     s.LeftX = tengah;
                else if (s.Slot < 0) s.LeftX = s.Visible ? kiri : kiriSendiri;
                else                 s.LeftX = s.Visible ? kanan : kananSendiri;
                s.ApplySide();
            }
        }

        /// <summary>Menyegarkan isi seluruh jendela menu yang sedang terbuka.</summary>
        public void RefreshVisibleScreens()
        {
            foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens)
                if (kv.Value.Visible) kv.Value.Refresh();
        }

        public bool AnyScreenVisible()
        {
            foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens)
                if (kv.Value.Visible) return true;
            return false;
        }

        static readonly Vector3[] _corners = new Vector3[4];

        /// <summary>
        /// Kotak gabungan seluruh jendela yang sedang terbuka dalam piksel layar,
        /// dengan sedikit kelonggaran supaya banner judul yang menyembul di atas
        /// jendela ikut dapat diklik. Jendela samping selalu menempel pada
        /// jendela tengah, jadi kotak gabungannya tidak mencakup area kosong
        /// selain celah sempit antarjendela.
        /// </summary>
        public Rect VisibleScreenRectPx()
        {
            const float Pad = 12f;
            bool any = false;
            float xMin = 0f, yMin = 0f, xMax = 0f, yMax = 0f;

            foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens)
            {
                if (!kv.Value.Visible || kv.Value.RootRect == null) continue;

                kv.Value.RootRect.GetWorldCorners(_corners);
                float x0 = _corners[0].x - Pad, y0 = _corners[0].y - Pad;
                float x1 = _corners[2].x + Pad, y1 = _corners[2].y + Pad;

                if (!any) { xMin = x0; yMin = y0; xMax = x1; yMax = y1; any = true; }
                else
                {
                    xMin = Mathf.Min(xMin, x0); yMin = Mathf.Min(yMin, y0);
                    xMax = Mathf.Max(xMax, x1); yMax = Mathf.Max(yMax, y1);
                }
            }
            return any ? Rect.MinMaxRect(xMin, yMin, xMax, yMax) : new Rect(0f, 0f, 0f, 0f);
        }

        public bool IsScreenVisible(ScreenId id)
        {
            UIScreen s = Screen(id);
            return s != null && s.Visible;
        }

        /// <summary>
        /// True bila kursor berada di atas bagian yang bisa ditekan atau
        /// digulir: tombol, kotak barang, penggeser, dan daftar. Bagian kosong
        /// jendela menu sengaja tidak termasuk, supaya jendela permainan dapat
        /// diseret dari situ.
        /// </summary>
        public bool PointerOverControl(Vector2 posPx)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;

            PointerEventData data = new PointerEventData(es);
            data.position = posPx;

            List<RaycastResult> hasil = new List<RaycastResult>();
            es.RaycastAll(data, hasil);

            for (int i = 0; i < hasil.Count; i++)
            {
                GameObject go = hasil[i].gameObject;
                if (go == null) continue;
                if (go.GetComponentInParent<Selectable>() != null) return true;
                if (go.GetComponentInParent<ScrollRect>() != null) return true;
            }
            return false;
        }

        /// <summary>True bila kursor berada di dalam salah satu jendela menu yang terbuka.</summary>
        public bool PointerOverPanel(Vector2 posPx)
        {
            foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens)
            {
                UIScreen s = kv.Value;
                if (!s.Visible || s.RootRect == null) continue;

                s.RootRect.GetWorldCorners(_corners);
                if (posPx.x >= _corners[0].x && posPx.x <= _corners[2].x &&
                    posPx.y >= _corners[0].y && posPx.y <= _corners[2].y) return true;
            }
            return false;
        }

        public bool PointerOverUI()
        {
            EventSystem es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }

        // ============================================================
        //  HUD arena
        // ============================================================
        void BuildHud()
        {
            // Sejak 2026-11-06 chip tahap, Emas, dan tombol Pilihan berada di atas
            // pasir di bawah arena; langitnya dibiarkan bersih. Chip di scene yang
            // masih di letak lama (tepi atas) ikut dipindah.
            float pasir = GameConfig.HudSandY;
            float top   = GameConfig.HudStripTopPad;
            float h     = GameConfig.HudStripHeight;

            // ── Chip tahap di kiri pasir ────────────────────────────
            Image info = UIKit.NewImage(HudLayer, "InfoChip", UISpriteFactory.HudStrip(), Color.white);
            UIKit.MoveTopLeft(info, new Rect(8f, top, 190f, h), 8f, pasir, 190f, h);
            info.raycastTarget = false;

            _stageText = UIKit.Label(info.transform, "1-1", UITheme.HudFontBig, UITheme.Gold,
                                     TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_stageText, 10f, 1f, 172f, 22f);

            _enemyText = UIKit.Label(info.transform, "", UITheme.FontSmall, UITheme.TextDim);
            UIKit.TopLeft(_enemyText, 10f, 22f, 172f, 15f);

            // ── Chip Gold ───────────────────────────────────────────
            Image goldChip = UIKit.NewImage(HudLayer, "GoldChip", UISpriteFactory.HudStrip(), Color.white);
            UIKit.MoveTopLeft(goldChip, new Rect(204f, top, 165f, h), 204f, pasir, 165f, h);
            goldChip.raycastTarget = false;

            Text goldCap = UIKit.Label(goldChip.transform, "EMAS", UITheme.FontTiny, UITheme.TextFaint,
                                       TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(goldCap, 10f, 0f, 145f, 14f);

            _goldText = UIKit.Label(goldChip.transform, "0", UITheme.HudFontBig, UITheme.Gold,
                                    TextAnchor.MiddleLeft, FontStyle.Bold);
            // Koin Emas di depan angka; angkanya bergeser ke kanan memberi tempat.
            UIKit.MoveTopLeft(_goldText, new Rect(10f, 15f, 145f, 22f), 33f, 15f, 124f, 22f);

            Image coin = UIKit.NewImage(goldChip.transform, "IkonEmas", SpriteFactory.CoinIcon(), Color.white);
            UIKit.TopLeft(coin, 9f, 16f, 20f, 20f);
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            GoldIcon = coin.rectTransform;

            _goldPop = UIKit.Label(goldChip.transform, "TambahEmas", "", UITheme.FontTiny, UITheme.Gold,
                                   TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.TopLeft(_goldPop, 60f, 0f, 97f, 14f);
            _goldPop.raycastTarget = false;
            _goldPop.gameObject.SetActive(false);

            // ── Peringatan Inventory penuh, di kiri atas arena ──────
            _fullChipImage = UIKit.NewImage(HudLayer, "FullChip", UISpriteFactory.HudStrip(),
                                            new Color(1f, 0.55f, 0.55f, 1f));
            _fullChip = (RectTransform)_fullChipImage.transform;
            UIKit.MoveTopLeft(_fullChipImage, new Rect(375f, top, 210f, h), 8f, top, 210f, h);
            _fullChipImage.raycastTarget = false;

            Text fullText = UIKit.WrapLabel(_fullChipImage.transform,
                "TAS PENUH\nbarang yang jatuh akan hilang", 12, UITheme.Bad,
                TextAnchor.MiddleCenter);
            UIKit.Stretch(fullText, 6f, 2f, 6f, 2f);
            _fullChipImage.gameObject.SetActive(false);

            // ── Chip bos di kanan atas, di sisi bos datang ──────────
            // Arena yang lebih sempit tidak muat chip bos di tengah bersama tanda
            // Tas penuh, jadi chip bos digeser ke kanan.
            _bossChipImage = UIKit.NewImage(HudLayer, "BossChip", UISpriteFactory.HudStrip(), Color.white);
            _bossChip = (RectTransform)_bossChipImage.transform;
            UIKit.MovePlace(_bossChip, new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(430f, h),
                            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -top), new Vector2(440f, h));
            _bossChipImage.raycastTarget = false;

            _bossText = UIKit.Label(_bossChipImage.transform, "", UITheme.HudFontSmall, UITheme.Text,
                                    TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_bossText, 10f, 10f, 2f, 18f);

            Image bossTrack = UIKit.NewImage(_bossChipImage.transform, "BossBar",
                                             UISpriteFactory.BarTrack(), Color.white);
            UIKit.TopStretch(bossTrack, 12f, 12f, 24f, 12f);
            _bossBarFill = UIKit.ProgressBar(bossTrack.transform, UITheme.BarBoss);
            _bossChipImage.gameObject.SetActive(false);

            // ── Tombol menu di kanan pasir ──────────────────────────
            _menuButton = UIKit.TextButton(HudLayer, "Pilihan", UITheme.HudFontBig,
                                           _app.ToggleMenu, true);
            UIKit.MoveTopRight(_menuButton, new Rect(8f, top, 132f, h), 8f, pasir, 132f, h);

            // ── Pemberitahuan gugur di tengah atas arena ────────────
            // Menggantikan jendela Gugur (2026-11-06): kecil supaya tidak
            // mengganggu, dan tahap tetap diulang sendiri setelah beberapa detik.
            // Ringkasan tahap muncul saat kursor diarahkan ke kotak ini.
            const float GugurW = 300f, UlangiW = 74f;
            float gx = (GameConfig.ArenaWidthPx - GugurW - 8f - UlangiW) * 0.5f;
            _gugurChip = UIKit.NewImage(HudLayer, "GugurChip", UISpriteFactory.HudStrip(),
                                        new Color(1f, 0.62f, 0.62f, 1f));
            UIKit.TopLeft(_gugurChip, gx, 6f, GugurW, 40f);

            Text gJudul = UIKit.Label(_gugurChip.transform, "Judul", "SEMUA PAHLAWAN GUGUR",
                                      UITheme.FontSmall, UITheme.Bad, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(gJudul, 12f, 3f, GugurW - 20f, 18f);
            _gugurHitung = UIKit.Label(_gugurChip.transform, "Hitung", "", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(_gugurHitung, 12f, 21f, GugurW - 20f, 15f);

            _gugurUlangi = UIKit.TextButton(HudLayer, "ULANGI", UITheme.FontSmall,
                                            delegate { _app.RestartCurrentStage(); }, true);
            UIKit.TopLeft(_gugurUlangi, gx + GugurW + 8f, 10f, UlangiW, 32f);

            _gugurChip.gameObject.SetActive(false);
            _gugurUlangi.gameObject.SetActive(false);
        }

        /// <summary>True selama pemberitahuan gugur tampil di arena.</summary>
        public bool GugurVisible { get { return _gugurChip != null && _gugurChip.gameObject.activeSelf; } }

        /// <summary>Menampilkan pemberitahuan gugur beserta ringkasan tahap untuk kotak info.</summary>
        public void ShowGugur(string ringkasan, int detik)
        {
            if (_gugurChip == null) return;
            _gugurChip.gameObject.SetActive(true);
            _gugurUlangi.gameObject.SetActive(true);
            HoverInfo.Attach(_gugurChip.gameObject, "SEMUA PAHLAWAN GUGUR", UITheme.Bad, ringkasan);
            SetGugurCountdown(detik);
            RefreshHud();
        }

        public void SetGugurCountdown(int detik)
        {
            if (_gugurHitung != null) _gugurHitung.text = "Tahap diulang dalam " + detik + " detik";
        }

        public void HideGugur()
        {
            if (_gugurChip == null || !_gugurChip.gameObject.activeSelf) return;
            _gugurChip.gameObject.SetActive(false);
            _gugurUlangi.gameObject.SetActive(false);
            RefreshHud();
        }

        void RefreshMenuButton()
        {
            if (_menuButton == null) return;
            UIKit.SetButtonCaption(_menuButton, AnyScreenVisible() ? "Tutup" : "Pilihan");
        }

        void BuildToast(Transform parent)
        {
            Image bg = UIKit.NewImage(parent, "Toast", UISpriteFactory.Card(), Color.white);
            UIKit.Place((RectTransform)bg.transform,
                        new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                        new Vector2(0f, GameConfig.ArenaHeightPx + 8f), new Vector2(700f, 34f));

            _toast = UIKit.WrapLabel(bg.transform, "", UITheme.FontBody, UITheme.Text,
                                     TextAnchor.MiddleCenter);
            UIKit.Stretch(_toast, 10f, 2f, 10f, 2f);
            bg.gameObject.SetActive(false);
        }

        public void Toast(string message, Color color)
        {
            if (_toast == null) return;
            _toast.text  = message;
            _toast.color = color;
            _toast.transform.parent.gameObject.SetActive(true);
            _toastTimer = 4f;
            PlaceToast();
        }

        const float ToastHeight = 34f;

        /// <summary>Tepi bawah chip di tepi atas arena yang sedang tampil, diukur dari tepi atas arena; 0 bila tidak ada.</summary>
        float TepiBawahChipAtas()
        {
            if (GugurVisible) return 6f + 40f;
            bool chip = (_bossChipImage != null && _bossChipImage.gameObject.activeSelf) ||
                        (_fullChipImage != null && _fullChipImage.gameObject.activeSelf);
            return chip ? GameConfig.HudStripTopPad + GameConfig.HudStripHeight : 0f;
        }

        float _toastChipTerakhir = -1f;

        /// <summary>
        /// Pesan singkat selalu berada di tengah arena (2026-11-07). Sejak jendela
        /// game selebar layar, ruang kosong di samping jendela menu bisa berada di
        /// atas aplikasi lain, jadi pesan tidak lagi dicarikan tempat di sana.
        ///
        /// Tanpa jendela menu, pesan berada tepat di atas arena. Selama ada jendela
        /// menu, pesan masuk ke bagian atas arena tepat di bawah jendela Pahlawan,
        /// dan turun ke bawah chip bos, Tas penuh, atau Gugur bila chip itu tampil.
        /// Bila pita diseret ke bagian atas layar (menu terbuka ke bawah), pesan
        /// berada tepat di atas pasir supaya tidak menimpa chip HUD.
        /// </summary>
        void PlaceToast()
        {
            if (_toast == null) return;
            RectTransform bg = _toast.transform.parent as RectTransform;
            RectTransform canvasRt = Canvas != null ? Canvas.transform as RectTransform : null;
            if (bg == null || canvasRt == null) return;

            float canvasW = canvasRt.rect.width;
            float width = Mathf.Min(700f, GameConfig.ArenaWidthPx - 16f);
            float x = _arenaOffset + GameConfig.ArenaWidthPx * 0.5f - canvasW * 0.5f;

            float chip = TepiBawahChipAtas();
            _toastChipTerakhir = chip;

            // y = jarak dari tepi kanvas di sisi pita arena ke tepi pesan yang terdekat.
            float y;
            if (!AnyScreenVisible())
                y = GameConfig.ArenaHeightPx + 8f;
            else
            {
                float atas = MenusBelow
                    ? GameConfig.ArenaHeightPx - GameConfig.GroundBandPx - 4f - ToastHeight
                    : (chip > 0f ? chip + 4f : GameConfig.HudStripTopPad);
                y = MenusBelow ? atas : GameConfig.ArenaHeightPx - atas - ToastHeight;
            }

            float sisi = MenusBelow ? 1f : 0f;
            bg.anchorMin = new Vector2(0.5f, sisi);
            bg.anchorMax = new Vector2(0.5f, sisi);
            bg.pivot     = new Vector2(0.5f, sisi);
            bg.anchoredPosition = new Vector2(x, MenusBelow ? -y : y);
            bg.sizeDelta = new Vector2(Mathf.Max(200f, width), ToastHeight);
        }

        // ============================================================
        //  Pembaruan
        // ============================================================
        void Update()
        {
            // Lebar kanvas bisa berubah sebingkai setelah skala atau ukuran jendela diganti.
            float cw = CanvasWidth;
            if (Mathf.Abs(cw - _susunLebar) > 0.5f)
            {
                _susunLebar = cw;
                SusunJendela();
                PlaceToast();
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toast != null)
                    _toast.transform.parent.gameObject.SetActive(false);
                // Chip bos atau Tas penuh bisa muncul selagi pesan tampil.
                else if (Mathf.Abs(TepiBawahChipAtas() - _toastChipTerakhir) > 0.1f)
                    PlaceToast();
            }

            // Penipis arena harus tetap anak terakhir lapisan HUD. Chip yang
            // ditambahkan belakangan (misalnya chip Penguji) jatuh di belakangnya
            // sehingga ikut menipis bersama arena.
            if (_ketebalan != null && _ketebalan.enabled &&
                _ketebalan.transform.GetSiblingIndex() != HudLayer.childCount - 1)
                _ketebalan.transform.SetAsLastSibling();

            if (_goldPopTimer > 0f && _goldPop != null)
            {
                _goldPopTimer -= Time.unscaledDeltaTime;
                Color c = _goldPop.color;
                c.a = Mathf.Clamp01(_goldPopTimer / 0.4f);
                _goldPop.color = c;
                if (_goldPopTimer <= 0f) _goldPop.gameObject.SetActive(false);
            }

            _hudTimer -= Time.unscaledDeltaTime;
            if (_hudTimer <= 0f)
            {
                _hudTimer = 0.08f;
                RefreshHud();
            }
        }

        /// <summary>
        /// Memunculkan "+N" di kotak Emas saat koin jatuhan tiba. Koin yang tiba
        /// beruntun dijumlahkan ke angka yang sama supaya tidak bertumpuk.
        /// </summary>
        public void PopGold(int amount)
        {
            if (_goldPop == null || amount <= 0) return;
            _goldPopSum   = _goldPopTimer > 0f ? _goldPopSum + amount : amount;
            _goldPopTimer = GoldPopSeconds;
            _goldPop.text = "+" + UIKit.FormatNumber(_goldPopSum);
            _goldPop.gameObject.SetActive(true);
        }

        public void RefreshHud()
        {
            if (_app == null || _app.Profile == null) return;
            PlayerProfile p = _app.Profile;
            BattleManager b = _app.Battle;

            _goldText.text = UIKit.FormatGold(p.gold);

            // Selama pemberitahuan gugur tampil, chip di tepi atas arena disembunyikan.
            bool gugur = GugurVisible;
            _fullChipImage.gameObject.SetActive(p.InventoryFull && !gugur);

            if (b == null) return;

            _stageText.text = b.IsSecretStage
                ? "PORTAL RAHASIA"
                : b.Dungeon + "-" + b.Stage + "   " + DifficultyName(b.Diff).ToUpperInvariant();

            if (b.IsBossStage)
            {
                _enemyText.text = b.IsSecretStage ? "Bos rahasia" : "Tahap bos";

                bool alive = b.Boss != null && !b.Boss.IsDead;
                _bossChipImage.gameObject.SetActive(alive && !gugur);
                if (alive)
                {
                    _bossBarFill.fillAmount = b.Boss.HpRatio;
                    _bossText.text = b.Boss.BossName +
                                     "   " + Mathf.CeilToInt(b.Boss.Hp) + " / " +
                                     Mathf.CeilToInt(b.Boss.Stats.MaxHp);
                    _bossText.color = UITheme.Text;
                }
            }
            else
            {
                _enemyText.text = "Musuh " + b.KillsThisStage + " / " + b.QuotaTotal;
                _bossChipImage.gameObject.SetActive(false);
            }
        }

        public static string DifficultyName(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy:   return "Mudah";
                case Difficulty.Medium: return "Sedang";
                default:                return "Sulit";
            }
        }
    }
}
