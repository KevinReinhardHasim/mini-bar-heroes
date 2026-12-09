using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela Pahlawan pada jendela menu tegak, disusun sesuai rancangan yang
    /// disetujui pemilik permainan.
    ///
    /// Dari atas ke bawah: tab ketiga pahlawan, kartu pahlawan berisi potret
    /// yang dikelilingi lima kotak perlengkapan, baris penyaring tas, kisi tas
    /// enam kolom yang dapat digulir, lalu satu baris bawah yang menggabungkan
    /// tab Tas dan Formasi dengan tombol aksi barang terpilih.
    ///
    /// Kotak perlengkapan hanya memuat ikon dan bingkai kelangkaan; rinciannya
    /// muncul saat di-hover. Barang yang sedang terpasang tidak ikut muncul di
    /// tas karena tempatnya sudah ada pada kotak perlengkapan.
    /// </summary>
    public class HeroScreen : UIScreen
    {
        int  _heroIndex;
        int  _selectedUid;

        // ── Kartu pahlawan ──
        Button[] _heroTabs;
        Image _portrait, _expTrack, _expBar;
        Text  _heroName, _heroLevel, _expText, _statText;

        // ── Gambar penuh pahlawan (dibuka dengan mengeklik potret) ──
        RectTransform _fullView;
        Image _fullImage;
        Text  _fullTitle, _fullClass, _fullDesc;
        readonly Image[]  _slotBox  = new Image[5];
        readonly Image[]  _slotIcon = new Image[5];
        readonly ItemDrag[] _slotDrag = new ItemDrag[5];
        readonly Image[,] _slotGem  = new Image[5, GameConfig.GemSlotsPerEquip];

        // ── Tas dan formasi ──
        enum Tab { Inventory, Formation }

        Tab  _tab = Tab.Inventory;
        Button[] _viewTabs, _filterTabs, _sortTabs;
        RectTransform _invPanel, _formPanel, _grid;

        readonly Text[]  _posLabel = new Text[GameConfig.HeroCount];
        readonly Text[]  _posSide  = new Text[GameConfig.HeroCount];
        readonly Text[]  _posName  = new Text[GameConfig.HeroCount];
        readonly Text[]  _posClass = new Text[GameConfig.HeroCount];
        readonly Image[] _posIcon  = new Image[GameConfig.HeroCount];
        readonly Button[] _posMaju   = new Button[GameConfig.HeroCount];
        readonly Button[] _posMundur = new Button[GameConfig.HeroCount];
        Text   _capacity;
        Image  _capacityCoin;
        Button _openAllButton;

        // Penanda peti pada tombol Buka Semua Peti: jumlah peti dan hitung mundur.
        Image  _petiLencana, _petiHitungKotak;
        Text   _petiJumlah, _petiHitung;

        // ── Baris bawah ──
        int    _sellArmed;          // uid tumpukan yang menunggu konfirmasi jual
        Image  _actFrame, _actIcon;
        Text   _actName;
        Button _actionMain, _actionSell;

        static readonly string[] FilterNames = { "Semua", "Senjata", "Pelindung", "Batu Magis", "Barang Kunci" };
        static readonly UiIcon[] FilterIcons =
        { UiIcon.Semua, UiIcon.Senjata, UiIcon.Pelindung, UiIcon.Permata, UiIcon.Kunci };
        static readonly string[] FilterInfo =
        {
            "Tampilkan semua isi Tas.",
            "Hanya senjata.",
            "Hanya Batok, Goni, Sarung Tangan, dan Tarumpah.",
            "Hanya Batu Magis untuk disematkan.",
            "Hanya Batu Segel dan Peti Harta."
        };

        static readonly string[] SortNames = { "Kelangkaan", "Jenis", "Terbaru" };
        static readonly UiIcon[] SortIcons =
        { UiIcon.Tingkat, UiIcon.UrutJenis, UiIcon.UrutBaru };
        static readonly string[] SortInfo =
        {
            "Rapikan tumpukan dan urutkan menurut kelangkaan. Tekan lagi untuk membalik urutan.",
            "Rapikan tumpukan dan urutkan menurut jenis barang. Tekan lagi untuk membalik urutan.",
            "Rapikan tumpukan dan urutkan dari barang terbaru. Tekan lagi untuk membalik urutan."
        };

        static readonly string[] HeroTabNames = { "Petarung", "Pejuang", "Pelempar" };

        static readonly string[] ViewNames = { "Tas", "Formasi" };
        static readonly UiIcon[] ViewIcons = { UiIcon.Inventaris, UiIcon.Formasi };
        // Tata letak, dalam satuan bidang rancangan 356 x 486.
        // Potret besar di kiri, keterangan di tengah, dan lima kotak
        // perlengkapan berderet satu kolom di tepi kanan kartu.
        const float CardY = 40f, CardH = 204f, Box = 38f, Portrait = 150f;
        const float PortraitH = 184f, InfoX = 170f, SlotStep = 39f;
        const float PanelY = 250f, PanelH = 196f;
        const float Icon = 28f, IconGap = 4f;
        const float Cell = 48f, CellGap = 5f;
        const int   Columns = 6;
        const float RowY = 452f;

        protected override void BuildBody()
        {
            BuildHeroCard();
            BuildInventory();
            BuildFormation();
            BuildBottomRow();
            BuildFullView();
            BuildSealView();
        }

        public override void Hide()
        {
            HideFullView();
            HideSealView();
            base.Hide();
        }

        // ============================================================
        //  Penjelasan Batu Segel GameDev (2026-12-02)
        // ============================================================
        RectTransform _sealView;

        /// <summary>
        /// Lapisan gelap seperti Gambar Penuh, tampil saat Batu Segel GameDev
        /// diklik di Tas: batunya besar dengan sinar berputar, lalu penjelasan
        /// bahwa batu ini tanda easter egg dari pembuat game.
        /// </summary>
        void BuildSealView()
        {
            Transform panel = Body.parent.parent;
            Image bg = UIKit.NewSolid(panel, "BatuGameDev", new Color(0.03f, 0.09f, 0.06f, 0.985f));
            UIKit.Stretch(bg, 5f, 5f, 5f, 5f);

            Button tutup = SceneTree.Comp<Button>(bg);
            tutup.transition = Selectable.Transition.None;
            tutup.onClick.RemoveAllListeners();
            tutup.onClick.AddListener(HideSealView);

            Text judul = UIKit.Label(bg.transform, "Judul", "-" + GameDatabase.NamaPenghargaan + "-",
                                     19, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(judul, 40f, 40f, 12f, 34f);
            Text sub = UIKit.Label(bg.transform, "Kelas", "Kenang-kenangan dari GameDev UNTAR", UITheme.FontSmall,
                                   UITheme.Good, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(sub, 20f, 20f, 46f, 18f);

            Button x = UIKit.TextButton(bg.transform, "X", UITheme.FontHeader, HideSealView);
            UIKit.TopRight(x, 4f, 3f, 30f, 26f);

            Image sinar = UIKit.NewImage(bg.transform, "Sinar", UISpriteFactory.Sinar(), new Color(0.75f, 1f, 0.8f, 0.45f));
            UIKit.Place(sinar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                        new Vector2(0f, -190f), new Vector2(300f, 300f));
            sinar.raycastTarget = false;
            SceneTree.Comp<PutarPelan>(sinar);

            Image batu = UIKit.NewImage(bg.transform, "Batu", SpriteFactory.PenghargaanGameDev(), Color.white);
            UIKit.Place(batu.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                        new Vector2(0f, -190f), new Vector2(210f, 210f));
            batu.preserveAspect = true;
            batu.raycastTarget = false;
            SceneTree.Comp<IdleBreath>(batu);

            Text cerita = UIKit.WrapLabel(bg.transform, GameDatabase.GameDevSealStory, UITheme.FontSmall, UITheme.Text,
                                          TextAnchor.UpperCenter);
            cerita.fontStyle = FontStyle.Bold;
            UIKit.Stretch(cerita, 22f, 16f, 22f, 312f);

            _sealView = bg.rectTransform;
            bg.gameObject.SetActive(false);
        }

        void ShowSealView()
        {
            if (_sealView == null) return;
            AudioManager.PlayChest();
            _sealView.SetAsLastSibling();
            _sealView.gameObject.SetActive(true);
        }

        void HideSealView()
        {
            if (_sealView != null) _sealView.gameObject.SetActive(false);
        }

        // ============================================================
        //  Kartu pahlawan
        // ============================================================
        void BuildHeroCard()
        {
            float w = BodyWidth;

            // Tab pahlawan memakai potret kelasnya masing-masing.
            _heroTabs = new Button[GameConfig.HeroCount];
            for (int i = 0; i < HeroTabNames.Length; i++)
            {
                int idx = i;
                HeroClass k = (HeroClass)TabToHero(i);
                HeroDef def = GameDatabase.Hero(k);

                Button b = UIKit.IconButton(Body, HeroTabNames[i], SpriteFactory.Portrait(k),
                                            def.Name, def.ClassName + ". " + def.Description,
                                            delegate { _heroIndex = TabToHero(idx); Refresh(); }, 4f);
                UIKit.TopLeft(b, i * 38f, 0f, 34f, 34f);
                _heroTabs[i] = b;
            }

            _capacity = UIKit.Label(Body, "", UITheme.FontSmall, UITheme.Gold,
                                    TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.TopRight(_capacity, 0f, 8f, 230f, 18f);
            _capacityCoin = UIKit.CoinBeforeText(_capacity);

            Image card = UIKit.Card(Body, "HeroCard");
            UIKit.TopLeft(card, 0f, CardY, w, CardH);

            // Potret besar di sisi kiri kartu.
            Image frame = UIKit.Slot(card.transform, "PortraitFrame");
            UIKit.TopLeft(frame, 8f, 8f, Portrait, PortraitH);
            _portrait = UIKit.NewImage(frame.transform, "Portrait", null, Color.white);
            UIKit.Stretch(_portrait, 6f, 6f, 6f, 6f);
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;
            SceneTree.Comp<IdleBreath>(_portrait);

            // Mengeklik potret membuka gambar penuh pahlawan, seperti di Taskbar Heroes.
            Button lihat = SceneTree.Comp<Button>(frame);
            lihat.targetGraphic = frame;
            lihat.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = lihat.colors;
            cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            cb.pressedColor     = new Color(0.8f, 0.8f, 0.8f, 1f);
            lihat.colors = cb;
            lihat.onClick.RemoveAllListeners();
            lihat.onClick.AddListener(delegate { AudioManager.PlayClick(); ShowFullView(); });
            HoverInfo.Attach(frame.gameObject, "Gambar Penuh", UITheme.Gold,
                             "Klik untuk melihat gambar penuh pahlawan ini.");

            // Tombol KISAH (2026-12-02): membuka Ensiklopedia pada gambar berdiri
            // pahlawan ini; klik dua kali gambarnya untuk membaca kisahnya.
            Button kisah = UIKit.TextButton(frame.transform, "KISAH", UITheme.FontTiny,
                                            delegate { App.BukaKisahPahlawan(Profile.heroes[_heroIndex].Klass); });
            UIKit.Place((RectTransform)kisah.transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                        new Vector2(0f, 0f), new Vector2(6f, 6f), new Vector2(62f, 22f));
            HoverInfo.Attach(kisah.gameObject, "Kisah Pahlawan", UITheme.Gold,
                             "Buka gambar dan kisah pahlawan ini di Ensiklopedia.");

            float infoW = w - InfoX - Box - 24f;

            _heroName = UIKit.Label(card.transform, "", UITheme.FontBody, UITheme.Text,
                                    TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_heroName, InfoX, 10f, infoW, 20f);

            // Kelas dan tingkat ditulis dua baris supaya tidak tertutup kolom slot.
            _heroLevel = UIKit.WrapLabel(card.transform, "", UITheme.FontSmall, UITheme.Gold);
            UIKit.TopLeft(_heroLevel, InfoX, 32f, infoW, 38f);

            _expTrack = UIKit.NewImage(card.transform, "ExpTrack", UISpriteFactory.BarTrack(), Color.white);
            // Bilah bergeser ke kanan memberi tempat bola Pengalaman di depannya.
            UIKit.MoveTopLeft(_expTrack, new Rect(InfoX, 74f, infoW, 8f), InfoX + 19f, 74f, infoW - 19f, 8f);
            _expBar = UIKit.ProgressBar(_expTrack.transform, UITheme.BarExp);

            Image orb = UIKit.NewImage(_expTrack.transform, "IkonPengalaman", SpriteFactory.ExpIcon(), Color.white);
            UIKit.Place(orb.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(-3f, 0f), new Vector2(16f, 16f));
            orb.preserveAspect = true;
            orb.raycastTarget = false;

            _expText = UIKit.Label(card.transform, "", UITheme.FontTiny, UITheme.TextFaint);
            UIKit.TopLeft(_expText, InfoX, 86f, infoW, 16f);

            _statText = UIKit.WrapLabel(card.transform, "", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(_statText, InfoX, 108f, infoW, 84f);

            // Lima kotak perlengkapan berderet satu kolom di tepi kanan.
            float right = w - Box - 8f;
            float[] bx = { right, right, right, right, right };
            float[] by = { 6f, 6f + SlotStep, 6f + SlotStep * 2f, 6f + SlotStep * 3f, 6f + SlotStep * 4f };

            for (int s = 0; s < 5; s++)
            {
                int slotIndex = s;

                Image box = UIKit.Slot(card.transform, "Slot" + s);
                UIKit.TopLeft(box, bx[s], by[s], Box, Box);
                _slotBox[s] = box;

                Button pick = SceneTree.Comp<Button>(box);
                pick.targetGraphic = box;
                pick.transition = Selectable.Transition.None;
                pick.onClick.AddListener(delegate { SelectEquipped(slotIndex); });

                // Perlengkapan bisa diseret dari Tas ke slot ini, dan dari slot ini kembali ke Tas.
                SceneTree.Comp<ItemDropTarget>(box).Terima = delegate (ItemDrag d) { return PasangLewatSeret(d, slotIndex); };
                _slotDrag[s] = SceneTree.Comp<ItemDrag>(box);
                _slotDrag[s].FromSlot = slotIndex;

                _slotIcon[s] = UIKit.NewImage(box.transform, "Icon", null, Color.white);
                UIKit.Stretch(_slotIcon[s], 5f, 5f, 5f, 9f);
                _slotIcon[s].preserveAspect = true;
                _slotIcon[s].raycastTarget = false;

                // Titik kecil di tepi bawah menandai slot dekorasi yang terisi.
                for (int g = 0; g < GameConfig.GemSlotsPerEquip; g++)
                {
                    Image dot = UIKit.NewImage(box.transform, "Gem" + g, null, Color.white);
                    UIKit.Place((RectTransform)dot.transform,
                                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                new Vector2((g - 0.5f) * 11f, 2f), new Vector2(9f, 9f));
                    dot.preserveAspect = true;
                    dot.raycastTarget = false;
                    _slotGem[s, g] = dot;
                }
            }
        }

        static int TabToHero(int tabIndex)
        {
            switch (tabIndex)
            {
                case 0:  return (int)HeroClass.Tanker;
                case 1:  return (int)HeroClass.Warrior;
                default: return (int)HeroClass.Thrower;
            }
        }

        static int HeroToTab(int heroIndex)
        {
            switch ((HeroClass)heroIndex)
            {
                case HeroClass.Tanker:  return 0;
                case HeroClass.Warrior: return 1;
                default:                 return 2;
            }
        }

        void SelectEquipped(int slotIndex)
        {
            _selectedUid = Profile.heroes[_heroIndex].equipped[slotIndex];
            Refresh();
        }

        // ============================================================
        //  Gambar penuh pahlawan
        // ============================================================

        /// <summary>
        /// Lapisan gelap yang menutupi seluruh jendela Pahlawan: nama pahlawan
        /// sebagai judul, kelas dan keterangannya, lalu gambar full render besar
        /// yang bernapas pelan. Ditutup dengan tombol X atau klik di mana saja.
        /// Dibuat paling akhir supaya berada di atas baris lambang menu.
        /// </summary>
        void BuildFullView()
        {
            // Proyek memakai ruang warna linear, jadi sisa 1,5% tulisan terang di
            // bawahnya masih tampak sekitar 15%: kira-kira sepekat pratinjau.
            Transform panel = Body.parent.parent;     // Body -> BodyArea -> Panel
            Image bg = UIKit.NewSolid(panel, "GambarPenuh", new Color(0.05f, 0.055f, 0.08f, 0.985f));
            UIKit.Stretch(bg, 5f, 5f, 5f, 5f);

            Button tutup = SceneTree.Comp<Button>(bg);
            tutup.transition = Selectable.Transition.None;
            tutup.onClick.RemoveAllListeners();
            tutup.onClick.AddListener(HideFullView);

            _fullTitle = UIKit.Label(bg.transform, "Judul", "", 26, Color.white,
                                     TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_fullTitle, 40f, 40f, 12f, 34f);

            _fullClass = UIKit.Label(bg.transform, "Kelas", "", UITheme.FontSmall, UITheme.Gold,
                                     TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_fullClass, 20f, 20f, 48f, 18f);

            _fullDesc = UIKit.WrapLabel(bg.transform, "", UITheme.FontSmall, UITheme.Text, TextAnchor.UpperCenter);
            _fullDesc.fontStyle = FontStyle.Bold;
            UIKit.TopStretch(_fullDesc, 22f, 22f, 70f, 62f);

            // Letaknya sama dengan tombol X jendela di bawahnya.
            Button x = UIKit.TextButton(bg.transform, "X", UITheme.FontHeader, HideFullView);
            UIKit.TopRight(x, 4f, 3f, 30f, 26f);

            _fullImage = UIKit.NewImage(bg.transform, "Gambar", null, Color.white);
            UIKit.Stretch(_fullImage, 16f, 14f, 16f, 134f);
            _fullImage.preserveAspect = true;
            _fullImage.raycastTarget = false;
            SceneTree.Comp<IdleBreath>(_fullImage);

            _fullView = bg.rectTransform;
            bg.gameObject.SetActive(false);
        }

        void ShowFullView()
        {
            HeroSave hs = Profile.heroes[_heroIndex];
            HeroDef def = GameDatabase.Hero(hs.Klass);

            _fullTitle.text   = "-" + def.Name + "-";
            _fullClass.text   = def.ClassName;
            _fullDesc.text    = def.Description;
            _fullImage.sprite = SpriteFactory.FullRender(hs.Klass);

            _fullView.SetAsLastSibling();
            _fullView.gameObject.SetActive(true);
        }

        void HideFullView()
        {
            if (_fullView != null) _fullView.gameObject.SetActive(false);
        }

        // ============================================================
        //  Tas
        // ============================================================
        void BuildInventory()
        {
            float w = BodyWidth;

            _invPanel = UIKit.NewRect(Body, "InventoryPanel");
            UIKit.TopLeft(_invPanel, 0f, PanelY, w, PanelH);

            Sprite[] filterSprites = new Sprite[FilterIcons.Length];
            for (int i = 0; i < FilterIcons.Length; i++) filterSprites[i] = SpriteFactory.Ui(FilterIcons[i]);
            _filterTabs = BuildIconTabs(_invPanel, FilterNames, filterSprites, FilterInfo,
                                        0f, 0f, Icon, IconGap, SetFilter);

            float sortX = w - 3f * Icon - 2f * IconGap;
            Sprite[] sortSprites = new Sprite[SortIcons.Length];
            for (int i = 0; i < SortIcons.Length; i++) sortSprites[i] = SpriteFactory.Ui(SortIcons[i]);
            _sortTabs = BuildIconTabs(_invPanel, SortNames, sortSprites, SortInfo,
                                      sortX, 0f, Icon, IconGap, SetSort);

            // Buka Semua Peti menjadi lambang peti di baris penyaring.
            _openAllButton = UIKit.IconButton(_invPanel, "BukaPeti", SpriteFactory.Chest(ChestType.Biasa),
                                              "Buka Semua Peti",
                                              "Buka semua Peti Harta di Tas sekaligus.",
                                              delegate { OpenAllChests(); }, 5f);
            UIKit.TopLeft(_openAllButton, sortX - Icon - 12f, 0f, Icon, Icon);

            // Penanda peti (2026-11-06): lencana merah berisi jumlah peti di sudut
            // tombol, dan hitung mundur buka otomatis tepat di atasnya.
            _petiLencana = UIKit.NewImage(_openAllButton.transform, "Lencana", UISpriteFactory.Circle(), UITheme.Bad);
            UIKit.Place(_petiLencana.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                        new Vector2(-3f, -3f), new Vector2(18f, 18f));
            _petiLencana.raycastTarget = false;
            _petiJumlah = UIKit.Label(_petiLencana.transform, "Jumlah", "", UITheme.FontTiny, Color.white,
                                      TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(_petiJumlah, 0f, 0f, 0f, 0f);

            const float HitungW = 132f;
            _petiHitungKotak = UIKit.NewImage(_invPanel, "HitungPeti", UISpriteFactory.HudStrip(), Color.white);
            UIKit.TopLeft(_petiHitungKotak, sortX - Icon - 12f + Icon * 0.5f - HitungW * 0.5f, -20f, HitungW, 17f);
            _petiHitungKotak.raycastTarget = false;
            _petiHitung = UIKit.Label(_petiHitungKotak.transform, "Tulisan", "", UITheme.FontTiny, UITheme.Gold,
                                      TextAnchor.MiddleCenter);
            UIKit.Stretch(_petiHitung, 2f, 0f, 2f, 0f);

            Image gridCard = UIKit.Card(_invPanel, "GridCard");
            UIKit.TopLeft(gridCard, 0f, Icon + 6f, w, PanelH - Icon - 6f);

            // Bidang Tas menerima barang yang dilepas di luar petak: perlengkapan
            // dari slot pahlawan dilepas, barang Tas pindah ke urutan paling akhir.
            SceneTree.Comp<ItemDropTarget>(gridCard).Terima = delegate (ItemDrag d) { return LepasDiTas(d, 0); };

            ScrollRect sr = UIKit.GridList(gridCard.transform, out _grid,
                                           new Vector2(Cell, Cell), new Vector2(CellGap, CellGap),
                                           Columns, 4);
            UIKit.Stretch((RectTransform)sr.transform, 0f, 0f, 0f, 0f);

            // Lebar isi kisi disamakan persis dengan bingkainya supaya keenam
            // kolom berada di tengah dan tidak ada kolom yang terpotong.
            _grid.sizeDelta = new Vector2(0f, _grid.sizeDelta.y);
            _grid.anchoredPosition = Vector2.zero;

            // Isi tas selalu dimulai dari kiri atas, juga ketika penyaring hanya
            // menyisakan satu barang. Sisa lebar dibagi rata ke kiri dan kanan
            // supaya keenam kolom tetap berada di tengah bingkai.
            GridLayoutGroup layout = _grid.GetComponent<GridLayoutGroup>();
            if (layout != null)
            {
                int side = Mathf.Max(4, Mathf.FloorToInt((w - (Columns * Cell + (Columns - 1) * CellGap)) * 0.5f));
                layout.padding = new RectOffset(side, side, 4, 4);
                layout.childAlignment = TextAnchor.UpperLeft;
            }
        }

        // ============================================================
        //  Formasi
        // ============================================================
        // ============================================================
        //  Formasi: tiga pahlawan berderet
        // ============================================================
        /// <summary>
        /// Barisan pahlawan digambar mendatar. Musuh datang dari kanan, jadi
        /// Posisi 1 yang paling depan berada paling kanan, sama seperti di
        /// arena. Tiap kartu punya sepasang panah: panah kanan memajukan
        /// pahlawan, panah kiri memundurkannya, dan panah yang tidak mungkin
        /// dipakai dimatikan.
        /// </summary>
        void BuildFormation()
        {
            float w = BodyWidth;

            _formPanel = UIKit.NewRect(Body, "FormationPanel");
            UIKit.TopLeft(_formPanel, 0f, PanelY, w, PanelH);

            Text catatan = UIKit.Label(_formPanel, "Catatan",
                                       "Musuh datang dari kanan. Posisi 1 paling depan.",
                                       UITheme.FontTiny, UITheme.TextFaint, TextAnchor.MiddleCenter);
            UIKit.TopLeft(catatan, 0f, 0f, w, 16f);

            const float Gap = 8f, CardTop = 18f;
            float cardW = (w - 2f * Gap) / 3f;
            float cardH = PanelH - CardTop;
            float arrowW = (cardW - 3f * 8f) * 0.5f;

            for (int slot = 0; slot < GameConfig.HeroCount; slot++)
            {
                // Kartu paling kiri berisi posisi paling belakang.
                int pos = GameConfig.HeroCount - 1 - slot;
                int p = pos;

                Image card = UIKit.Card(_formPanel, "Pos" + pos);
                UIKit.TopLeft(card, slot * (cardW + Gap), CardTop, cardW, cardH);

                _posLabel[pos] = UIKit.Label(card.transform, "", UITheme.FontSmall, UITheme.Gold,
                                             TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.TopStretch(_posLabel[pos], 2f, 2f, 4f, 18f);

                _posSide[pos] = UIKit.Label(card.transform, "Sisi", "", UITheme.FontTiny,
                                            UITheme.TextFaint, TextAnchor.MiddleCenter);
                UIKit.TopStretch(_posSide[pos], 2f, 2f, 20f, 13f);

                Image frame = UIKit.Slot(card.transform, "Frame");
                UIKit.TopLeft(frame, (cardW - 60f) * 0.5f, 34f, 60f, 68f);
                _posIcon[pos] = UIKit.NewImage(frame.transform, "Icon", null, Color.white);
                UIKit.Stretch(_posIcon[pos], 5f, 5f, 5f, 5f);
                _posIcon[pos].preserveAspect = true;
                _posIcon[pos].raycastTarget = false;

                // Nama boleh dua baris, jadi ruangnya dijaga tidak menabrak panah.
                _posName[pos] = UIKit.WrapLabel(card.transform, "", UITheme.FontTiny, UITheme.Text,
                                                TextAnchor.UpperCenter);
                UIKit.TopStretch(_posName[pos], 2f, 2f, 104f, 28f);

                _posClass[pos] = UIKit.Label(card.transform, "Kelas", "", UITheme.FontTiny,
                                             UITheme.TextDim, TextAnchor.MiddleCenter);
                UIKit.TopStretch(_posClass[pos], 2f, 2f, 132f, 14f);

                // Panah kiri memundurkan, panah kanan memajukan.
                _posMundur[pos] = UIKit.IconButton(card.transform, "Mundur",
                                                   SpriteFactory.Ui(UiIcon.PanahKiri),
                                                   "Mundur", "Tukar posisi dengan pahlawan di belakangnya.",
                                                   delegate { Swap(p, p + 1); }, 6f);
                UIKit.TopLeft(_posMundur[pos], 8f, cardH - 28f, arrowW, 26f);

                _posMaju[pos] = UIKit.IconButton(card.transform, "Maju",
                                                 SpriteFactory.Ui(UiIcon.PanahKanan),
                                                 "Maju", "Tukar posisi dengan pahlawan di depannya.",
                                                 delegate { Swap(p, p - 1); }, 6f);
                UIKit.TopLeft(_posMaju[pos], cardW - 8f - arrowW, cardH - 28f, arrowW, 26f);
            }
        }

        void RefreshFormation()
        {
            for (int pos = 0; pos < GameConfig.HeroCount; pos++)
            {
                int heroIndex = Profile.HeroAtPosition(pos);
                HeroSave hs   = Profile.heroes[heroIndex];
                HeroDef def   = GameDatabase.Hero(hs.Klass);

                _posLabel[pos].text = "POSISI " + (pos + 1);
                _posSide[pos].text  = pos == 0 ? "paling depan"
                                    : pos == GameConfig.HeroCount - 1 ? "paling belakang" : "";
                _posIcon[pos].sprite = SpriteFactory.Portrait(hs.Klass);
                _posName[pos].text   = def.Name;
                _posClass[pos].text  = def.ClassName + " Tk " + hs.Level;

                // Pahlawan terdepan tidak bisa maju, yang paling belakang tidak
                // bisa mundur.
                SetArrow(_posMaju[pos], pos > 0);
                SetArrow(_posMundur[pos], pos < GameConfig.HeroCount - 1);

                HoverInfo.Attach(_posIcon[pos].gameObject, def.Name, UITheme.Gold, def.Description);
            }
        }

        static void SetArrow(Button b, bool bisa)
        {
            if (b == null) return;
            b.interactable = bisa;

            Image glyph = UIKit.Glyph(b);
            if (glyph != null)
                glyph.color = bisa ? Color.white : new Color(1f, 1f, 1f, 0.25f);
        }

        void Swap(int a, int b)
        {
            Profile.SwapFormation(a, b);
            App.SaveNow();

            // Barisan di arena langsung ikut berubah, tidak menunggu tahap berikutnya.
            if (App.Battle != null) App.Battle.ApplyFormation();

            App.Toast("Formasi berubah. Pahlawan langsung pindah posisi.", UITheme.Good);
            Refresh();
        }

        // ============================================================
        //  Baris bawah: tab Tas/Formasi dan aksi barang terpilih
        // ============================================================
        void BuildBottomRow()
        {
            float w = BodyWidth;

            _viewTabs = new Button[ViewNames.Length];
            string[] viewInfo =
            {
                "Semua barang yang dimiliki.",
                "Urutan barisan ketiga pahlawan di arena."
            };
            for (int i = 0; i < ViewNames.Length; i++)
            {
                int idx = i;
                Button b = UIKit.IconButton(Body, ViewNames[i], SpriteFactory.Ui(ViewIcons[i]),
                                            ViewNames[i], viewInfo[i],
                                            delegate { _tab = (Tab)idx; Refresh(); }, 6f);
                UIKit.TopLeft(b, i * 36f, RowY, 32f, 32f);
                _viewTabs[i] = b;
            }

            _actFrame = UIKit.Slot(Body, "ActionFrame");
            UIKit.TopLeft(_actFrame, 76f, RowY + 2f, 28f, 28f);
            _actIcon = UIKit.NewImage(_actFrame.transform, "Icon", null, Color.white);
            UIKit.Stretch(_actIcon, 3f, 3f, 3f, 3f);
            _actIcon.preserveAspect = true;
            _actIcon.raycastTarget = false;

            _actName = UIKit.WrapLabel(Body, "", UITheme.FontSmall, UITheme.TextDim, TextAnchor.MiddleLeft);
            UIKit.TopLeft(_actName, 110f, RowY, w - 110f - 170f, 32f);
            _actName.resizeTextMinSize = 8;
            _actName.resizeTextMaxSize = UITheme.FontSmall;

            _actionMain = UIKit.TextButton(Body, "PASANG", UITheme.FontSmall,
                                           delegate { DoMainAction(); }, true);
            UIKit.TopLeft(_actionMain, w - 166f, RowY + 2f, 76f, 28f);

            _actionSell = UIKit.TextButton(Body, "JUAL", UITheme.FontSmall,
                                           delegate { SellSelected(); });
            UIKit.TopLeft(_actionSell, w - 86f, RowY + 2f, 86f, 28f);
        }

        // ============================================================
        //  Pembaruan
        // ============================================================
        public override void Refresh()
        {
            ApplyIconTabState(_heroTabs, HeroToTab(_heroIndex));
            ApplyIconTabState(_viewTabs, (int)_tab);

            _invPanel.gameObject.SetActive(_tab == Tab.Inventory);
            _formPanel.gameObject.SetActive(_tab == Tab.Formation);

            RefreshHeroCard();
            RefreshSlots();
            RefreshCapacity();

            if (_tab == Tab.Inventory) RefreshInventory();
            else                       RefreshFormation();

            RefreshActionRow();
        }

        void RefreshHeroCard()
        {
            HeroSave hs = Profile.heroes[_heroIndex];
            HeroDef def = GameDatabase.Hero(hs.Klass);

            _portrait.sprite = SpriteFactory.FullRender(hs.Klass);
            _heroName.text   = def.Name;
            _heroLevel.text  = def.ClassName + "\nTingkat " + hs.Level + " / " + GameConfig.MaxHeroLevel;

            float cum  = GameConfig.CumulativeExp(hs.Level);
            float need = GameConfig.ExpToNextLevel(hs.Level);
            _expBar.fillAmount = need <= 0f ? 1f : Mathf.Clamp01((hs.exp - cum) / need);

            // Kata "Pengalaman" cukup muncul pada keterangan saat disorot,
            // supaya barisnya tidak melebar sampai tertutup kolom slot.
            _expText.text = hs.Level >= GameConfig.MaxHeroLevel
                          ? "Tingkat tertinggi"
                          : UIKit.FormatNumber((long)(hs.exp - cum)) + " / " +
                            UIKit.FormatNumber((long)need);

            StatBlock st = Profile.ComputeStats(_heroIndex);
            _statText.text = "Nyawa " + Mathf.RoundToInt(st.MaxHp)
                           + "\nSerangan " + Mathf.RoundToInt(st.Attack)
                           + "\nPertahanan " + Mathf.RoundToInt(st.Armor);

            HoverInfo.Attach(_expTrack.gameObject, "Pengalaman", UITheme.Info,
                hs.Level >= GameConfig.MaxHeroLevel
                    ? "Sudah di tingkat tertinggi."
                    : UIKit.FormatNumber((long)(hs.exp - cum)) + " / " +
                      UIKit.FormatNumber((long)need) + " untuk naik tingkat.");
        }

        void RefreshSlots()
        {
            HeroSave hs = Profile.heroes[_heroIndex];
            HeroClass k = hs.Klass;

            for (int s = 0; s < 5; s++)
            {
                EquipSlot slot = (EquipSlot)s;
                ItemInstance it = Profile.FindItem(hs.equipped[s]);

                // Hanya bingkai kelangkaan dan ikon; tidak ada tulisan sama sekali.
                _slotBox[s].sprite = it != null ? UISpriteFactory.RarityFrame(it.Tier)
                                                : UISpriteFactory.Slot();
                _slotBox[s].type   = Image.Type.Sliced;
                _slotBox[s].color  = it != null && it.uid == _selectedUid
                                   ? new Color(1.35f, 1.35f, 1.35f, 1f) : Color.white;

                _slotIcon[s].sprite = it != null ? UIKit.IconSprite(it) : SpriteFactory.EquipIcon(slot, k);
                _slotIcon[s].color  = it != null ? Color.white : new Color(1f, 1f, 1f, 0.20f);
                if (UIKit.TileSprite(it) != null) UIKit.SetIconInset(_slotIcon[s], 2f, 2f, 2f, 2f);
                else                              UIKit.SetIconInset(_slotIcon[s], 5f, 5f, 5f, 9f);

                _slotDrag[s].Uid  = it != null ? it.uid : 0;
                _slotDrag[s].Item = it;

                if (it == null)
                    HoverInfo.Attach(_slotBox[s].gameObject, GameDatabase.EquipName(slot, k),
                                     UITheme.TextDim,
                                     "Masih kosong. Pilih perlengkapan dari Tas, lalu tekan PASANG.");
                else
                    HoverInfo.Attach(_slotBox[s].gameObject, it.DisplayName(), it.TierColor(),
                                     it.Tooltip());

                for (int g = 0; g < GameConfig.GemSlotsPerEquip; g++)
                {
                    bool filled = it != null && g < it.sockets.Length &&
                                  it.sockets[g] != null && it.sockets[g].filled;
                    _slotGem[s, g].sprite = filled ? SpriteFactory.Gem(it.sockets[g].Type) : null;
                    _slotGem[s, g].color  = filled ? Color.white : new Color(1f, 1f, 1f, 0f);
                }
            }
        }

        void RefreshCapacity()
        {
            bool full = Profile.InventoryFull;
            _capacity.text  = "Emas " + UIKit.FormatGold(Profile.gold) + "   " +
                              Profile.inventory.Count + "/" + GameConfig.InventoryCapacity +
                              (full ? " PENUH" : "");
            _capacity.color = full ? UITheme.Bad : UITheme.Gold;
            UIKit.FollowText(_capacityCoin, _capacity);
        }

        // ── Tas ─────────────────────────────────────────────────────
        void SetFilter(int f) { Profile.settings.invFilter = f; App.SaveNow(); Refresh(); }

        void SetSort(int s)
        {
            if (Profile.settings.invSort == s)
                Profile.settings.invSortAscending = !Profile.settings.invSortAscending;
            else
            {
                Profile.settings.invSort = s;
                Profile.settings.invSortAscending = false;
            }

            // Pengurutan sekaligus merapikan tumpukan barang yang sama dan
            // memindahkan isi tas secara permanen (bagian Inventory, Tabel 3.27).
            Profile.SortInventory();
            if (Profile.FindItem(_selectedUid) == null) _selectedUid = 0;

            App.SaveNow();
            Refresh();
        }
        // Catatan: dari urutan seretan (SortManual), menekan tombol urutkan mana
        // pun kembali mengurutkan menurut tombol itu, mulai dari arah menurun.

        bool PassesFilter(ItemInstance it)
        {
            switch (Profile.settings.invFilter)
            {
                case 1: return it.Kind == ItemKind.Equipment && it.Slot == EquipSlot.Senjata;
                case 2: return it.Kind == ItemKind.Equipment && it.Slot != EquipSlot.Senjata;
                case 3: return it.Kind == ItemKind.Gem;
                case 4: return it.Kind == ItemKind.BatuSegel || it.Kind == ItemKind.PetiHarta;
                default: return true;
            }
        }

        /// <summary>
        /// Isi tas yang terlihat. Barang yang sedang terpasang pada pahlawan
        /// sengaja tidak ikut ditampilkan.
        /// </summary>
        List<ItemInstance> VisibleItems()
        {
            List<ItemInstance> list = new List<ItemInstance>();
            for (int i = 0; i < Profile.inventory.Count; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (Profile.IsEquipped(it.uid)) continue;
                if (PassesFilter(it)) list.Add(it);
            }

            int mode = Profile.settings.invSort;
            bool asc = Profile.settings.invSortAscending;

            // Urutan hasil seretan pemain ditampilkan apa adanya.
            if (mode == PlayerProfile.SortManual) return list;

            list.Sort(delegate (ItemInstance a, ItemInstance b)
            {
                return PlayerProfile.CompareForSort(a, b, mode, asc);
            });
            return list;
        }

        void RefreshInventory()
        {
            ApplyIconTabState(_filterTabs, Profile.settings.invFilter);
            ApplyIconTabState(_sortTabs, Profile.settings.invSort);

            RefreshPeti();

            UIKit.ClearChildren(_grid);
            List<ItemInstance> items = VisibleItems();

            for (int i = 0; i < items.Count; i++)
            {
                ItemInstance it = items[i];
                int uid = it.uid;

                Image icon;
                Image cell = UIKit.ItemSlot(_grid, it, out icon);
                if (uid == _selectedUid) cell.color = new Color(1.5f, 1.5f, 1.5f, 1f);

                Button b = SceneTree.Comp<Button>(cell);
                b.targetGraphic = cell;
                bool permanen = it.Permanen;
                b.onClick.AddListener(delegate
                {
                    _selectedUid = uid;
                    Refresh();
                    // Batu Segel GameDev menampilkan penjelasan easter egg hanya
                    // setelah Mr Rius dikalahkan; sebelum itu seperti Batu Segel biasa.
                    if (permanen && Profile.mrRiusKalah) ShowSealView();
                });

                HoverInfo.Attach(cell.gameObject, it.DisplayName(), it.TierColor(), it.Tooltip(Profile.mrRiusKalah));

                ItemDrag drag = cell.gameObject.AddComponent<ItemDrag>();
                drag.Uid  = uid;
                drag.Item = it;
                cell.gameObject.AddComponent<ItemDropTarget>().Terima = delegate (ItemDrag d) { return LepasDiTas(d, uid); };
            }

            // Sisa kapasitas digambar sebagai kotak kosong agar terlihat jelas.
            if (Profile.settings.invFilter == 0)
            {
                int empty = Mathf.Max(0, GameConfig.InventoryCapacity - Profile.inventory.Count);
                for (int i = 0; i < empty; i++)
                {
                    Image cell = UIKit.Slot(_grid, "Empty" + i);
                    cell.raycastTarget = false;
                    cell.color = new Color(1f, 1f, 1f, 0.4f);
                }
            }
        }

        /// <summary>
        /// Penanda peti: tombol Buka Semua Peti menyala selama ada peti, lencana
        /// menunjukkan jumlahnya, dan tulisan di atasnya menghitung mundur sampai
        /// peti berikutnya terbuka sendiri. Dipanggil juga dari GameApp setiap
        /// seperempat detik selama jendela ini terbuka.
        /// </summary>
        public void RefreshPeti()
        {
            if (_openAllButton == null) return;
            int chests = Profile.CountChests();

            UIKit.SetIconActive(_openAllButton, chests > 0);
            Image glyph = UIKit.Glyph(_openAllButton);
            if (glyph != null && chests == 0) glyph.color = new Color(1f, 1f, 1f, 0.3f);
            UIKit.SetIconInfo(_openAllButton, "Buka Semua Peti",
                              chests > 0 ? "Buka " + chests + " Peti Harta di Tas sekaligus. Peti yang tidak " +
                                           "dibuka terbuka sendiri " + Mathf.RoundToInt(GameApp.PetiOtomatisDetik) +
                                           " detik setelah didapat."
                                         : "Tidak ada Peti Harta di Tas.");

            _petiLencana.gameObject.SetActive(chests > 0);
            _petiJumlah.text = chests > 99 ? "99+" : chests.ToString();

            float sisa = App.PetiOtomatisSisa;
            bool hitung = chests > 0 && sisa >= 0f;
            _petiHitungKotak.gameObject.SetActive(hitung && _tab == Tab.Inventory);
            if (hitung) _petiHitung.text = "Buka otomatis " + Mathf.Max(1, Mathf.CeilToInt(sisa)) + " dtk";
        }

        // ── Seret barang ────────────────────────────────────────────
        /// <summary>
        /// Barang dilepas di Tas: di atas petak targetUid, atau di bidang kosong
        /// bila targetUid 0. Perlengkapan dari slot pahlawan dilepas; barang Tas
        /// pindah ke tempat itu, dan Tas memakai urutan buatan pemain sampai
        /// tombol urutkan ditekan lagi.
        /// </summary>
        bool LepasDiTas(ItemDrag d, int targetUid)
        {
            ItemInstance it = Profile.FindItem(d.Uid);
            if (it == null) return false;

            if (d.FromSlot >= 0)
            {
                if (!Profile.IsEquipped(it.uid)) return false;
                _selectedUid = it.uid;
                DoMainAction();
                return true;
            }

            if (targetUid == d.Uid) return false;
            PindahUrutan(d.Uid, targetUid);
            return true;
        }

        void PindahUrutan(int uid, int targetUid)
        {
            // Urutan yang sedang terlihat dijadikan urutan tetap lebih dulu,
            // supaya barang lain tidak ikut berpindah tempat.
            if (Profile.settings.invSort != PlayerProfile.SortManual)
            {
                Profile.SortInventory();
                Profile.settings.invSort = PlayerProfile.SortManual;
            }

            List<ItemInstance> inv = Profile.inventory;
            int from = inv.FindIndex(delegate (ItemInstance x) { return x.uid == uid; });
            if (from < 0) return;
            ItemInstance item = inv[from];
            inv.RemoveAt(from);

            int to = targetUid == 0 ? inv.Count : inv.FindIndex(delegate (ItemInstance x) { return x.uid == targetUid; });
            if (to < 0) to = inv.Count;
            // Diseret ke belakang: barang ditaruh sesudah petak tujuan.
            if (targetUid != 0 && to >= from) to++;
            inv.Insert(Mathf.Clamp(to, 0, inv.Count), item);

            _selectedUid = uid;
            App.SaveNow();
            Refresh();
        }

        /// <summary>Perlengkapan dari Tas dilepas di slot pahlawan: dipasang seperti tombol PASANG.</summary>
        bool PasangLewatSeret(ItemDrag d, int slotIndex)
        {
            if (d.FromSlot >= 0) return false;
            ItemInstance it = Profile.FindItem(d.Uid);
            if (it == null) return false;

            HeroClass k = Profile.heroes[_heroIndex].Klass;
            string tolak = null;
            if (it.Kind != ItemKind.Equipment)      tolak = it.DisplayName() + " tidak bisa dipasang pada pahlawan.";
            else if ((int)it.Slot != slotIndex)     tolak = it.DisplayName() + " bukan untuk slot " +
                                                            GameDatabase.EquipName((EquipSlot)slotIndex, k) + ".";
            else if (!it.UsableBy(k))               tolak = it.DisplayName() + " tidak bisa dipakai " +
                                                            GameDatabase.Hero(k).Name + ".";
            if (tolak != null)
            {
                App.Toast(tolak, UITheme.Bad);
                return false;
            }

            _selectedUid = it.uid;
            DoMainAction();
            return true;
        }

        // ── Baris bawah ─────────────────────────────────────────────
        void RefreshActionRow()
        {
            ItemInstance it = Profile.FindItem(_selectedUid);

            if (it == null)
            {
                _actFrame.sprite = UISpriteFactory.Slot();
                _actIcon.color   = new Color(1f, 1f, 1f, 0f);
                _actName.text    = "Pilih barang";
                _actName.color   = UITheme.TextFaint;
                _actionMain.gameObject.SetActive(false);
                _actionSell.gameObject.SetActive(false);
                return;
            }

            _actFrame.sprite = UISpriteFactory.RarityFrame(it.Tier);
            _actFrame.type   = Image.Type.Sliced;
            _actIcon.sprite  = UIKit.IconSprite(it);
            _actIcon.color   = Color.white;
            float inset = UIKit.IconInset(it, 3f);
            UIKit.SetIconInset(_actIcon, inset, inset, inset, inset);

            int jumlah = Profile.CountOf(it.uid);
            _actName.text  = jumlah > 1 ? it.DisplayName() + "  x" + jumlah : it.DisplayName();
            // Uji alfa: nama Penghargaan GameDev UNTAR panjang, jadi tulisannya diperkecil agar muat.
            _actName.resizeTextForBestFit = it.Penghargaan;
            _actName.color = it.TierColor();

            // Konfirmasi jual berlaku untuk satu tumpukan saja.
            if (_sellArmed != 0 && _sellArmed != it.uid) _sellArmed = 0;
            HoverInfo.Attach(_actFrame.gameObject, it.DisplayName(), it.TierColor(), it.Tooltip(Profile.mrRiusKalah));

            bool isChest    = it.Kind == ItemKind.PetiHarta;
            bool isEquip    = it.Kind == ItemKind.Equipment;
            bool isEquipped = Profile.IsEquipped(it.uid);
            HeroClass k     = Profile.heroes[_heroIndex].Klass;

            if (it.Permanen)
            {
                // Tombol LIHAT baru ada setelah Mr Rius dikalahkan.
                _actionMain.gameObject.SetActive(Profile.mrRiusKalah);
                UIKit.SetButtonCaption(_actionMain, "LIHAT");
            }
            else if (isChest)
            {
                _actionMain.gameObject.SetActive(true);
                UIKit.SetButtonCaption(_actionMain, "BUKA");
            }
            else if (isEquip && isEquipped)
            {
                _actionMain.gameObject.SetActive(true);
                UIKit.SetButtonCaption(_actionMain, "LEPAS");
            }
            else if (isEquip && it.UsableBy(k))
            {
                _actionMain.gameObject.SetActive(true);
                UIKit.SetButtonCaption(_actionMain, "PASANG");
            }
            else
            {
                _actionMain.gameObject.SetActive(false);
            }

            _actionSell.gameObject.SetActive(!isChest && !isEquipped && !it.Permanen);
            if (_sellArmed == it.uid)
            {
                UIKit.SetButtonCaption(_actionSell, "YAKIN?");
                UIKit.SetButtonStyle(_actionSell, UISpriteFactory.ButtonActive(), UITheme.Bad);
            }
            else
            {
                UIKit.SetButtonStyle(_actionSell, UISpriteFactory.Button(), UITheme.Text);
                UIKit.SetButtonCaption(_actionSell,
                    "JUAL " + UIKit.FormatNumber(it.SellValue() * jumlah));
            }
        }

        void DoMainAction()
        {
            ItemInstance it = Profile.FindItem(_selectedUid);
            if (it == null) return;

            if (it.Permanen) { if (Profile.mrRiusKalah) ShowSealView(); return; }
            if (it.Kind == ItemKind.PetiHarta) { OpenChest(it); return; }
            if (it.Kind != ItemKind.Equipment) return;

            HeroSave hs = Profile.heroes[_heroIndex];

            if (Profile.IsEquipped(it.uid))
            {
                for (int h = 0; h < Profile.heroes.Length; h++)
                    for (int s = 0; s < Profile.heroes[h].equipped.Length; s++)
                        if (Profile.heroes[h].equipped[s] == it.uid) Profile.heroes[h].equipped[s] = 0;

                // Barang yang dilepas menumpuk kembali bila ada tumpukan sama.
                Profile.MergeBack(it.uid);
                if (Profile.FindItem(_selectedUid) == null) _selectedUid = 0;

                App.OnLoadoutChanged();
                App.Toast(it.DisplayName() + " dilepas.", UITheme.TextDim);
            }
            else if (it.UsableBy(hs.Klass))
            {
                // Yang dipakai pahlawan selalu satu barang; sisa tumpukannya
                // tetap berada di tas.
                int dipakai = Profile.TakeOne(it.uid);
                hs.equipped[(int)it.Slot] = dipakai;
                _selectedUid = dipakai;

                App.OnLoadoutChanged();
                App.Toast(it.DisplayName() + " dipasang pada " +
                          GameDatabase.Hero(hs.Klass).Name + ".", UITheme.Good);
            }
            Refresh();
        }

        void OpenChest(ItemInstance chest)
        {
            ChestType type = chest.Chest;
            Profile.RemoveOne(chest.uid);
            _selectedUid = 0;

            ItemInstance reward = LootSystem.OpenChest(type, Profile.currentDungeon);
            if (Profile.AddItem(reward))
            {
                _selectedUid = reward.uid;
                App.Toast(chest.DisplayName() + " dibuka: " + reward.DisplayName(), UITheme.Good);
                AudioManager.PlayChest();
            }
            else
            {
                App.Toast("Tas penuh, hadiah hilang.", UITheme.Bad);
            }

            App.SaveNow();
            Refresh();
        }

        /// <summary>
        /// Membuka seluruh Peti Harta yang ada di tas sekaligus. Setiap peti
        /// dibuka satu per satu, termasuk isi tumpukan peti dari simpanan lama,
        /// lalu tas dirapikan dan diurutkan sehingga hadiah yang sama langsung
        /// tergabung dalam tumpukan berisi paling banyak lima.
        /// </summary>
        void OpenAllChests()
        {
            int opened = 0, lost = 0;

            for (int i = Profile.inventory.Count - 1; i >= 0; i--)
            {
                if (i >= Profile.inventory.Count) continue;
                ItemInstance it = Profile.inventory[i];
                if (it.Kind != ItemKind.PetiHarta) continue;

                ChestType type = it.Chest;
                int isi = Mathf.Max(1, it.count);
                Profile.RemoveItem(it.uid);

                for (int n = 0; n < isi; n++)
                {
                    ItemInstance reward = LootSystem.OpenChest(type, Profile.currentDungeon);
                    if (!Profile.AddItem(reward)) lost++;
                    opened++;
                }
            }

            if (opened > 0) Profile.SortInventory();
            _selectedUid = 0;

            if (opened == 0)
                App.Toast("Tidak ada Peti Harta di Tas.", UITheme.TextDim);
            else if (lost > 0)
                App.Toast(opened + " Peti Harta dibuka, " + lost +
                          " hadiah hilang karena Tas penuh.", UITheme.Bad);
            else
                App.Toast(opened + " Peti Harta dibuka.", UITheme.Good);

            if (opened > 0) AudioManager.PlayChest();
            App.SaveNow();
            Refresh();
        }

        void SellSelected()
        {
            ItemInstance it = Profile.FindItem(_selectedUid);
            if (it == null || it.Kind == ItemKind.PetiHarta) return;
            if (it.Permanen)
            {
                App.Toast(it.DisplayName() + " tidak bisa dijual.", UITheme.Bad);
                return;
            }
            if (Profile.IsEquipped(it.uid))
            {
                App.Toast("Lepas dulu barang dari pahlawan.", UITheme.Bad);
                return;
            }

            int jumlah = Profile.CountOf(it.uid);

            // Tumpukan berisi lebih dari satu dijual sekaligus, jadi perlu
            // ditekan dua kali supaya tidak terjual karena salah klik.
            if (jumlah > 1 && _sellArmed != it.uid)
            {
                _sellArmed = it.uid;
                UIKit.SetButtonCaption(_actionSell, "YAKIN?");
                UIKit.SetButtonStyle(_actionSell, UISpriteFactory.ButtonActive(), UITheme.Bad);
                App.Toast(jumlah + " barang akan dijual sekaligus. Tekan sekali lagi.", UITheme.Bad);
                return;
            }

            _sellArmed = 0;
            int value = it.SellValue() * jumlah;
            Profile.gold += value;
            Profile.RemoveItem(it.uid);
            _selectedUid = 0;

            App.Toast(jumlah + " barang dijual seharga " + UIKit.FormatNumber(value) + " Emas.",
                      UITheme.Good);
            AudioManager.PlayCoin();
            App.SaveNow();
            Refresh();
        }
    }
}
