using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Kerangka umum seluruh layar menu.
    ///
    /// Setiap menu berupa jendela tegak selebar <see cref="GameConfig.MenuWidthPx"/>
    /// yang alasnya menempel ke pita arena. Seperti STASH, HERO, dan CUBE pada
    /// Taskbar Heroes, jendela bisa terbuka berdampingan: Pahlawan menjadi
    /// jendela utama di tengah, Status di kiri, sedangkan Portal, Kubus,
    /// Pengaturan, dan Tentang bergantian di kanan. Jeda dan Gugur tampil
    /// sendirian di tengah.
    ///
    /// Hanya jendela Pahlawan yang punya baris lambang menu di bagian bawah.
    /// Area di luar jendela tetap tembus klik ke desktop.
    /// </summary>
    public abstract class UIScreen
    {
        public ScreenId Id { get; protected set; }
        public bool     Visible { get; private set; }

        /// <summary>Kotak jendela menu ini, dipakai untuk menentukan area tembus klik.</summary>
        public RectTransform RootRect { get { return Root; } }

        protected GameApp       App;
        protected RectTransform Root;
        protected RectTransform Body;
        protected Text          TitleText;

        Button[] _navButtons;

        const float NavSize    = 40f;
        const float BodySide   = 12f;
        const float BodyTop    = 40f;
        const float BodyBottom = 58f;

        /// <summary>Celah antarjendela saat beberapa jendela terbuka berdampingan.</summary>
        public const float WindowGap = 12f;

        /// <summary>
        /// Tempat jendela: Status di kiri (-1), Pahlawan beserta Jeda dan Gugur
        /// di tengah (0), serta Portal, Kubus, Pengaturan, dan Tentang di kanan (1).
        /// </summary>
        public static int SlotOf(ScreenId id)
        {
            switch (id)
            {
                case ScreenId.Status:
                case ScreenId.Ensiklopedia:
                case ScreenId.Penguji:      // [Penguji]
                    return -1;
                case ScreenId.Portal:
                case ScreenId.Cube:
                case ScreenId.Settings:
                case ScreenId.About:
                case ScreenId.DiBalikDesain:
                    return 1;
                default:
                    return 0;
            }
        }

        public int Slot { get { return SlotOf(Id); } }

        /// <summary>
        /// Tepi kiri jendela dari tepi kiri kanvas, dalam satuan rancangan.
        /// Diisi UIManager.SusunJendela: jendela tengah selalu di tengah arena,
        /// dan jendela samping di sisi yang masih cukup ruang.
        /// </summary>
        public float LeftX;

        /// <summary>
        /// Letak tepi kiri jendela tengah, jendela kiri (Status), dan jendela kanan
        /// (Portal, Kubus, Pengaturan, Tentang) pada kanvas selebar canvasW, untuk
        /// arena yang tengahnya di arenaCenter (2026-11-07).
        ///
        /// Jendela tengah selalu tepat di tengah arena, kecuali harus digeser
        /// supaya tidak keluar kanvas. Jendela samping menempel di sisinya
        /// masing-masing; bila sisi itu tidak cukup ruang, jendela pindah ke sisi
        /// lain. Bila keduanya terbuka dan hanya satu sisi yang cukup untuk dua
        /// jendela, keduanya berderet di sisi itu dengan jendela pemilik sisi
        /// tersebut menempel ke jendela tengah. Bila tidak ada sisi yang cukup untuk
        /// dua jendela (kanvas sempit), ketiganya berderet dan jendela tengah
        /// digeser secukupnya supaya semuanya tetap di dalam kanvas.
        /// </summary>
        public static void SusunX(float canvasW, float arenaCenter, bool kiriBuka, bool kananBuka,
                                  out float tengah, out float kiri, out float kanan)
        {
            float w = GameConfig.MenuWidthPx, m = GameConfig.MenuRightGapPx, step = w + WindowGap;
            tengah = Mathf.Clamp(arenaCenter - w * 0.5f, m, Mathf.Max(m, canvasW - m - w));

            float ruangKiri  = tengah - m;
            float ruangKanan = canvasW - m - (tengah + w);
            bool kiriMuat  = ruangKiri  >= step, kananMuat  = ruangKanan >= step;

            kiri  = tengah - step;
            kanan = tengah + step;
            if (kiriBuka && kananBuka)
            {
                if (kiriMuat && kananMuat) return;
                if (ruangKiri >= 2f * step)  { kanan = tengah - 2f * step; return; }
                if (ruangKanan >= 2f * step) { kiri  = tengah + 2f * step; return; }
                tengah = Mathf.Clamp(tengah, m + step, Mathf.Max(m + step, canvasW - m - w - step));
                kiri   = tengah - step;
                kanan  = tengah + step;
                return;
            }
            if (!kiriMuat && kananMuat) kiri = tengah + step;
            if (!kananMuat && kiriMuat) kanan = tengah - step;
        }

        /// <summary>Menu yang muncul pada baris navigasi bawah setiap jendela.</summary>
        // Lambang Ensiklopedia (buku) ditambahkan 2026-12-02 sebelum Pengaturan.
        static readonly ScreenId[] NavTargets =
        {
            ScreenId.Loadout, ScreenId.Status, ScreenId.Portal,
            ScreenId.Cube,    ScreenId.Ensiklopedia, ScreenId.Settings
        };

        static readonly string[] NavCaptions =
        {
            "Pahlawan", "Status", "Portal", "Kubus", "Ensiklopedia", "Pengaturan"
        };

        static readonly UiIcon[] NavIcons =
        {
            UiIcon.Pahlawan, UiIcon.Status, UiIcon.Portal, UiIcon.Kubus, UiIcon.Buku, UiIcon.Pengaturan
        };

        static readonly string[] NavInfo =
        {
            "Pahlawan, perlengkapan, tas, dan formasi.",
            "Rincian status dan kemampuan tiap pahlawan.",
            "Pilih babak, tahap, dan tingkat kesulitan.",
            "Gabung barang, jual barang, serta pasang dan lepas Batu Magis.",
            "Koleksi Batu Magis serta kisah pahlawan, babak, dan tokoh.",
            "Suara, jendela, dan data simpanan."
        };

        /// <summary>
        /// Lebar bidang rancangan isi jendela. Seluruh layar disusun pada ukuran
        /// tetap ini; bila ruang yang tersedia lebih kecil, isinya diperkecil
        /// oleh FitBody, bukan dipotong.
        /// </summary>
        protected float BodyWidth
        {
            get { return GameConfig.MenuWidthPx - 2f * BodySide; }
        }

        /// <summary>
        /// Tinggi rancangan jendela ini. Seluruh menu memakai tinggi penuh;
        /// jendela kecil seperti Hadiah Saat Ditinggal boleh lebih pendek.
        /// </summary>
        protected virtual float WindowHeight
        {
            get { return GameConfig.MenuHeightPx; }
        }

        /// <summary>
        /// Ruang kosong di bawah isi jendela. Bawaannya cukup untuk baris lambang
        /// menu; jendela kecil tanpa baris itu boleh memperkecilnya.
        /// </summary>
        protected virtual float BottomMargin
        {
            get { return BodyBottom; }
        }

        /// <summary>Lebar pita judul di atas jendela.</summary>
        protected virtual float BannerWidth
        {
            get { return Mathf.Min(GameConfig.MenuWidthPx * 0.62f, 260f); }
        }

        /// <summary>Tinggi bidang rancangan isi jendela.</summary>
        protected float BodyHeight
        {
            get { return WindowHeight - BodyTop - BottomMargin; }
        }

        RectTransform _bodyArea;

        /// <summary>
        /// Tinggi jendela dibatasi ruang yang benar-benar tersedia di atas pita
        /// arena, sehingga banner judul tidak pernah keluar layar walaupun
        /// jendela Game sedang berukuran lain.
        /// </summary>
        protected float PanelHeight
        {
            get
            {
                float available = App.UI.CanvasHeight - GameConfig.ArenaHeightPx - GameConfig.MenuTopGapPx;
                return Mathf.Clamp(Mathf.Min(WindowHeight, available), Mathf.Min(260f, WindowHeight),
                                   WindowHeight);
            }
        }

        public void Init(GameApp app, Transform parent, ScreenId id, string title, bool showNav = true)
        {
            App = app;
            Id  = id;

            // Jendela tegak di tempatnya (kiri, tengah, atau kanan), alasnya
            // menempel ke pita arena.
            Root = UIKit.NewRect(parent, "Screen_" + id);
            ApplySide();

            Image panel = UIKit.Panel(Root, "Panel");
            UIKit.Stretch(panel, 0f, 0f, 0f, 0f);

            TitleText = UIKit.Banner(panel.transform, title.ToUpperInvariant(),
                                     BannerWidth);

            Button close = UIKit.TextButton(panel.transform, "X", UITheme.FontHeader,
                                            delegate { CloseThis(); });
            UIKit.TopRight(close, 9f, 8f, 30f, 26f);

            // Isi jendela ditempatkan pada wadah berukuran rancangan tetap, lalu
            // wadah itu diperkecil agar selalu muat pada ruang yang tersedia.
            _bodyArea = UIKit.NewRect(panel.transform, "BodyArea");
            UIKit.Stretch(_bodyArea, BodySide, BottomMargin, BodySide, BodyTop);

            Body = UIKit.NewRect(_bodyArea, "Body");
            Body.anchorMin = new Vector2(0.5f, 1f);
            Body.anchorMax = new Vector2(0.5f, 1f);
            Body.pivot     = new Vector2(0.5f, 1f);
            Body.anchoredPosition = Vector2.zero;
            Body.sizeDelta = new Vector2(BodyWidth, BodyHeight);

            if (showNav) BuildNav(panel.transform);

            BuildBody();
            Root.gameObject.SetActive(false);
        }

        /// <summary>
        /// Tombol X: jendela samping hanya menutup dirinya sendiri, sedangkan
        /// jendela tengah menutup seluruh jendela.
        /// </summary>
        void CloseThis()
        {
            if (Slot != 0) App.HideScreen(Id);
            else           App.CloseScreen();
        }

        /// <summary>
        /// Baris navigasi bawah, hanya pada jendela Pahlawan: lima lambang menu
        /// dan satu lambang Tutup, dibentangkan merata selebar jendela. Lambang
        /// jendela samping membuka jendelanya di kiri atau kanan, dan menekannya
        /// sekali lagi menutup jendela itu. Nama tiap menu muncul saat kursor
        /// diarahkan ke lambangnya.
        /// </summary>
        void BuildNav(Transform panel)
        {
            _navButtons = new Button[NavTargets.Length];

            int count = NavTargets.Length + 1;
            float spacing = (BodyWidth - count * NavSize) / (count - 1);

            for (int i = 0; i < NavTargets.Length; i++)
            {
                ScreenId target = NavTargets[i];
                Button b = UIKit.IconButton(panel, NavCaptions[i],
                                            SpriteFactory.Ui(NavIcons[i]),
                                            NavCaptions[i], NavInfo[i],
                                            delegate
                                            {
                                                if (target == ScreenId.Loadout) App.OpenScreen(target);
                                                else                            App.ToggleScreen(target);
                                            });
                PaksaBawahKiri(b, BodySide + i * (NavSize + spacing), 9f, NavSize, NavSize);
                _navButtons[i] = b;
            }

            Button tutup = UIKit.IconButton(panel, "Tutup", SpriteFactory.Ui(UiIcon.Tutup),
                                            "Tutup", "Menutup jendela ini dan kembali ke arena.",
                                            delegate { App.CloseScreen(); });
            PaksaBawahKiri(tutup, BodySide + NavTargets.Length * (NavSize + spacing), 9f,
                           NavSize, NavSize);
        }

        /// <summary>
        /// Menempatkan lambang menu di kiri-bawah, termasuk lambang yang sudah
        /// tersimpan di scene. Sejak lambang Ensiklopedia ditambahkan
        /// (2026-12-02) jarak antarlambang berubah, jadi letak lama di scene
        /// tidak lagi berlaku.
        /// </summary>
        static void PaksaBawahKiri(Component c, float x, float y, float w, float h)
        {
            RectTransform rt = (RectTransform)c.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>Menandai lambang menu yang jendelanya sedang terbuka.</summary>
        public void RefreshNav()
        {
            if (_navButtons == null) return;
            for (int i = 0; i < _navButtons.Length; i++)
            {
                ScreenId t = NavTargets[i];
                bool open = t == Id || App.UI.IsScreenVisible(t) ||
                            (t == ScreenId.Settings && (App.UI.IsScreenVisible(ScreenId.About) ||
                                                        App.UI.IsScreenVisible(ScreenId.DiBalikDesain)));
                UIKit.SetIconActive(_navButtons[i], open);
            }
        }

        /// <summary>
        /// Menempatkan jendela menempel pada pita arena: di atas pita seperti
        /// biasa, atau di bawah pita bila pita sedang berada di bagian atas
        /// layar sehingga ruang di atasnya tidak cukup.
        /// </summary>
        public void ApplySide()
        {
            if (Root == null) return;

            bool bawah = App != null && App.UI != null && App.UI.MenusBelow;
            float sisi = bawah ? 1f : 0f;

            Root.anchorMin = new Vector2(0f, sisi);
            Root.anchorMax = new Vector2(0f, sisi);
            Root.pivot     = new Vector2(0f, sisi);
            Root.anchoredPosition = new Vector2(LeftX,
                                                bawah ? -GameConfig.ArenaHeightPx : GameConfig.ArenaHeightPx);
            Root.sizeDelta = new Vector2(GameConfig.MenuWidthPx, PanelHeight);
        }

        protected abstract void BuildBody();

        public virtual void Refresh() { }

        public virtual void Show()
        {
            Visible = true;
            if (Root != null)
            {
                ApplySide();
                Root.gameObject.SetActive(true);
            }
            FitBody();
            RefreshNav();
            Refresh();
        }

        public virtual void Hide()
        {
            Visible = false;
            if (Root != null) Root.gameObject.SetActive(false);
        }

        /// <summary>Menyesuaikan skala isi jendela dengan ruang yang tersedia.</summary>
        void FitBody()
        {
            if (Body == null || _bodyArea == null) return;

            Canvas.ForceUpdateCanvases();
            float availableH = _bodyArea.rect.height;
            float availableW = _bodyArea.rect.width;
            if (availableH <= 1f || availableW <= 1f) return;

            float s = Mathf.Min(1f, availableH / BodyHeight, availableW / BodyWidth);
            Body.localScale = new Vector3(s, s, 1f);
        }

        protected PlayerProfile Profile { get { return App.Profile; } }

        // ============================================================
        //  Pembantu tata letak
        // ============================================================
        protected static void ApplyTabState(Button[] tabs, int active)
        {
            for (int i = 0; i < tabs.Length; i++) UIKit.SetTabActive(tabs[i], i == active);
        }

        /// <summary>
        /// Deretan tab berbentuk lambang. Nama tiap tab muncul sebagai tooltip,
        /// sehingga tulisan yang panjang tidak perlu dipaksakan masuk ke dalam
        /// kotak tombol yang sempit.
        /// </summary>
        protected Button[] BuildIconTabs(Transform parent, string[] names, Sprite[] icons,
                                         string[] info, float x, float y, float size, float gap,
                                         System.Action<int> onSelect)
        {
            Button[] tabs = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                Button b = UIKit.IconButton(parent, names[i], icons[i], names[i],
                                            info != null ? info[i] : "",
                                            delegate { onSelect(index); }, 6f);
                UIKit.TopLeft(b, x + i * (size + gap), y, size, size);
                tabs[i] = b;
            }
            return tabs;
        }

        protected static void ApplyIconTabState(Button[] tabs, int active)
        {
            for (int i = 0; i < tabs.Length; i++) UIKit.SetIconActive(tabs[i], i == active);
        }

        protected Image Section(string name, float x, float y, float w, float h, string header)
        {
            Image card = UIKit.Card(Body, name);
            UIKit.TopLeft(card, x, y, w, h);

            if (!string.IsNullOrEmpty(header))
            {
                Text t = UIKit.Label(card.transform, header, UITheme.FontSmall, UITheme.Gold,
                                     TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.TopLeft(t, 10f, 4f, w - 20f, 18f);
            }
            return card;
        }
    }
}
