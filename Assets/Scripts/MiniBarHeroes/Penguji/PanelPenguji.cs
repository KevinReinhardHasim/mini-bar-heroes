using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela Panel Penguji di slot kiri, dibuka dengan Ctrl+Shift+P. Bagian
    /// atasnya sakelar Mode Uji; di bawahnya empat tab: Sumber Daya, Kemajuan,
    /// Pertarungan, dan Simulasi. Seluruh tombol alat hanya aktif selama Mode Uji
    /// menyala.
    /// </summary>
    public class PanelPenguji : UIScreen
    {
        const float W = 356f;
        const float Isi = 98f;   // tepi atas isi tab

        protected override float BottomMargin { get { return 14f; } }

        static readonly string[] NamaTab = { "Sumber Daya", "Kemajuan", "Pertarungan", "Simulasi" };

        readonly List<Button> _alat = new List<Button>();
        Button   _modeBtn;
        Button[] _tabs;
        RectTransform[] _isiTab;
        int _tab;

        // Sumber Daya
        Text     _emasText;
        Text[]   _tingkatText = new Text[GameConfig.HeroCount];
        Image    _barangIkon;
        Text     _barangNama;
        Button[] _chip = new Button[5];
        Button   _jumlah1, _jumlah6;
        int      _pilihan = 3;            // Batok
        Rarity   _tingkat = Rarity.Legenda;
        int      _jumlah  = 6;

        // Kemajuan
        Button[] _babakBtn = new Button[3];
        Button[] _kesBtn   = new Button[3];
        Text     _tahapText;
        Button   _mainkan;
        int        _babak = 1, _tahap = GameConfig.BossStageIndex;
        Difficulty _kes   = Difficulty.Easy;

        // Pertarungan
        Button[] _speedBtn = new Button[3];
        static readonly float[] Speeds = { 1f, 2f, 5f };
        Button _kebalBtn, _jedaBtn, _ledakanBtn;

        // Simulasi
        Button _salinBtn, _awalBtn;
        Button _yakinBtn;
        float  _yakinSampai;

        // ============================================================
        //  Penyusunan
        // ============================================================
        protected override void BuildBody()
        {
            Image mode = Kartu(Body, "KartuMode", 0f, 54f, null);
            Text lbl = UIKit.Label(mode.transform, "LabelMode", "MODE UJI", UITheme.FontBody, UITheme.Gold,
                                   TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(lbl, 10f, 15f, 90f, 22f);
            _modeBtn = UIKit.TextButton(mode.transform, "MATI", UITheme.FontSmall,
                                        delegate { Penguji.SetModeUji(!Penguji.ModeUji); Refresh(); });
            UIKit.TopLeft(_modeBtn, 98f, 12f, 76f, 28f);
            Text info = UIKit.WrapLabel(mode.transform, "Memakai simpanan uji terpisah. Kemajuan asli kembali " +
                                        "utuh saat dimatikan.", UITheme.FontTiny, UITheme.TextDim, TextAnchor.MiddleLeft);
            UIKit.TopLeft(info, 182f, 3f, 166f, 46f);

            // Lebar tab mengikuti panjang namanya, supaya keempat tulisan tetap
            // berukuran sama dan tidak ada yang dikecilkan.
            _tabs = new Button[NamaTab.Length];
            float[] lebar = { 100f, 80f, 96f, 68f };
            float tx = 0f;
            for (int i = 0; i < NamaTab.Length; i++)
            {
                int idx = i;
                _tabs[i] = UIKit.TextButton(Body, NamaTab[i], UITheme.FontSmall, delegate { _tab = idx; Refresh(); });
                UIKit.TopLeft(_tabs[i], tx, 60f, lebar[i], 30f);
                tx += lebar[i] + 4f;
            }

            _isiTab = new RectTransform[NamaTab.Length];
            for (int i = 0; i < NamaTab.Length; i++)
            {
                _isiTab[i] = UIKit.NewRect(Body, "Tab" + i);
                UIKit.Stretch(_isiTab[i], 0f, 0f, 0f, 0f);
            }

            BuildSumberDaya(_isiTab[0]);
            BuildKemajuan(_isiTab[1]);
            BuildPertarungan(_isiTab[2]);
            BuildSimulasi(_isiTab[3]);
        }

        void BuildSumberDaya(Transform t)
        {
            Image emas = Kartu(t, "KartuEmas", Isi, 64f, "Emas");
            _emasText = UIKit.Label(emas.transform, "NilaiEmas", "0", UITheme.FontSmall, UITheme.Gold,
                                    TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.TopRight(_emasText, 10f, 4f, 160f, 18f);
            long[] tambah = { 10000, 100000, 1000000 };
            for (int i = 0; i < tambah.Length; i++)
            {
                long n = tambah[i];
                Tombol(emas.transform, "+" + UIKit.FormatNumber(n), 10f + i * 114f, 28f, 108f, 26f,
                       delegate { Penguji.TambahEmas(n); });
            }

            Image tk = Kartu(t, "KartuTingkat", Isi + 70f, 112f, "Tingkat pahlawan");
            for (int i = 0; i < GameConfig.HeroCount; i++)
            {
                int hero = i;
                HeroClass k = (HeroClass)i;
                RectTransform baris = UIKit.NewRect(tk.transform, "Baris" + i);
                UIKit.TopLeft(baris, 10f, 26f + i * 28f, 336f, 26f);

                Image potret = UIKit.NewImage(baris, "Potret", SpriteFactory.Portrait(k), Color.white);
                UIKit.TopLeft(potret, 0f, 1f, 24f, 24f);
                potret.preserveAspect = true;
                potret.raycastTarget = false;

                Text nama = UIKit.Label(baris, "Nama", GameDatabase.Hero(k).Name, UITheme.FontTiny, UITheme.Text);
                UIKit.TopLeft(nama, 30f, 4f, 116f, 18f);
                _tingkatText[i] = UIKit.Label(baris, "Tingkat", "Tk 1", UITheme.FontTiny, UITheme.Gold,
                                              TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.TopLeft(_tingkatText[i], 146f, 4f, 46f, 18f);

                Tombol(baris, "+1", 192f, 0f, 44f, 25f, delegate { Penguji.NaikTingkat(hero, 1); });
                Tombol(baris, "+5", 240f, 0f, 44f, 25f, delegate { Penguji.NaikTingkat(hero, 5); });
                Tombol(baris, "Tk 40", 288f, 0f, 48f, 25f, delegate { Penguji.TingkatMaks(hero); });
            }

            Image segel = Kartu(t, "KartuSegel", Isi + 188f, 92f, "Batu Segel dan Peti Harta");
            SealStone[] seals = { SealStone.Fajar, SealStone.Senja, SealStone.Purnama };
            for (int i = 0; i < seals.Length; i++)
            {
                SealStone s = seals[i];
                Button b = Tombol(segel.transform, "+5 " + s, 10f + i * 114f, 26f, 108f, 26f,
                                  delegate { Penguji.TambahSegel(s, 5); });
                Ikon(b, SpriteFactory.SealStoneIcon(s), 18f, 18f);
            }
            Button biasa = Tombol(segel.transform, "+10 Peti Biasa", 10f, 58f, 165f, 26f,
                                  delegate { Penguji.TambahPeti(ChestType.Biasa, 10); });
            Ikon(biasa, SpriteFactory.Chest(ChestType.Biasa), 26f, 16f);
            Button bos = Tombol(segel.transform, "+3 Peti Bos", 181f, 58f, 165f, 26f,
                                delegate { Penguji.TambahPeti(ChestType.Bos, 3); });
            Ikon(bos, SpriteFactory.Chest(ChestType.Bos), 26f, 16f);

            Image beri = Kartu(t, "KartuBeri", Isi + 286f, 140f, "Beri barang");
            Image kotak = UIKit.Slot(beri.transform, "KotakBarang");
            UIKit.TopLeft(kotak, 10f, 24f, 40f, 40f);
            _barangIkon = UIKit.NewImage(kotak.transform, "Ikon", null, Color.white);
            UIKit.Stretch(_barangIkon, 2f, 2f, 2f, 2f);
            _barangIkon.preserveAspect = true;
            _barangIkon.raycastTarget = false;

            Tombol(beri.transform, "◀", 58f, 30f, 30f, 28f, delegate { GeserBarang(-1); });
            Image namaBox = UIKit.Slot(beri.transform, "NamaBarang");
            UIKit.TopLeft(namaBox, 92f, 30f, 220f, 28f);
            _barangNama = UIKit.Label(namaBox.transform, "Nama", "", UITheme.FontTiny, UITheme.Text,
                                      TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(_barangNama, 4f, 0f, 4f, 0f);
            Tombol(beri.transform, "▶", 316f, 30f, 30f, 28f, delegate { GeserBarang(1); });

            RectTransform chips = UIKit.NewRect(beri.transform, "Kelangkaan");
            UIKit.TopLeft(chips, 10f, 72f, 336f, 24f);
            for (int r = 0; r < 5; r++)
            {
                Rarity rr = (Rarity)r;
                _chip[r] = Tombol(chips, GameDatabase.RarityNames[r], r * 68f, 0f, 64f, 24f,
                                  delegate { _tingkat = rr; Refresh(); }, false, UITheme.FontTiny);
                Outline o = SceneTree.Comp<Outline>(_chip[r]);
                o.effectColor = Color.white;
                o.effectDistance = new Vector2(2f, -2f);
            }

            Text jl = UIKit.Label(beri.transform, "LabelJumlah", "Jumlah", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(jl, 10f, 106f, 52f, 24f);
            _jumlah1 = Tombol(beri.transform, "1", 64f, 104f, 40f, 26f, delegate { _jumlah = 1; Refresh(); });
            _jumlah6 = Tombol(beri.transform, "6", 108f, 104f, 40f, 26f, delegate { _jumlah = 6; Refresh(); });
            Tombol(beri.transform, "BERI", 156f, 104f, 190f, 26f,
                   delegate { Penguji.BeriBarang(_pilihan, _tingkat, _jumlah); }, true);
        }

        void BuildKemajuan(Transform t)
        {
            Image buka = Kartu(t, "KartuBuka", Isi, 96f, "Buka kemajuan");
            Text bInfo = UIKit.WrapLabel(buka.transform, "Tandai semua tahap di tingkat yang dipilih sebagai selesai, " +
                                         "sehingga tingkat berikutnya ikut terbuka.", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(bInfo, 10f, 24f, 336f, 32f);
            Tombol(buka.transform, "Mudah", 10f, 62f, 108f, 26f, delegate { Penguji.BukaKemajuan(Difficulty.Easy); });
            Tombol(buka.transform, "Mudah + Sedang", 124f, 62f, 108f, 26f,
                   delegate { Penguji.BukaKemajuan(Difficulty.Medium); });
            Tombol(buka.transform, "Semua tingkat", 238f, 62f, 108f, 26f,
                   delegate { Penguji.BukaKemajuan(Difficulty.Hard); });

            Image lompat = Kartu(t, "KartuLompat", Isi + 102f, 200f, "Lompat ke tahap");
            BarisLabel(lompat.transform, "Babak", 28f);
            for (int i = 0; i < 3; i++)
            {
                int d = i + 1;
                _babakBtn[i] = Tombol(lompat.transform, d.ToString(), 120f + i * 76f, 26f, 72f, 26f,
                                      delegate { _babak = d; Refresh(); });
            }

            BarisLabel(lompat.transform, "Tahap", 62f);
            Tombol(lompat.transform, "◀", 120f, 60f, 46f, 26f,
                   delegate { _tahap = Mathf.Max(1, _tahap - 1); Refresh(); });
            Image tahapBox = UIKit.Slot(lompat.transform, "NilaiTahap");
            UIKit.TopLeft(tahapBox, 170f, 60f, 56f, 26f);
            _tahapText = UIKit.Label(tahapBox.transform, "Nilai", "10", UITheme.FontSmall, UITheme.Text,
                                     TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(_tahapText, 0f, 0f, 0f, 0f);
            Tombol(lompat.transform, "▶", 230f, 60f, 46f, 26f,
                   delegate { _tahap = Mathf.Min(GameConfig.StagesPerDungeon, _tahap + 1); Refresh(); });

            BarisLabel(lompat.transform, "Kesulitan", 96f);
            for (int i = 0; i < 3; i++)
            {
                Difficulty k = (Difficulty)i;
                _kesBtn[i] = Tombol(lompat.transform, UIManager.DifficultyName(k), 120f + i * 76f, 94f, 72f, 26f,
                                    delegate { _kes = k; Refresh(); });
            }

            Text lInfo = UIKit.WrapLabel(lompat.transform, "Tahap bos (X-10) bisa dimasuki tanpa Batu Segel, dan " +
                                         "Batu Segel tidak terpakai.", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(lInfo, 10f, 128f, 336f, 30f);
            _mainkan = Tombol(lompat.transform, "MAINKAN TAHAP 1-10", 10f, 162f, 336f, 30f,
                              delegate { Penguji.LompatKeTahap(_babak, _tahap, _kes); }, true);
        }

        void BuildPertarungan(Transform t)
        {
            Image cepat = Kartu(t, "KartuKecepatan", Isi, 64f, "Kecepatan game");
            for (int i = 0; i < Speeds.Length; i++)
            {
                float x = Speeds[i];
                _speedBtn[i] = Tombol(cepat.transform, "x" + x, 10f + i * 114f, 28f, 108f, 26f,
                                      delegate { Penguji.SetKecepatan(x); Refresh(); });
            }

            Image hero = Kartu(t, "KartuPahlawan", Isi + 70f, 92f, "Pahlawan");
            Text kLbl = UIKit.Label(hero.transform, "LabelKebal", "Pahlawan kebal (tidak menerima kerusakan)",
                                    UITheme.FontTiny, UITheme.Text);
            UIKit.TopLeft(kLbl, 10f, 28f, 250f, 22f);
            _kebalBtn = Tombol(hero.transform, "MATI", 270f, 26f, 76f, 26f,
                               delegate { Penguji.SetKebal(!Penguji.Kebal); Refresh(); });
            Text jLbl = UIKit.Label(hero.transform, "LabelJeda", "Waktu tunggu kemampuan hanya 1 detik",
                                    UITheme.FontTiny, UITheme.Text);
            UIKit.TopLeft(jLbl, 10f, 60f, 250f, 22f);
            _jedaBtn = Tombol(hero.transform, "MATI", 270f, 58f, 76f, 26f,
                              delegate { Penguji.SetTanpaJeda(!Penguji.TanpaJeda); Refresh(); });

            Image hasil = Kartu(t, "KartuHasil", Isi + 168f, 96f, "Hasil tahap");
            Tombol(hasil.transform, "MENANGKAN TAHAP", 10f, 26f, 165f, 26f, delegate { Penguji.MenangkanTahap(); });
            Tombol(hasil.transform, "KALAHKAN PAHLAWAN", 181f, 26f, 165f, 26f, delegate { Penguji.KalahkanPahlawan(); });
            Text hInfo = UIKit.WrapLabel(hasil.transform, "Menangkan: sisa musuh langsung dianggap kalah. " +
                                         "Kalahkan: memunculkan layar Gugur.", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(hInfo, 10f, 58f, 336f, 32f);

            Image bos = Kartu(t, "KartuBos", Isi + 270f, 84f, "Bos");
            _ledakanBtn = Tombol(bos.transform, "PAKSA LEDAKAN BOS", 10f, 26f, 336f, 26f,
                                 delegate { Penguji.PaksaLedakan(); });
            Text bInfo = UIKit.Label(bos.transform, "InfoBos", "Hanya aktif di tahap bos, setelah bos muncul.",
                                     UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(bInfo, 10f, 58f, 336f, 18f);
        }

        void BuildSimulasi(Transform t)
        {
            Image hadiah = Kartu(t, "KartuHadiah", Isi, 96f, "Hadiah Saat Ditinggal");
            Text hInfo = UIKit.WrapLabel(hadiah.transform, "Memunculkan jendela Hadiah Saat Ditinggal seolah " +
                                         "game ditutup selama:", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(hInfo, 10f, 24f, 336f, 32f);
            string[] nama = { "30 menit", "2 jam", "8 jam" };
            float[]  detik = { 1800f, 7200f, 28800f };
            for (int i = 0; i < nama.Length; i++)
            {
                float d = detik[i];
                Tombol(hadiah.transform, nama[i], 10f + i * 114f, 62f, 108f, 26f, delegate { Penguji.SimulasiHadiah(d); });
            }

            Image uji = Kartu(t, "KartuSimpananUji", Isi + 102f, 96f, "Simpanan uji");
            Text uInfo = UIKit.WrapLabel(uji.transform, "Simpanan uji dibuat dari salinan kemajuan asli saat Mode " +
                                         "Uji dinyalakan. Tekan dua kali untuk memastikan.", UITheme.FontTiny,
                                         UITheme.TextDim);
            UIKit.TopLeft(uInfo, 10f, 24f, 336f, 32f);
            _salinBtn = Tombol(uji.transform, "SALIN ULANG DARI ASLI", 10f, 62f, 165f, 26f,
                               delegate { Yakin(_salinBtn, Penguji.SalinUlangDariAsli); });
            _awalBtn = Tombol(uji.transform, "MULAI DARI AWAL", 181f, 62f, 165f, 26f,
                              delegate { Yakin(_awalBtn, Penguji.MulaiDariAwal); });

            // Easter egg GameDev (2026-12-02): diuji tanpa menunggu peluang 0,35%.
            Image egg = Kartu(t, "KartuEasterEgg", Isi + 204f, 96f, "Easter egg GameDev");
            Text eInfo = UIKit.WrapLabel(egg.transform, "Batu Segel GameDev jatuh 0,35% per musuh di tahap 3-3 " +
                                         "Sulit. Tombol di bawah untuk menguji tanpa menunggu.", UITheme.FontTiny,
                                         UITheme.TextDim);
            UIKit.TopLeft(eInfo, 10f, 24f, 336f, 32f);
            Tombol(egg.transform, "BERI BATU", 10f, 62f, 108f, 26f, delegate { Penguji.BeriBatuGameDev(); });
            Tombol(egg.transform, "LAWAN MR RIUS", 124f, 62f, 108f, 26f, delegate { Penguji.LawanMrRius(); });
            Tombol(egg.transform, "ULANG RAHASIA", 238f, 62f, 108f, 26f, delegate { Penguji.UlangRahasia(); });
        }

        // ============================================================
        //  Pembantu
        // ============================================================
        Image Kartu(Transform parent, string name, float y, float h, string header)
        {
            Image card = UIKit.Card(parent, name);
            UIKit.TopLeft(card, 0f, y, W, h);
            if (!string.IsNullOrEmpty(header))
            {
                Text t = UIKit.Label(card.transform, "Judul", header, UITheme.FontSmall, UITheme.Gold,
                                     TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.TopLeft(t, 10f, 4f, W - 20f, 18f);
            }
            return card;
        }

        void BarisLabel(Transform parent, string text, float y)
        {
            Text t = UIKit.Label(parent, "Label" + text, text, UITheme.FontTiny, UITheme.Text);
            UIKit.TopLeft(t, 10f, y, 100f, 22f);
        }

        Button Tombol(Transform parent, string caption, float x, float y, float w, float h, UnityAction act,
                      bool primary = false, int size = UITheme.FontTiny)
        {
            Button b = UIKit.TextButton(parent, caption, size, act, primary);
            UIKit.TopLeft(b, x, y, w, h);
            _alat.Add(b);
            return b;
        }

        /// <summary>Lambang kecil di sisi kiri tombol; tulisannya bergeser ke kanan.</summary>
        static void Ikon(Button b, Sprite s, float w, float h)
        {
            Image img = UIKit.NewImage(b.transform, "Ikon", s, Color.white);
            UIKit.Place((RectTransform)img.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(w, h));
            img.preserveAspect = true;
            img.raycastTarget = false;

            Text cap = UIKit.Caption(b);
            if (cap != null) UIKit.Stretch(cap, w + 8f, 2f, 4f, 2f);
        }

        void GeserBarang(int arah)
        {
            int n = Penguji.JumlahPilihanBarang;
            _pilihan = (_pilihan + arah + n) % n;
            Refresh();
        }

        /// <summary>Tombol yang harus ditekan dua kali dalam tiga detik.</summary>
        void Yakin(Button b, System.Action aksi)
        {
            if (_yakinBtn == b && Time.unscaledTime < _yakinSampai)
            {
                _yakinBtn = null;
                aksi();
            }
            else
            {
                _yakinBtn = b;
                _yakinSampai = Time.unscaledTime + 3f;
            }
            Refresh();
        }

        // ============================================================
        //  Pembaruan isi
        // ============================================================
        public override void Refresh()
        {
            if (_modeBtn == null || App == null || App.Profile == null) return;
            bool on = Penguji.ModeUji;

            UIKit.SetButtonCaption(_modeBtn, on ? "NYALA" : "MATI");
            UIKit.SetTabActive(_modeBtn, on);

            for (int i = 0; i < _tabs.Length; i++)
            {
                UIKit.SetTabActive(_tabs[i], i == _tab);
                _isiTab[i].gameObject.SetActive(i == _tab);
            }

            for (int i = 0; i < _alat.Count; i++) _alat[i].interactable = on;

            // Sumber Daya
            _emasText.text = UIKit.FormatNumber(App.Profile.gold) + " Emas";
            for (int i = 0; i < GameConfig.HeroCount; i++)
                _tingkatText[i].text = "Tk " + App.Profile.heroes[i].Level;

            ItemInstance contoh = Penguji.BuatBarang(_pilihan, _tingkat);
            _barangIkon.sprite = UIKit.IconSprite(contoh);
            _barangNama.text = Penguji.NamaBarang(_pilihan);
            for (int r = 0; r < _chip.Length; r++)
            {
                Image img = _chip[r].GetComponent<Image>();
                Color c = GameDatabase.RarityColors[r];
                bool pilih = (Rarity)r == _tingkat;
                img.sprite = UISpriteFactory.Solid();
                img.type   = Image.Type.Simple;
                img.color  = pilih ? c : new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, 1f);
                _chip[r].GetComponent<Outline>().enabled = pilih;
                Text cap = UIKit.Caption(_chip[r]);
                if (cap != null) cap.color = Color.white;
            }
            UIKit.SetTabActive(_jumlah1, _jumlah == 1);
            UIKit.SetTabActive(_jumlah6, _jumlah == 6);

            // Kemajuan
            for (int i = 0; i < 3; i++)
            {
                UIKit.SetTabActive(_babakBtn[i], _babak == i + 1);
                UIKit.SetTabActive(_kesBtn[i], (int)_kes == i);
            }
            _tahapText.text = _tahap.ToString();
            UIKit.SetButtonCaption(_mainkan, "MAINKAN TAHAP " + _babak + "-" + _tahap);

            // Pertarungan
            for (int i = 0; i < Speeds.Length; i++)
                UIKit.SetTabActive(_speedBtn[i], Mathf.Approximately(Penguji.Kecepatan, Speeds[i]));
            Sakelar(_kebalBtn, Penguji.Kebal);
            Sakelar(_jedaBtn, Penguji.TanpaJeda);
            _ledakanBtn.interactable = on && Penguji.BosSiapLedakan;

            // Simulasi
            bool yakin = _yakinBtn != null && Time.unscaledTime < _yakinSampai;
            UIKit.SetButtonCaption(_salinBtn, yakin && _yakinBtn == _salinBtn ? "YAKIN?" : "SALIN ULANG DARI ASLI");
            UIKit.SetButtonCaption(_awalBtn, yakin && _yakinBtn == _awalBtn ? "YAKIN?" : "MULAI DARI AWAL");
        }

        static void Sakelar(Button b, bool on)
        {
            UIKit.SetButtonCaption(b, on ? "NYALA" : "MATI");
            UIKit.SetTabActive(b, on);
        }
    }
}
