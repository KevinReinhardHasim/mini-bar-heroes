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

        Text  _toast;
        float _toastTimer;
        float _hudTimer;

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
            HudLayer.anchorMin = new Vector2(0f, 0f);
            HudLayer.anchorMax = new Vector2(1f, 0f);
            HudLayer.pivot     = new Vector2(0.5f, 0f);
            HudLayer.anchoredPosition = Vector2.zero;
            HudLayer.sizeDelta = new Vector2(0f, GameConfig.ArenaHeightPx);

            BuildHud();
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

            if (HudLayer != null)
            {
                float sisi = below ? 1f : 0f;
                HudLayer.anchorMin = new Vector2(0f, sisi);
                HudLayer.anchorMax = new Vector2(1f, sisi);
                HudLayer.pivot     = new Vector2(0.5f, sisi);
                HudLayer.anchoredPosition = Vector2.zero;
                HudLayer.sizeDelta = new Vector2(0f, GameConfig.ArenaHeightPx);
            }

            foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens) kv.Value.ApplySide();
            PlaceToast();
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
            PlaceToast();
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
            // ── Chip stage di sudut kiri ────────────────────────────
            Image info = UIKit.NewImage(HudLayer, "InfoChip", UISpriteFactory.HudStrip(), Color.white);
            UIKit.TopLeft(info, 8f, GameConfig.HudStripTopPad, 190f, GameConfig.HudStripHeight);
            info.raycastTarget = false;

            _stageText = UIKit.Label(info.transform, "1-1", UITheme.HudFontBig, UITheme.Gold,
                                     TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_stageText, 10f, 1f, 172f, 22f);

            _enemyText = UIKit.Label(info.transform, "", UITheme.FontSmall, UITheme.TextDim);
            UIKit.TopLeft(_enemyText, 10f, 22f, 172f, 15f);

            // ── Chip Gold ───────────────────────────────────────────
            Image goldChip = UIKit.NewImage(HudLayer, "GoldChip", UISpriteFactory.HudStrip(), Color.white);
            UIKit.TopLeft(goldChip, 204f, GameConfig.HudStripTopPad, 165f, GameConfig.HudStripHeight);
            goldChip.raycastTarget = false;

            Text goldCap = UIKit.Label(goldChip.transform, "EMAS", UITheme.FontTiny, UITheme.TextFaint,
                                       TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(goldCap, 10f, 0f, 145f, 14f);

            _goldText = UIKit.Label(goldChip.transform, "0", UITheme.HudFontBig, UITheme.Gold,
                                    TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_goldText, 10f, 15f, 145f, 22f);

            // ── Peringatan Inventory penuh ──────────────────────────
            _fullChipImage = UIKit.NewImage(HudLayer, "FullChip", UISpriteFactory.HudStrip(),
                                            new Color(1f, 0.55f, 0.55f, 1f));
            _fullChip = (RectTransform)_fullChipImage.transform;
            UIKit.TopLeft(_fullChipImage, 375f, GameConfig.HudStripTopPad, 210f, GameConfig.HudStripHeight);
            _fullChipImage.raycastTarget = false;

            Text fullText = UIKit.WrapLabel(_fullChipImage.transform,
                "TAS PENUH\nbarang yang jatuh akan hilang", 12, UITheme.Bad,
                TextAnchor.MiddleCenter);
            UIKit.Stretch(fullText, 6f, 2f, 6f, 2f);
            _fullChipImage.gameObject.SetActive(false);

            // ── Chip bos di tengah ──────────────────────────────────
            _bossChipImage = UIKit.NewImage(HudLayer, "BossChip", UISpriteFactory.HudStrip(), Color.white);
            _bossChip = (RectTransform)_bossChipImage.transform;
            UIKit.Place(_bossChip, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -GameConfig.HudStripTopPad), new Vector2(430f, GameConfig.HudStripHeight));
            _bossChipImage.raycastTarget = false;

            _bossText = UIKit.Label(_bossChipImage.transform, "", UITheme.HudFontSmall, UITheme.Text,
                                    TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_bossText, 10f, 10f, 2f, 18f);

            Image bossTrack = UIKit.NewImage(_bossChipImage.transform, "BossBar",
                                             UISpriteFactory.BarTrack(), Color.white);
            UIKit.TopStretch(bossTrack, 12f, 12f, 24f, 12f);
            _bossBarFill = UIKit.ProgressBar(bossTrack.transform, UITheme.BarBoss);
            _bossChipImage.gameObject.SetActive(false);

            // ── Tombol menu di sudut kanan ──────────────────────────
            _menuButton = UIKit.TextButton(HudLayer, "Pilihan", UITheme.HudFontBig,
                                           _app.ToggleMenu, true);
            UIKit.TopRight(_menuButton, 8f, GameConfig.HudStripTopPad, 132f, GameConfig.HudStripHeight);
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

        /// <summary>
        /// Pesan singkat diletakkan di sebelah kiri jendela yang terbuka supaya
        /// tidak menimpanya. Bila ruang di kirinya terlalu sempit (jendela Status
        /// ikut terbuka), pesan dipindah ke pita arena tepat di bawah chip HUD.
        /// </summary>
        void PlaceToast()
        {
            if (_toast == null) return;
            RectTransform bg = _toast.transform.parent as RectTransform;
            RectTransform canvasRt = Canvas != null ? Canvas.transform as RectTransform : null;
            if (bg == null || canvasRt == null) return;

            float canvasW  = canvasRt.rect.width;
            float leftmost = canvasW;
            foreach (KeyValuePair<ScreenId, UIScreen> kv in _screens)
            {
                if (!kv.Value.Visible) continue;
                float left = canvasW - UIScreen.SlotRightOffset(kv.Value.Slot) - GameConfig.MenuWidthPx;
                leftmost = Mathf.Min(leftmost, left);
            }

            float width = 700f, x = 0f, y = GameConfig.ArenaHeightPx + 8f;
            if (leftmost < canvasW)
            {
                float free = leftmost - 16f;
                if (free >= 320f)
                {
                    width = Mathf.Min(700f, free - 16f);
                    x = free * 0.5f - canvasW * 0.5f;
                }
                else
                {
                    y = GameConfig.ArenaHeightPx - GameConfig.HudStripTopPad - GameConfig.HudStripHeight - 40f;
                }
            }
            // Pita di bagian atas layar: pesan singkat ikut pindah ke bawah pita.
            float sisi = MenusBelow ? 1f : 0f;
            bg.anchorMin = new Vector2(0.5f, sisi);
            bg.anchorMax = new Vector2(0.5f, sisi);
            bg.pivot     = new Vector2(0.5f, sisi);
            bg.anchoredPosition = new Vector2(x, MenusBelow ? -y : y);
            bg.sizeDelta = new Vector2(Mathf.Max(200f, width), 34f);
        }

        // ============================================================
        //  Pembaruan
        // ============================================================
        void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toast != null)
                    _toast.transform.parent.gameObject.SetActive(false);
            }

            _hudTimer -= Time.unscaledDeltaTime;
            if (_hudTimer <= 0f)
            {
                _hudTimer = 0.08f;
                RefreshHud();
            }
        }

        public void RefreshHud()
        {
            if (_app == null || _app.Profile == null) return;
            PlayerProfile p = _app.Profile;
            BattleManager b = _app.Battle;

            _goldText.text = UIKit.FormatNumber(p.gold);
            _fullChipImage.gameObject.SetActive(p.InventoryFull);

            if (b == null) return;

            _stageText.text = b.Dungeon + "-" + b.Stage + "   " +
                              DifficultyName(b.Diff).ToUpperInvariant();

            if (b.IsBossStage)
            {
                _enemyText.text = "Tahap bos";

                bool alive = b.Boss != null && !b.Boss.IsDead;
                _bossChipImage.gameObject.SetActive(alive);
                if (alive)
                {
                    _bossBarFill.fillAmount = b.Boss.HpRatio;
                    _bossText.text = GameConfig.BossNames[Mathf.Clamp(b.Dungeon - 1, 0, 2)] +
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
