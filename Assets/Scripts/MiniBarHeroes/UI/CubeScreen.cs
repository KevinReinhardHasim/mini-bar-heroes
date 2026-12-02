using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela Kubus pada jendela menu tegak, disusun sesuai rancangan yang
    /// disetujui: pemilih mode berbentuk dropdown berikon di atas, baris
    /// penyaring kelangkaan dan jenis barang, papan kendali mode, daftar barang
    /// yang dapat digulir, lalu kotak keterangan mode di paling bawah.
    ///
    /// Empat operasi tersedia sesuai dokumen: Penggabungan, Peleburan,
    /// Penyematan, dan Pelepasan. Peleburan juga menyediakan penjualan massal
    /// menurut tingkat kelangkaan dengan konfirmasi sekali tekan lagi.
    /// </summary>
    public class CubeScreen : UIScreen
    {
        enum Mode { Synthesis, Alchemy, Decoration, Removal }

        Mode _mode = Mode.Synthesis;

        // Pemilih mode berbentuk dropdown
        Button _modeButton;
        Image  _modeIcon;
        Text   _modeCaption;
        RectTransform _modeList;
        Button[] _modeItems;
        bool _listOpen;

        Text _modeInfo, _goldText;
        Image _goldCoin;

        // Penyaring daftar
        int _rarityFilter = -1;              // -1 = semua kelangkaan
        int _kindFilter;                     // 0 = semua jenis
        Button[] _rarityButtons, _kindButtons;

        RectTransform _topContent, _listContent;

        readonly List<int> _selected = new List<int>();
        int _decorEquipUid;
        int _decorGemUid;

        // Penjualan massal
        readonly bool[] _sellTier = new bool[5];
        int _sellArmed;                      // 0 = belum, 1 = tercentang, 2 = semua

        // Pesan Kubus ditulis di papan kendali, dekat tombol yang ditekan,
        // bukan di pesan singkat sisi kiri layar yang jauh dari tombolnya.
        string _note;
        Color  _noteColor;
        float  _noteUntil;
        bool   _refreshing;
        const float NoteSeconds = 5f;

        static readonly string[] KindNames =
        { "Semua Jenis", "Senjata", "Pelindung", "Batu Magis", "Barang Kunci" };

        static readonly UiIcon[] KindIcons =
        { UiIcon.Semua, UiIcon.Senjata, UiIcon.Pelindung, UiIcon.Permata, UiIcon.Kunci };

        static readonly string[] KindInfo =
        {
            "Tampilkan semua jenis barang.",
            "Hanya senjata.",
            "Hanya Batok, Goni, Sarung Tangan, dan Tarumpah.",
            "Hanya Batu Magis.",
            "Hanya Batu Segel dan Peti Harta."
        };

        static readonly string[] RarityFilterNames =
        { "Semua", "Umum", "Langka", "Unik", "Mistis", "Legenda" };

        static readonly string[] ModeNames =
        { "Gabung", "Jual", "Pasang Batu", "Lepas Batu" };

        // Tata letak, dalam satuan bidang rancangan 356 x 486.
        const float DropW = 206f, DropH = 32f, ModeRowH = 34f;
        const float FilterY = 38f, Icon = 28f, IconGap = 4f;
        const float TopY = 72f, TopH = 150f;
        const float ListY = 228f, ListH = 196f;
        const float InfoY = 430f, InfoH = 56f;
        const float ChipW = 64f, ChipH = 48f, ChipGap = 4f;
        const float Mat = 48f;

        // ============================================================
        //  Penyusunan
        // ============================================================
        protected override void BuildBody()
        {
            float w = BodyWidth;

            BuildModeSelector();

            _goldText = UIKit.Label(Body, "", UITheme.FontSmall, UITheme.Gold,
                                    TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.TopRight(_goldText, 0f, 8f, w - DropW - 8f, 18f);
            _goldCoin = UIKit.CoinBeforeText(_goldText);

            BuildFilterRow();

            Image top = UIKit.Card(Body, "ModeBoard");
            UIKit.TopLeft(top, 0f, TopY, w, TopH);

            // Barang dari Tas jendela Pahlawan bisa diseret ke bidang ini.
            SceneTree.Comp<ItemDropTarget>(top).Terima = TerimaSeret;
            _topContent = UIKit.NewRect(top.transform, "Isi");
            UIKit.Stretch(_topContent, 0f, 0f, 0f, 0f);

            Image list = UIKit.Card(Body, "ItemList");
            UIKit.TopLeft(list, 0f, ListY, w, ListH);
            ScrollRect sr = UIKit.VerticalList(list.transform, out _listContent, 4f, 4);
            UIKit.Stretch((RectTransform)sr.transform, 4f, 4f, 4f, 4f);

            Image infoBox = UIKit.Slot(Body, "ModeInfo");
            // Keterangan Gabung butuh empat baris; ruang kosong di bawah bidang masih cukup.
            UIKit.MoveTopLeft(infoBox, new Rect(0f, InfoY, w, InfoH), 0f, InfoY, w, InfoH + 16f);
            _modeInfo = UIKit.WrapLabel(infoBox.transform, "", UITheme.FontSmall, UITheme.Text,
                                        TextAnchor.MiddleCenter);
            UIKit.Stretch(_modeInfo, 10f, 4f, 10f, 4f);

            // Daftar dropdown dibuat paling akhir supaya tergambar di atas
            // seluruh isi jendela ketika dibuka.
            BuildModeList();
        }

        // ============================================================
        //  Pemilih mode
        // ============================================================
        void BuildModeSelector()
        {
            _modeButton = UIKit.TextButton(Body, "", UITheme.FontBody, delegate { ToggleList(); }, true);
            UIKit.TopLeft(_modeButton, 0f, 0f, DropW, DropH);
            UIKit.HideCaption(_modeButton);

            _modeIcon = UIKit.NewImage(_modeButton.transform, "Icon", null, Color.white);
            UIKit.TopLeft(_modeIcon, 8f, 4f, 24f, 24f);
            _modeIcon.preserveAspect = true;
            _modeIcon.raycastTarget = false;

            _modeCaption = UIKit.Label(_modeButton.transform, "", UITheme.FontBody, UITheme.Gold,
                                       TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_modeCaption, 38f, 0f, DropW - 64f, DropH);
            _modeCaption.raycastTarget = false;

            Image arrow = UIKit.NewImage(_modeButton.transform, "Arrow", UISpriteFactory.BarFill(), UITheme.Gold);
            UIKit.TopRight(arrow, 10f, 14f, 12f, 4f);
            arrow.raycastTarget = false;
        }

        void BuildModeList()
        {
            Image panel = UIKit.Panel(Body, "ModeList");
            UIKit.TopLeft(panel, 0f, DropH, DropW, 4f + ModeNames.Length * ModeRowH);
            _modeList = (RectTransform)panel.transform;

            _modeItems = new Button[ModeNames.Length];
            for (int i = 0; i < ModeNames.Length; i++)
            {
                int idx = i;
                Button b = UIKit.TextButton(panel.transform, "", UITheme.FontBody,
                                            delegate { SetMode((Mode)idx); });
                UIKit.TopLeft(b, 4f, 2f + i * ModeRowH, DropW - 8f, ModeRowH - 2f);
                UIKit.HideCaption(b);

                Image icon = UIKit.NewImage(b.transform, "Icon", SpriteFactory.CubeModeIcon(i), Color.white);
                UIKit.TopLeft(icon, 6f, 4f, 24f, 24f);
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                Text label = UIKit.Label(b.transform, ModeNames[i], UITheme.FontBody, UITheme.Text,
                                         TextAnchor.MiddleLeft);
                UIKit.TopLeft(label, 36f, 0f, DropW - 48f, ModeRowH - 2f);
                label.raycastTarget = false;

                _modeItems[i] = b;
            }

            _modeList.gameObject.SetActive(false);
        }

        void ToggleList()
        {
            _listOpen = !_listOpen;
            Refresh();
        }

        /// <summary>Keterangan singkat tiap mode, tampil di kotak bawah jendela.</summary>
        static string ModeDescription(Mode m)
        {
            switch (m)
            {
                case Mode.Synthesis:
                    return "Gabungkan " + GameConfig.SynthesisInputCount +
                           " barang dengan kelangkaan sama menjadi 1 barang yang setingkat lebih tinggi. " +
                           "Perlengkapan tidak bisa dicampur dengan Batu Magis.";
                case Mode.Alchemy:
                    return "Jual barang untuk mendapat Emas, satu per satu atau sekaligus per " +
                           "kelangkaan. Batu Segel bisa dijual, Peti Harta tidak.";
                case Mode.Decoration:
                    return "Pasang Batu Magis pada salah satu dari " + GameConfig.GemSlotsPerEquip +
                           " tempat di perlengkapan untuk menambah kekuatannya.";
                default:
                    return "Bayar Emas untuk melepas Batu Magis dari perlengkapan. Batu yang " +
                           "dilepas hilang, tidak kembali ke Tas.";
            }
        }

        /// <summary>
        /// Baris penyaring. Kelangkaan diwakili belah ketupat berwarna sesuai
        /// kelangkaannya, sedangkan jenis barang memakai lambang masing-masing.
        /// </summary>
        void BuildFilterRow()
        {
            _rarityButtons = new Button[RarityFilterNames.Length];
            for (int i = 0; i < RarityFilterNames.Length; i++)
            {
                int value = i - 1;               // -1 = semua kelangkaan
                string info = value < 0
                    ? "Tampilkan semua kelangkaan."
                    : "Hanya barang " + RarityFilterNames[i] + ".";

                Button b = UIKit.IconButton(Body, "Kelangkaan" + i,
                                            SpriteFactory.Ui(value < 0 ? UiIcon.Semua : UiIcon.Tingkat),
                                            RarityFilterNames[i], info,
                                            delegate { _rarityFilter = value; Refresh(); }, 6f);
                UIKit.TopLeft(b, i * (Icon + IconGap), FilterY, Icon, Icon);

                Image g = UIKit.Glyph(b);
                if (g != null && value >= 0) g.color = GameDatabase.RarityColors[value];

                _rarityButtons[i] = b;
            }

            _kindButtons = new Button[KindNames.Length];
            for (int i = 0; i < KindNames.Length; i++)
            {
                int value = i;
                Button b = UIKit.IconButton(Body, "Jenis" + i, SpriteFactory.Ui(KindIcons[i]),
                                            KindNames[i], KindInfo[i],
                                            delegate { _kindFilter = value; Refresh(); }, 6f);
                float x = BodyWidth - Icon - (KindNames.Length - 1 - i) * (Icon + IconGap);
                UIKit.TopLeft(b, x, FilterY, Icon, Icon);
                _kindButtons[i] = b;
            }
        }

        void SetMode(Mode m)
        {
            _mode = m;
            _listOpen = false;
            _selected.Clear();
            _decorEquipUid = 0;
            _decorGemUid   = 0;
            _sellArmed     = 0;
            Refresh();
        }

        // ============================================================
        //  Penyaring
        // ============================================================
        bool PassesFilter(ItemInstance it)
        {
            if (_rarityFilter >= 0 && it.rarity != _rarityFilter) return false;

            switch (_kindFilter)
            {
                case 1: return it.Kind == ItemKind.Equipment && it.Slot == EquipSlot.Senjata;
                case 2: return it.Kind == ItemKind.Equipment && it.Slot != EquipSlot.Senjata;
                case 3: return it.Kind == ItemKind.Gem;
                case 4: return it.Kind == ItemKind.BatuSegel;
                default: return true;
            }
        }

        public override void Refresh()
        {
            _modeIcon.sprite  = SpriteFactory.CubeModeIcon((int)_mode);
            _modeCaption.text = ModeNames[(int)_mode];
            _modeInfo.text    = ModeDescription(_mode);
            _modeList.gameObject.SetActive(_listOpen);
            _modeList.SetAsLastSibling();
            for (int i = 0; i < _modeItems.Length; i++)
                UIKit.SetTabActive(_modeItems[i], i == (int)_mode);

            ApplyIconTabState(_rarityButtons, _rarityFilter + 1);
            ApplyIconTabState(_kindButtons, _kindFilter);

            // Warna kelangkaan dikembalikan setelah penandaan tab, sebab tab
            // yang tidak terpilih digambar lebih pudar.
            for (int i = 1; i < _rarityButtons.Length; i++)
            {
                Image g = UIKit.Glyph(_rarityButtons[i]);
                if (g == null) continue;
                Color c = GameDatabase.RarityColors[i - 1];
                g.color = _rarityFilter == i - 1 ? c : new Color(c.r, c.g, c.b, 0.55f);
            }

            _goldText.text = "Emas " + UIKit.FormatGold(Profile.gold);
            UIKit.FollowText(_goldCoin, _goldText);

            UIKit.ClearChildren(_topContent);
            UIKit.ClearChildren(_listContent);

            _refreshing = true;
            try
            {
                switch (_mode)
                {
                    case Mode.Synthesis:  BuildSynthesis();  break;
                    case Mode.Alchemy:    BuildAlchemy();    break;
                    case Mode.Decoration: BuildDecoration(); break;
                    default:              BuildRemoval();    break;
                }
            }
            finally
            {
                _refreshing = false;
            }
        }

        // ============================================================
        //  Pesan di papan kendali
        // ============================================================
        void Note(string message, Color color)
        {
            _note      = message;
            _noteColor = color;
            _noteUntil = Time.unscaledTime + NoteSeconds;
            if (!_refreshing && Visible) Refresh();
            if (App != null) App.StartCoroutine(ClearNoteLater(_noteUntil));
        }

        System.Collections.IEnumerator ClearNoteLater(float until)
        {
            yield return new WaitForSecondsRealtime(NoteSeconds + 0.05f);
            if (Mathf.Approximately(_noteUntil, until))
            {
                _note = null;
                if (Visible) Refresh();
            }
        }

        bool NoteActive
        {
            get { return !string.IsNullOrEmpty(_note) && Time.unscaledTime < _noteUntil; }
        }

        /// <summary>Kotak pesan berlatar warna pesannya, di tempat kosong papan kendali.</summary>
        void NoteBox(string message, Color color, float x, float y, float w, float h)
        {
            Image box = UIKit.NewImage(_topContent, "Pesan", UISpriteFactory.Solid(),
                                       Color.Lerp(new Color(0.05f, 0.04f, 0.04f, 0.95f), color, 0.42f));
            UIKit.TopLeft(box, x, y, w, h);
            box.raycastTarget = false;
            Text t = UIKit.WrapLabel(box.transform, message, UITheme.FontTiny, Color.white, TextAnchor.MiddleLeft);
            t.fontStyle = FontStyle.Bold;
            UIKit.Stretch(t, 6f, 2f, 4f, 2f);
            t.raycastTarget = false;
            // Pesan panjang dikecilkan agar tetap muat di kotaknya.
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 8;
            t.resizeTextMaxSize = UITheme.FontTiny;
        }

        /// <summary>Menggambar pesan terakhir bila masih berlaku. Mengembalikan true bila tergambar.</summary>
        bool DrawNote(float x, float y, float w, float h)
        {
            if (!NoteActive) return false;
            NoteBox(_note, _noteColor, x, y, w, h);
            return true;
        }

        // ============================================================
        //  Pembantu papan kendali
        // ============================================================
        Image MaterialSlot(string name, ItemInstance it, float x, float y)
        {
            Image slot = UIKit.NewImage(_topContent, name,
                                        it != null ? UISpriteFactory.RarityFrame(it.Tier)
                                                   : UISpriteFactory.Slot(), Color.white);
            UIKit.TopLeft(slot, x, y, Mat, Mat);

            Image icon = UIKit.NewImage(slot.transform, "Icon", UIKit.IconSprite(it), Color.white);
            icon.type = Image.Type.Simple;
            float inset = UIKit.IconInset(it, 8f);
            UIKit.Stretch(icon, inset, inset, inset, inset);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            if (it == null) icon.color = new Color(1f, 1f, 1f, 0.12f);
            UIKit.OwnerBadge(slot.transform, it);

            if (it != null) HoverInfo.Attach(slot.gameObject, it.DisplayName(), it.TierColor(), it.Tooltip());
            return slot;
        }

        Text TopText(string text, float x, float y, float w, float h, int size, Color color,
                     bool bold = false, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            Text t = UIKit.WrapLabel(_topContent, text, size, color, anchor);
            if (bold) t.fontStyle = FontStyle.Bold;
            UIKit.TopLeft(t, x, y, w, h);
            return t;
        }

        Button TopButton(string caption, float x, float y, float w, float h,
                         UnityAction act, bool primary, bool enabled)
        {
            Button b = UIKit.TextButton(_topContent, caption, UITheme.FontSmall, act, primary);
            UIKit.TopLeft(b, x, y, w, h);
            if (!enabled) UIKit.SetButtonStyle(b, UISpriteFactory.ButtonDisabled(), UITheme.TextFaint);
            return b;
        }

        // ============================================================
        //  Penggabungan
        // ============================================================
        void BuildSynthesis()
        {
            List<ItemInstance> picks = SelectedItems();

            for (int i = 0; i < GameConfig.SynthesisInputCount; i++)
            {
                ItemInstance it = i < picks.Count ? picks[i] : null;
                int col = i % 3, row = i / 3;

                Image slot = MaterialSlot("Bahan" + i, it, 10f + col * (Mat + 6f), 12f + row * (Mat + 6f));
                if (it != null)
                {
                    int uid = it.uid;
                    Button b = SceneTree.Comp<Button>(slot);
                    b.targetGraphic = slot;
                    b.onClick.AddListener(delegate { ToggleSelect(uid); });
                }
            }

            string reason;
            bool ok = LootSystem.CanSynthesize(picks, out reason);

            const float X = 180f;
            float W = BodyWidth - X - 10f;

            TopText("Bahan " + picks.Count + " / " + GameConfig.SynthesisInputCount,
                    X, 8f, W, 18f, UITheme.FontSmall, UITheme.Gold, true);

            string info;
            string costLine = null;
            Color infoColor;
            long shortfall = 0;
            if (picks.Count == 0)
            {
                info = "Pilih 6 barang dengan kelangkaan sama dari daftar di bawah.";
                infoColor = UITheme.TextDim;
            }
            else if (!ok && !string.IsNullOrEmpty(reason))
            {
                info = reason;
                infoColor = UITheme.Bad;
            }
            else
            {
                Rarity tier = picks[0].Tier;
                long cost = LootSystem.SynthesisCost(tier);
                if (ok && Profile.gold < cost) shortfall = cost - Profile.gold;

                // Bila Emas kurang, baris biaya ditulis merah beserta Emas yang dimiliki.
                costLine = "Biaya " + UIKit.FormatNumber(cost) + " Emas";
                if (shortfall > 0)
                    costLine = "<color=#FF7A6E>" + costLine + " (punya " + UIKit.FormatNumber(Profile.gold) + ")</color>";
                info = "Tingkat " + GameDatabase.RarityNames[(int)tier] +
                       ((int)tier < 4 ? ", hasil " + GameDatabase.RarityNames[(int)tier + 1] : "") +
                       "\nPeluang berhasil " + (LootSystem.SynthesisChance(tier) * 100f).ToString("0") + "%";
                infoColor = UITheme.Text;
            }
            if (costLine == null)
                TopText(info, X, 28f, W, 54f, UITheme.FontTiny, infoColor);
            else
            {
                // Baris biaya berdiri sendiri supaya koin Emas bisa ditaruh di depannya.
                TopText(info, X, 28f, W, 32f, UITheme.FontTiny, infoColor);
                Image coin = UIKit.NewImage(_topContent, "IkonBiaya", SpriteFactory.CoinIcon(), Color.white);
                UIKit.TopLeft(coin, X, 61f, 14f, 14f);
                coin.preserveAspect = true;
                coin.raycastTarget = false;
                Text cost = TopText(costLine, X + 17f, 60f, W - 17f, 16f, UITheme.FontTiny, infoColor);
                // Satu baris saja: hurufnya mengecil bila tulisan "(punya ...)" ikut tampil.
                cost.resizeTextForBestFit = true;
                cost.resizeTextMinSize    = 8;
                cost.resizeTextMaxSize    = UITheme.FontTiny;
            }
            TopButton("OTOMATIS", X, 84f, (W - 6f) * 0.5f, 26f, delegate { AutoFill(); }, false,
                      picks.Count < GameConfig.SynthesisInputCount);
            TopButton("BATAL SEMUA", X + (W + 6f) * 0.5f, 84f, (W - 6f) * 0.5f, 26f,
                      delegate { CancelAll(); }, false, picks.Count > 0);
            TopButton("GABUNGKAN", X, 114f, W, 30f, delegate { DoSynthesis(); }, true, ok && shortfall == 0);

            // Pesan tepat di sebelah kiri tombol GABUNGKAN, di bawah kotak bahan.
            if (!DrawNote(10f, 118f, X - 16f, 28f) && shortfall > 0)
                NoteBox("Emas tidak cukup.\nKurang " + UIKit.FormatNumber(shortfall) + " Emas.", UITheme.Bad,
                        10f, 118f, X - 16f, 28f);

            int shown = 0;
            for (int i = 0; i < Profile.inventory.Count; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (it.Kind != ItemKind.Equipment && it.Kind != ItemKind.Gem) continue;
                if (Profile.IsEquipped(it.uid) || !PassesFilter(it)) continue;

                int uid = it.uid;

                // Barang yang sedang dipakai sebagai bahan tidak muncul lagi di
                // daftar; membatalkannya lewat kotak bahan di atas.
                int dipakai = _selected.FindAll(delegate (int u) { return u == uid; }).Count;
                if (dipakai >= Profile.CountOf(uid)) continue;

                AddItemRow(_listContent, it, "Pilih", false, delegate { ToggleSelect(uid); },
                           null, Profile.CountOf(uid) - dipakai);
                shown++;
            }
            if (shown == 0) EmptyNote(_listContent, "Tidak ada barang yang cocok.");
        }

        /// <summary>
        /// Tombol BATAL SEMUA: membatalkan semua pilihan tanpa mengubah isi
        /// Tas. Bahan Penggabungan dikosongkan, centang kelangkaan Peleburan
        /// beserta konfirmasinya dihapus, dan perlengkapan serta permata
        /// Penyematan batal dipilih.
        /// </summary>
        void CancelAll()
        {
            _selected.Clear();
            for (int r = 0; r < _sellTier.Length; r++) _sellTier[r] = false;
            _sellArmed     = 0;
            _decorEquipUid = 0;
            _decorGemUid   = 0;
            Refresh();
        }

        /// <summary>
        /// Memilih atau membatalkan satu barang sebagai bahan. Barang yang
        /// menumpuk mengisi beberapa slot bahan sekaligus, sebanyak yang masih
        /// dibutuhkan, dan sekali batal seluruh isian dari tumpukan itu keluar.
        /// </summary>
        /// <summary>
        /// Barang dari Tas dilepas di bidang atas Kubus: menjadi bahan Gabung,
        /// atau perlengkapan dan Batu Magis untuk Pasang Batu.
        /// </summary>
        bool TerimaSeret(ItemDrag d)
        {
            ItemInstance it = Profile.FindItem(d.Uid);
            if (it == null) return false;
            if (d.FromSlot >= 0 || Profile.IsEquipped(it.uid))
            {
                App.Toast("Lepas dulu barang dari pahlawan.", UITheme.Bad);
                return false;
            }

            if (_mode == Mode.Synthesis)
            {
                if (it.Kind != ItemKind.Equipment && it.Kind != ItemKind.Gem)
                {
                    App.Toast("Hanya perlengkapan dan Batu Magis yang bisa digabung.", UITheme.Bad);
                    return false;
                }
                if (!_selected.Contains(it.uid)) ToggleSelect(it.uid);
                return true;
            }

            if (_mode == Mode.Decoration)
            {
                if (it.Kind == ItemKind.Equipment)  _decorEquipUid = it.uid;
                else if (it.Kind == ItemKind.Gem)   _decorGemUid   = it.uid;
                else
                {
                    App.Toast("Hanya perlengkapan dan Batu Magis yang bisa dipasangi.", UITheme.Bad);
                    return false;
                }
                Refresh();
                return true;
            }

            App.Toast("Seret barang ke Kubus saat memakai Gabung atau Pasang Batu.", UITheme.TextDim);
            return false;
        }

        void ToggleSelect(int uid)
        {
            if (_selected.Contains(uid))
            {
                _selected.RemoveAll(delegate (int u) { return u == uid; });
            }
            else
            {
                int ruang = GameConfig.SynthesisInputCount - _selected.Count;
                int punya = Profile.CountOf(uid);
                for (int i = 0; i < Mathf.Min(ruang, punya); i++) _selected.Add(uid);
            }
            Refresh();
        }

        /// <summary>
        /// Tombol OTOMATIS: mengisi keenam slot bahan mengikuti saringan yang
        /// sedang aktif. Saringan jenis menentukan barang apa yang diambil
        /// (misalnya hanya senjata atau hanya permata), dan saringan kelangkaan
        /// menentukan tingkatnya. Bila saringan kelangkaan masih Semua, dipilih
        /// kelangkaan yang jumlah barangnya paling banyak.
        ///
        /// Slot dikosongkan lebih dulu supaya isinya selalu sesuai saringan.
        /// Satu tumpukan berisi paling banyak lima barang, jadi kekurangannya
        /// diambil dari petak berikutnya yang sama kelangkaannya.
        /// </summary>
        void AutoFill()
        {
            _selected.Clear();

            int tier, jenis;
            if (!PilihanTerbaik(out tier, out jenis))
            {
                Note(_rarityFilter == (int)Rarity.Legenda
                              ? "Barang Legenda sudah paling tinggi, tidak bisa digabung lagi."
                              : "Tidak ada barang yang cocok.", UITheme.Bad);
                Refresh();
                return;
            }

            for (int i = 0; i < Profile.inventory.Count &&
                            _selected.Count < GameConfig.SynthesisInputCount; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (!BisaJadiBahan(it) || it.rarity != tier || it.kind != jenis) continue;

                int ruang = GameConfig.SynthesisInputCount - _selected.Count;
                int punya = Profile.CountOf(it.uid);
                for (int n = 0; n < Mathf.Min(ruang, punya); n++) _selected.Add(it.uid);
            }

            if (_selected.Count < GameConfig.SynthesisInputCount)
                Note(GameDatabase.RarityNames[tier] + " yang cocok baru terkumpul " +
                          _selected.Count + " dari " + GameConfig.SynthesisInputCount + ".",
                          UITheme.TextDim);
            Refresh();
        }

        /// <summary>
        /// Barang yang boleh dipakai sebagai bahan Penggabungan dan lolos
        /// saringan jenis yang sedang aktif.
        /// </summary>
        bool BisaJadiBahan(ItemInstance it)
        {
            if (it.Kind != ItemKind.Equipment && it.Kind != ItemKind.Gem) return false;
            if (Profile.IsEquipped(it.uid)) return false;

            // Saringan kelangkaan tidak ikut dipakai di sini, sebab tingkatnya
            // ditentukan terpisah oleh AutoFill.
            int simpan = _rarityFilter;
            _rarityFilter = -1;
            bool lolos = PassesFilter(it);
            _rarityFilter = simpan;
            return lolos;
        }

        /// <summary>
        /// Memilih pasangan jenis dan kelangkaan yang akan diisikan tombol
        /// OTOMATIS. Seluruh bahan Penggabungan harus sejenis dan sama
        /// kelangkaannya, jadi perlengkapan tidak pernah dicampur dengan
        /// permata. Dipilih pasangan dengan barang terbanyak yang mencukupi
        /// enam slot; bila tidak ada yang cukup, dipilih yang terbanyak.
        ///
        /// Saringan kelangkaan, bila sedang dipakai, membatasi pilihan pada
        /// kelangkaan itu saja. Tingkat Legenda tidak pernah dipilih sebab
        /// sudah mencapai puncak.
        /// </summary>
        bool PilihanTerbaik(out int tier, out int jenis)
        {
            int jumlahTier = GameDatabase.RarityNames.Length;
            int[,] jumlah = new int[2, jumlahTier];       // 0 = perlengkapan, 1 = permata

            for (int i = 0; i < Profile.inventory.Count; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (!BisaJadiBahan(it)) continue;
                if (_rarityFilter >= 0 && it.rarity != _rarityFilter) continue;
                if (it.Tier == Rarity.Legenda) continue;

                jumlah[it.Kind == ItemKind.Gem ? 1 : 0, it.rarity] += Profile.CountOf(it.uid);
            }

            tier = -1;
            jenis = (int)ItemKind.Equipment;

            int terbaik = 0;
            bool cukup = false;

            for (int k = 0; k < 2; k++)
            {
                for (int r = 0; r < jumlahTier; r++)
                {
                    int n = jumlah[k, r];
                    if (n <= 0) continue;

                    bool ncukup = n >= GameConfig.SynthesisInputCount;
                    if (cukup && !ncukup) continue;              // yang sudah cukup lebih diutamakan
                    if (ncukup && !cukup || n > terbaik)
                    {
                        terbaik = n;
                        cukup   = ncukup;
                        tier    = r;
                        jenis   = k == 1 ? (int)ItemKind.Gem : (int)ItemKind.Equipment;
                    }
                }
            }
            return tier >= 0;
        }

        List<ItemInstance> SelectedItems()
        {
            List<ItemInstance> list = new List<ItemInstance>();
            for (int i = 0; i < _selected.Count; i++)
            {
                ItemInstance it = Profile.FindItem(_selected[i]);
                if (it != null) list.Add(it);
            }
            return list;
        }

        void DoSynthesis()
        {
            List<ItemInstance> picks = SelectedItems();
            string reason;
            if (!LootSystem.CanSynthesize(picks, out reason))
            {
                Note(reason, UITheme.Bad);
                return;
            }

            int cost = LootSystem.SynthesisCost(picks[0].Tier);
            if (Profile.gold < cost)
            {
                Note("Emas tidak cukup.", UITheme.Bad);
                return;
            }

            Profile.gold -= cost;
            bool success;
            ItemInstance result = LootSystem.Synthesize(picks, out success);

            // Tumpukan yang sama bisa mengisi beberapa slot, jadi diambil
            // sebanyak yang benar-benar terpakai.
            for (int i = 0; i < _selected.Count; i++) Profile.RemoveOne(_selected[i]);
            _selected.Clear();

            if (success && result != null)
            {
                Profile.AddItem(result);
                Note("Penggabungan berhasil! Dapat " + result.DisplayName() + ".", UITheme.Good);
                AudioManager.PlayBuff();
            }
            else
            {
                Note("Penggabungan gagal. Keenam bahan hilang.", UITheme.Bad);
                AudioManager.PlayEnemyHit();
            }

            App.SaveNow();
            Refresh();
        }

        // ============================================================
        //  Peleburan: jual satuan dan jual massal
        // ============================================================
        void BuildAlchemy()
        {
            int totalCount = 0;
            long totalGold = 0;

            // Lima kotak kelangkaan, masing-masing dengan centang, jumlah, dan nilai.
            for (int r = 0; r < 5; r++)
            {
                int tier = r;
                int count; long gold;
                CountTier(tier, out count, out gold);
                if (_sellTier[r]) { totalCount += count; totalGold += gold; }

                Image chip = UIKit.NewImage(_topContent, "Kelangkaan" + r,
                                            UISpriteFactory.RarityFrame((Rarity)r), Color.white);
                UIKit.TopLeft(chip, 10f + r * (ChipW + ChipGap), 8f, ChipW, ChipH);

                Toggle tg = UIKit.CheckBox(chip.transform, _sellTier[r], delegate (bool on)
                {
                    _sellTier[tier] = on;
                    _sellArmed = 0;
                    Refresh();
                });
                UIKit.TopLeft(tg, 5f, 5f, 16f, 16f);

                Text c = UIKit.Label(chip.transform, count.ToString(), UITheme.FontSmall,
                                     GameDatabase.RarityColors[r], TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.TopLeft(c, 24f, 4f, ChipW - 28f, 18f);

                Text g = UIKit.Label(chip.transform, UIKit.FormatNumber(gold), UITheme.FontTiny,
                                     count > 0 ? UITheme.Gold : UITheme.TextFaint, TextAnchor.MiddleLeft);
                UIKit.TopLeft(g, 6f, 27f, ChipW - 10f, 16f);

                HoverInfo.Attach(chip.gameObject, GameDatabase.RarityNames[r], GameDatabase.RarityColors[r],
                                 count + " barang bisa dijual seharga " + UIKit.FormatNumber(gold) + " Emas.");
            }

            TopText("Terpilih " + totalCount + " barang, " + UIKit.FormatNumber(totalGold) + " Emas",
                    10f, 59f, BodyWidth - 150f, 30f, UITheme.FontSmall,
                    totalCount > 0 ? UITheme.Gold : UITheme.TextFaint, true, TextAnchor.MiddleLeft);

            bool anyTier = false;
            for (int r = 0; r < _sellTier.Length; r++) anyTier |= _sellTier[r];
            TopButton("BATAL SEMUA", BodyWidth - 128f, 62f, 118f, 24f, delegate { CancelAll(); },
                      false, anyTier || _sellArmed != 0);

            int allCount; long allGold;
            CountAll(out allCount, out allGold);

            float bw = (BodyWidth - 28f) * 0.5f;
            TopButton(_sellArmed == 1 ? "TEKAN LAGI" : "JUAL YANG DIPILIH", 10f, 96f, bw, 30f,
                      delegate { ConfirmSell(false); }, _sellArmed == 1, totalCount > 0);
            TopButton(_sellArmed == 2 ? "TEKAN LAGI" : "JUAL SEMUA (" + allCount + ")", 18f + bw, 96f, bw, 30f,
                      delegate { ConfirmSell(true); }, _sellArmed == 2, allCount > 0);

            if (!DrawNote(10f, 128f, BodyWidth - 20f, 20f) && _sellArmed != 0)
                TopText("Barang yang sudah dijual tidak bisa dikembalikan.", 10f, 128f, BodyWidth - 20f, 18f,
                        UITheme.FontTiny, UITheme.Bad, false, TextAnchor.MiddleCenter);

            int shown = 0;
            for (int i = 0; i < Profile.inventory.Count; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (!Sellable(it) || !PassesFilter(it)) continue;

                // Satu baris mewakili satu tumpukan; tombolnya menjual satu
                // barang per klik sehingga tumpukan berkurang satu demi satu.
                int uid = it.uid;
                AddItemRow(_listContent, it, "Jual " + UIKit.FormatNumber(it.SellValue()), false,
                           delegate { Sell(uid); }, null, Profile.CountOf(uid));
                shown++;
            }
            if (shown == 0) EmptyNote(_listContent, "Tidak ada barang yang cocok.");
        }

        /// <summary>
        /// Peti Harta tidak dapat dijual karena harga jualnya nol. Batu Segel
        /// GameDev juga tidak, sebab barang permanen easter egg (2026-12-02).
        /// </summary>
        bool Sellable(ItemInstance it)
        {
            return it.Kind != ItemKind.PetiHarta && !it.Permanen && !Profile.IsEquipped(it.uid);
        }

        /// <summary>
        /// Jumlah barang dan nilai jualnya pada satu tingkat kelangkaan. Yang
        /// dihitung isi setiap tumpukan, bukan jumlah petaknya, supaya angkanya
        /// sama dengan isi Tas dan dengan Emas yang benar-benar diterima.
        /// </summary>
        void CountTier(int tier, out int count, out long gold)
        {
            count = 0; gold = 0;
            for (int i = 0; i < Profile.inventory.Count; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (!Sellable(it) || it.rarity != tier) continue;
                int jumlah = Profile.CountOf(it.uid);
                count += jumlah;
                gold  += (long)it.SellValue() * jumlah;
            }
        }

        void CountAll(out int count, out long gold)
        {
            count = 0; gold = 0;
            for (int i = 0; i < Profile.inventory.Count; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (!Sellable(it)) continue;
                int jumlah = Profile.CountOf(it.uid);
                count += jumlah;
                gold  += (long)it.SellValue() * jumlah;
            }
        }

        /// <summary>Penjualan massal selalu meminta konfirmasi sekali tekan lagi.</summary>
        void ConfirmSell(bool all)
        {
            int wanted = all ? 2 : 1;

            if (_sellArmed != wanted)
            {
                int count; long gold;
                if (all) CountAll(out count, out gold);
                else     CountSelected(out count, out gold);

                if (count == 0)
                {
                    Note("Tidak ada barang yang bisa dijual.", UITheme.TextDim);
                    return;
                }

                _sellArmed = wanted;
                Note("Yakin jual " + count + " barang seharga " +
                          UIKit.FormatNumber(gold) + " Emas? Tekan sekali lagi.",
                          UITheme.Bad);
                Refresh();
                return;
            }

            SellBulk(all);
        }

        void CountSelected(out int count, out long gold)
        {
            count = 0; gold = 0;
            for (int r = 0; r < 5; r++)
            {
                if (!_sellTier[r]) continue;
                int c; long g;
                CountTier(r, out c, out g);
                count += c; gold += g;
            }
        }

        void SellBulk(bool all)
        {
            int sold = 0;
            long gold = 0;

            for (int i = Profile.inventory.Count - 1; i >= 0; i--)
            {
                ItemInstance it = Profile.inventory[i];
                if (!Sellable(it)) continue;
                if (!all && !_sellTier[it.rarity]) continue;

                int jumlah = Profile.CountOf(it.uid);
                gold += (long)it.SellValue() * jumlah;
                Profile.RemoveItem(it.uid);
                sold += jumlah;
            }

            Profile.gold += gold;
            _sellArmed = 0;

            Note(sold + " barang terjual seharga " + UIKit.FormatNumber(gold) + " Emas.",
                      UITheme.Good);
            AudioManager.PlayCoin();
            App.SaveNow();
            Refresh();
        }

        /// <summary>
        /// Tombol pada satu baris: menjual tepat satu barang. Dulu seluruh
        /// tumpukan ikut terhapus walaupun yang dibayar hanya harga satu barang.
        /// </summary>
        void Sell(int uid)
        {
            ItemInstance it = Profile.FindItem(uid);
            if (it == null) return;

            int value = it.SellValue();
            Profile.gold += value;
            Profile.RemoveOne(uid);

            int sisa = Profile.CountOf(uid);
            Note(it.DisplayName() + " dijual seharga " + UIKit.FormatNumber(value) + " Emas." +
                      (sisa > 0 ? " Sisa " + sisa + "." : ""), UITheme.Good);
            AudioManager.PlayCoin();
            App.SaveNow();
            Refresh();
        }

        // ============================================================
        //  Penyematan
        // ============================================================
        void BuildDecoration()
        {
            ItemInstance equip = Profile.FindItem(_decorEquipUid);
            ItemInstance gem   = Profile.FindItem(_decorGemUid);

            MaterialSlot("Perlengkapan", equip, 16f, 12f);
            TopText("Perlengkapan", 0f, 62f, 80f, 16f, UITheme.FontTiny, UITheme.TextDim,
                    false, TextAnchor.UpperCenter);

            TopText("+", 66f, 24f, 26f, 24f, UITheme.FontHeader, UITheme.Gold, true, TextAnchor.MiddleCenter);

            MaterialSlot("Permata", gem, 94f, 12f);
            TopText("Batu Magis", 78f, 62f, 80f, 16f, UITheme.FontTiny, UITheme.TextDim,
                    false, TextAnchor.UpperCenter);

            const float X = 164f;
            float W = BodyWidth - X - 10f;

            string info;
            if (equip == null && gem == null)
                info = "Pilih satu perlengkapan dan satu Batu Magis dari daftar di bawah.";
            else
                info = (equip != null
                           ? equip.DisplayName() + "\n" + equip.FilledSockets() + "/" +
                             equip.sockets.Length + " tempat Batu Magis terisi"
                           : "Perlengkapan belum dipilih") +
                       "\n" + (gem != null ? gem.DisplayName() : "Batu Magis belum dipilih");

            TopText(info, X, 8f, W, 72f, UITheme.FontTiny, UITheme.Text);
            TopButton("BATAL SEMUA", X, 84f, W, 26f, delegate { CancelAll(); }, false,
                      equip != null || gem != null);
            TopButton("PASANG", X, 114f, W, 30f, delegate { DoDecorate(); }, true,
                      equip != null && gem != null);
            DrawNote(6f, 84f, X - 12f, 60f);

            ListHeader("Perlengkapan");
            int shownEquip = 0;
            for (int i = 0; i < Profile.inventory.Count; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (it.Kind != ItemKind.Equipment || !PassesFilter(it)) continue;

                int uid = it.uid;
                if (uid == _decorEquipUid) continue;   // sedang dipakai di kotak atas

                AddItemRow(_listContent, it, "Pilih", false,
                           delegate { _decorEquipUid = uid; Refresh(); },
                           it.FilledSockets() + "/" + it.sockets.Length + " tempat Batu Magis terisi",
                           Profile.CountOf(uid));
                shownEquip++;
            }
            if (shownEquip == 0) EmptyNote(_listContent, "Tidak ada perlengkapan yang cocok.");

            ListHeader("Batu Magis");
            int shownGem = 0;
            for (int i = 0; i < Profile.inventory.Count; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (it.Kind != ItemKind.Gem || !PassesFilter(it)) continue;

                int uid = it.uid;
                if (uid == _decorGemUid) continue;     // sedang dipakai di kotak atas

                AddItemRow(_listContent, it, "Pilih", false,
                           delegate { _decorGemUid = uid; Refresh(); }, null, Profile.CountOf(uid));
                shownGem++;
            }
            if (shownGem == 0) EmptyNote(_listContent, "Tidak ada Batu Magis yang cocok.");
        }

        void DoDecorate()
        {
            ItemInstance equip = Profile.FindItem(_decorEquipUid);
            ItemInstance gem   = Profile.FindItem(_decorGemUid);

            // Bila perlengkapannya menumpuk, satu barang dipisahkan lebih dulu
            // supaya permata tidak ikut tersemat pada seluruh tumpukan.
            if (equip != null && equip.count > 1)
            {
                int satu = Profile.TakeOne(equip.uid);
                equip = Profile.FindItem(satu);
                _decorEquipUid = satu;
            }

            string message;
            if (!LootSystem.Decorate(equip, gem, out message))
            {
                Note(message, UITheme.Bad);
                return;
            }

            // Permata yang tersemat hanya satu, begitu pula perlengkapannya:
            // bila perlengkapannya menumpuk, satu dipisahkan lebih dulu.
            Profile.RemoveOne(gem.uid);
            _decorGemUid = 0;

            Note(message, UITheme.Good);
            AudioManager.PlayBuff();
            App.OnLoadoutChanged();
            Refresh();
        }

        // ============================================================
        //  Pelepasan
        // ============================================================
        void BuildRemoval()
        {
            // Biaya pelepasan per kelangkaan permata.
            for (int r = 0; r < 5; r++)
            {
                Image chip = UIKit.NewImage(_topContent, "Biaya" + r,
                                            UISpriteFactory.RarityFrame((Rarity)r), Color.white);
                UIKit.TopLeft(chip, 10f + r * (ChipW + ChipGap), 8f, ChipW, ChipH);

                Text name = UIKit.Label(chip.transform, GameDatabase.RarityNames[r], UITheme.FontTiny,
                                        GameDatabase.RarityColors[r], TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.TopStretch(name, 2f, 2f, 6f, 16f);

                Text cost = UIKit.Label(chip.transform, UIKit.FormatNumber(GameConfig.RemovalCost[r]),
                                        UITheme.FontTiny, UITheme.Gold, TextAnchor.MiddleCenter);
                UIKit.TopStretch(cost, 2f, 2f, 27f, 16f);
            }

            if (!DrawNote(10f, 70f, BodyWidth - 20f, 60f))
                TopText("Biaya melepas tergantung kelangkaan Batu Magis. Tekan Lepas pada daftar di " +
                        "bawah. Batu yang dilepas hilang, tidak kembali ke Tas.",
                        10f, 64f, BodyWidth - 20f, 78f, UITheme.FontTiny, UITheme.TextDim);

            float rowW = BodyWidth - 16f;
            int shown = 0;

            for (int i = 0; i < Profile.inventory.Count; i++)
            {
                ItemInstance it = Profile.inventory[i];
                if (it.Kind != ItemKind.Equipment || it.FilledSockets() == 0) continue;
                if (!PassesFilter(it)) continue;

                Image row = UIKit.NewImage(_listContent, "Baris" + it.uid,
                                           UISpriteFactory.RarityFrame(it.Tier), Color.white);
                UIKit.Size(row, 0f, 28f + it.FilledSockets() * 28f);

                Text head = UIKit.Label(row.transform, it.DisplayName(), UITheme.FontSmall,
                                        it.TierColor(), TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.TopStretch(head, 8f, 8f, 4f, 20f);

                int line = 0;
                for (int sIdx = 0; sIdx < it.sockets.Length; sIdx++)
                {
                    GemSocket socket = it.sockets[sIdx];
                    if (socket == null || !socket.filled) continue;

                    int uid = it.uid;
                    int socketIndex = sIdx;
                    int price = LootSystem.RemovalCost(socket.Tier);
                    float y = 26f + line * 28f;

                    Image gemIcon = UIKit.NewImage(row.transform, "BatuMagis" + sIdx,
                                                   SpriteFactory.GemIcon(socket.Type, socket.Tier), Color.white);
                    UIKit.TopLeft(gemIcon, 10f, y, 20f, 20f);
                    gemIcon.preserveAspect = true;
                    HoverInfo.Attach(gemIcon.gameObject,
                                     GameDatabase.RarityNames[socket.gemRarity] + " " +
                                     GameDatabase.GemNames[socket.gemType],
                                     GameDatabase.GemColors[socket.gemType],
                                     GameDatabase.FormatStat(GameDatabase.GemStat(socket.Type),
                                                             GameDatabase.GemValue(socket.Type, socket.Tier)));

                    Text info = UIKit.Label(row.transform,
                                            GameDatabase.RarityNames[socket.gemRarity] + " " +
                                            GameDatabase.GemNames[socket.gemType],
                                            UITheme.FontTiny, GameDatabase.GemColors[socket.gemType]);
                    UIKit.TopLeft(info, 34f, y, rowW - 34f - 108f, 20f);

                    Button rm = UIKit.TextButton(row.transform, "Lepas " + UIKit.FormatNumber(price),
                                                 UITheme.FontTiny,
                                                 delegate { DoRemoval(uid, socketIndex); });
                    UIKit.TopRight(rm, 6f, y - 2f, 96f, 24f);
                    line++;
                }
                shown++;
            }
            if (shown == 0) EmptyNote(_listContent, "Tidak ada perlengkapan berisi Batu Magis yang cocok.");
        }

        void DoRemoval(int equipUid, int socketIndex)
        {
            ItemInstance equip = Profile.FindItem(equipUid);
            if (equip == null) return;

            GemSocket socket = equip.sockets[socketIndex];
            if (socket == null || !socket.filled) return;

            int cost = LootSystem.RemovalCost(socket.Tier);
            if (Profile.gold < cost)
            {
                Note("Emas tidak cukup.", UITheme.Bad);
                return;
            }

            string message;
            if (!LootSystem.RemoveGem(equip, socketIndex, out message))
            {
                Note(message, UITheme.Bad);
                return;
            }

            Profile.gold -= cost;
            Note(message, UITheme.Good);
            App.OnLoadoutChanged();
            Refresh();
        }

        // ============================================================
        //  Baris daftar serba guna
        // ============================================================
        void AddItemRow(Transform parent, ItemInstance it, string caption, bool active,
                        UnityAction act, string extra = null, int jumlah = 1)
        {
            Image row = UIKit.NewImage(parent, "Baris" + it.uid,
                                       UISpriteFactory.RarityFrame(it.Tier), Color.white);
            if (active) row.color = new Color(1.4f, 1.4f, 1.4f, 1f);

            Image icon = UIKit.NewImage(row.transform, "Icon", UIKit.IconSprite(it), Color.white);
            icon.type = Image.Type.Simple;
            UIKit.TopLeft(icon, 5f, 5f, 30f, 30f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UIKit.OwnerBadge(icon.transform, it, 0.5f);

            string detail = it.DisplayName();
            if (jumlah > 1) detail += "   x" + jumlah;
            if (!string.IsNullOrEmpty(extra))
            {
                detail += "\n" + extra;
            }
            else
            {
                List<StatMod> mods = it.TotalStats();
                if (mods.Count > 0)
                {
                    detail += "\n";
                    for (int m = 0; m < mods.Count; m++)
                    {
                        if (m > 0) detail += "  ";
                        detail += GameDatabase.FormatStat(mods[m].Type, mods[m].Value);
                    }
                }
            }

            Text t = UIKit.WrapLabel(row.transform, detail, UITheme.FontTiny, it.TierColor(),
                                     TextAnchor.MiddleLeft);
            UIKit.Stretch(t, 40f, 2f, 88f, 2f);

            // Baris ditinggikan bila keterangannya lebih dari dua baris, supaya
            // tulisan yang lebih besar tidak menabrak tepi kotak.
            float textW = BodyWidth - 16f - 40f - 88f;
            TextGenerationSettings set = t.GetGenerationSettings(new Vector2(textW, 0f));
            float textH = t.cachedTextGeneratorForLayout.GetPreferredHeight(detail, set) /
                          Mathf.Max(0.01f, t.pixelsPerUnit);
            UIKit.Size(row, 0f, Mathf.Max(44f, Mathf.Ceil(textH) + 10f));

            Button b = UIKit.TextButton(row.transform, caption, UITheme.FontSmall, act, active);
            UIKit.Place((RectTransform)b.transform,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(-5f, 0f), new Vector2(78f, 26f));

            HoverInfo.Attach(row.gameObject, it.DisplayName(), it.TierColor(), it.Tooltip());
        }

        void ListHeader(string text)
        {
            Text t = UIKit.Label(_listContent, text, UITheme.FontSmall, UITheme.Gold,
                                 TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Size(t, 0f, 20f);
        }

        void EmptyNote(Transform parent, string text)
        {
            Text t = UIKit.WrapLabel(parent, text, UITheme.FontSmall, UITheme.TextFaint);
            UIKit.Size(t, 0f, 38f);
        }
    }
}
