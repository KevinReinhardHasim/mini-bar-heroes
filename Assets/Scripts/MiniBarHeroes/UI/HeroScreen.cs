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
        readonly Image[]  _slotBox  = new Image[5];
        readonly Image[]  _slotIcon = new Image[5];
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
        Button _openAllButton;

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
            "Menampilkan seluruh isi tas.",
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
            "Merapikan tumpukan dan mengurutkan menurut tingkat kelangkaan. Tekan lagi untuk membalik urutan.",
            "Merapikan tumpukan dan mengurutkan menurut jenis barang. Tekan lagi untuk membalik urutan.",
            "Merapikan tumpukan dan mengurutkan menurut barang yang paling baru didapat. Tekan lagi untuk membalik urutan."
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

            Image card = UIKit.Card(Body, "HeroCard");
            UIKit.TopLeft(card, 0f, CardY, w, CardH);

            // Potret besar di sisi kiri kartu.
            Image frame = UIKit.Slot(card.transform, "PortraitFrame");
            UIKit.TopLeft(frame, 8f, 8f, Portrait, PortraitH);
            _portrait = UIKit.NewImage(frame.transform, "Portrait", null, Color.white);
            UIKit.Stretch(_portrait, 6f, 6f, 6f, 6f);
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;

            float infoW = w - InfoX - Box - 24f;

            _heroName = UIKit.Label(card.transform, "", UITheme.FontBody, UITheme.Text,
                                    TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_heroName, InfoX, 10f, infoW, 20f);

            // Kelas dan tingkat ditulis dua baris supaya tidak tertutup kolom slot.
            _heroLevel = UIKit.WrapLabel(card.transform, "", UITheme.FontSmall, UITheme.Gold);
            UIKit.TopLeft(_heroLevel, InfoX, 32f, infoW, 38f);

            _expTrack = UIKit.NewImage(card.transform, "ExpTrack", UISpriteFactory.BarTrack(), Color.white);
            UIKit.TopLeft(_expTrack, InfoX, 74f, infoW, 8f);
            _expBar = UIKit.ProgressBar(_expTrack.transform, UITheme.BarExp);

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
                                              "Membuka seluruh Peti Harta di dalam tas sekaligus.",
                                              delegate { OpenAllChests(); }, 5f);
            UIKit.TopLeft(_openAllButton, sortX - Icon - 12f, 0f, Icon, Icon);

            Image gridCard = UIKit.Card(_invPanel, "GridCard");
            UIKit.TopLeft(gridCard, 0f, Icon + 6f, w, PanelH - Icon - 6f);

            ScrollRect sr = UIKit.GridList(gridCard.transform, out _grid,
                                           new Vector2(Cell, Cell), new Vector2(CellGap, CellGap),
                                           Columns, 4);
            UIKit.Stretch((RectTransform)sr.transform, 0f, 0f, 0f, 0f);

            // Lebar isi kisi disamakan persis dengan bingkainya supaya keenam
            // kolom berada di tengah dan tidak ada kolom yang terpotong.
            _grid.sizeDelta = new Vector2(0f, _grid.sizeDelta.y);
            _grid.anchoredPosition = Vector2.zero;

            GridLayoutGroup layout = _grid.GetComponent<GridLayoutGroup>();
            if (layout != null) layout.childAlignment = TextAnchor.UpperCenter;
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

            App.Toast("Formasi diperbarui. Pahlawan langsung berpindah posisi.", UITheme.Good);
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
                "Seluruh barang yang dimiliki, ditampilkan sebagai kisi lambang.",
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

            _portrait.sprite = SpriteFactory.Hero(hs.Klass);
            _heroName.text   = def.Name;
            _heroLevel.text  = def.ClassName + "\nTingkat " + hs.Level + " / " + GameConfig.MaxHeroLevel;

            float cum  = GameConfig.CumulativeExp(hs.Level);
            float need = GameConfig.ExpToNextLevel(hs.Level);
            _expBar.fillAmount = need <= 0f ? 1f : Mathf.Clamp01((hs.exp - cum) / need);

            // Kata "Pengalaman" cukup muncul pada keterangan saat disorot,
            // supaya barisnya tidak melebar sampai tertutup kolom slot.
            _expText.text = hs.Level >= GameConfig.MaxHeroLevel
                          ? "Tingkat maksimum"
                          : UIKit.FormatNumber((long)(hs.exp - cum)) + " / " +
                            UIKit.FormatNumber((long)need);

            StatBlock st = Profile.ComputeStats(_heroIndex);
            _statText.text = "Nyawa " + Mathf.RoundToInt(st.MaxHp)
                           + "\nSerangan " + Mathf.RoundToInt(st.Attack)
                           + "\nPertahanan " + Mathf.RoundToInt(st.Armor);

            HoverInfo.Attach(_expTrack.gameObject, "Pengalaman", UITheme.Info,
                hs.Level >= GameConfig.MaxHeroLevel
                    ? "Tingkat maksimum sudah tercapai."
                    : UIKit.FormatNumber((long)(hs.exp - cum)) + " / " +
                      UIKit.FormatNumber((long)need) + " menuju tingkat berikutnya.");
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

                if (it == null)
                    HoverInfo.Attach(_slotBox[s].gameObject, GameDatabase.EquipName(slot, k),
                                     UITheme.TextDim,
                                     "Slot masih kosong. Pilih perlengkapan dari Tas lalu tekan PASANG.");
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
            _capacity.text  = "Emas " + UIKit.FormatNumber(Profile.gold) + "   " +
                              Profile.inventory.Count + "/" + GameConfig.InventoryCapacity +
                              (full ? " PENUH" : "");
            _capacity.color = full ? UITheme.Bad : UITheme.Gold;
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

            int chests = Profile.CountChests();

            Image chestGlyph = UIKit.Glyph(_openAllButton);
            if (chestGlyph != null)
                chestGlyph.color = chests > 0 ? Color.white : new Color(1f, 1f, 1f, 0.3f);
            UIKit.SetIconInfo(_openAllButton, "Buka Semua Peti",
                              chests > 0 ? "Membuka " + chests + " Peti Harta di dalam tas sekaligus."
                                         : "Tidak ada Peti Harta di dalam tas.");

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
                b.onClick.AddListener(delegate { _selectedUid = uid; Refresh(); });

                HoverInfo.Attach(cell.gameObject, it.DisplayName(), it.TierColor(), it.Tooltip());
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
            _actName.color = it.TierColor();

            // Konfirmasi jual berlaku untuk satu tumpukan saja.
            if (_sellArmed != 0 && _sellArmed != it.uid) _sellArmed = 0;
            HoverInfo.Attach(_actFrame.gameObject, it.DisplayName(), it.TierColor(), it.Tooltip());

            bool isChest    = it.Kind == ItemKind.PetiHarta;
            bool isEquip    = it.Kind == ItemKind.Equipment;
            bool isEquipped = Profile.IsEquipped(it.uid);
            HeroClass k     = Profile.heroes[_heroIndex].Klass;

            if (isChest)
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

            _actionSell.gameObject.SetActive(!isChest && !isEquipped);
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
            if (Profile.IsEquipped(it.uid))
            {
                App.Toast("Lepas barang dari pahlawan terlebih dahulu.", UITheme.Bad);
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
