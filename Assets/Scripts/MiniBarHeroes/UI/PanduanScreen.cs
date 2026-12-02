using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Panduan singkat untuk pemain baru (2026-11-06): enam halaman bergambar
    /// tentang cara bermain. Muncul sendiri sekali saat permainan pertama kali
    /// dibuka, menghentikan pertarungan selama terbuka, dan bisa dibuka lagi
    /// dari Pengaturan, tab Lainnya.
    ///
    /// Gambar tiap halaman dibaca dari Assets/Resources/Art/panduan_1 sampai
    /// panduan_6. Bila berkasnya belum ada, halaman tampil tanpa gambar.
    /// </summary>
    public class PanduanScreen : UIScreen
    {
        static readonly string[] Judul =
        {
            "Bertarung otomatis",
            "Tombol Pilihan",
            "Pahlawan dan Tas",
            "Portal",
            "Kubus",
            "Tips"
        };

        static readonly string[] Isi =
        {
            "Ketiga pahlawan berjalan dan menyerang musuh sendiri. Anda tidak perlu menekan tombol " +
            "apa pun untuk bertarung.\n\nTugas Anda mengatur strategi: memasang perlengkapan, " +
            "memilih tahap di Portal, dan mengolah barang di Kubus.\n\nArena bisa digeser dengan " +
            "menahan klik kiri lalu menyeretnya.",

            "Tekan Pilihan di kanan bawah arena untuk membuka jendela Pahlawan. Di bagian bawahnya " +
            "ada lambang menu: Pahlawan, Status, Portal, Kubus, Pengaturan, dan Tutup.\n\n" +
            "Tekan Tutup atau Esc untuk kembali ke arena.",

            "Musuh yang kalah bisa menjatuhkan Peti Harta. Peti terbuka sendiri 40 detik setelah " +
            "didapat, atau buka langsung lewat tombol peti.\n\nPilih perlengkapan di Tas lalu tekan " +
            "PASANG, atau seret barang ke slot pahlawan. Barang di Tas juga bisa diseret untuk " +
            "mengatur urutannya.",

            "Pilih babak, tahap, dan tingkat kesulitan di Portal. Tingkat Sedang dan Sulit terbuka " +
            "setelah semua tahap sebelumnya selesai.\n\nTahap ke-10 berisi bos dan butuh 1 Batu Segel, " +
            "yang bisa didapat dari Peti Harta.",

            "Di Kubus Anda bisa menggabungkan 6 barang menjadi barang yang lebih langka, menjual " +
            "barang untuk mendapat Emas, serta memasang dan melepas Batu Magis.\n\nBarang dari Tas " +
            "bisa langsung diseret ke kotak bahan atau tempat Batu Magis.",

            "Tekan Esc untuk membuka menu Jeda.\n\nEmas dan Pengalaman tetap terkumpul saat game " +
            "ditutup, sampai 8 jam.\n\nPanduan ini bisa dibuka lagi lewat Pengaturan, tab Lainnya."
        };

        static readonly Sprite[] Gambar = new Sprite[6];
        static readonly bool[]   GambarDicari = new bool[6];

        int    _halaman;
        Text   _judul, _isi;
        Image  _bingkai, _gambar;
        Image[] _titik;
        Button _lanjut;

        protected override void BuildBody()
        {
            Image card = Section("PanduanCard", 0f, 0f, BodyWidth, BodyHeight, null);

            _judul = UIKit.Label(card.transform, "Judul", "", UITheme.FontHeader, UITheme.Gold,
                                 TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_judul, 12f, 12f, 12f, 24f);

            _bingkai = UIKit.Slot(card.transform, "Bingkai");
            UIKit.TopStretch(_bingkai, 12f, 12f, 44f, 154f);
            _gambar = UIKit.NewImage(_bingkai.transform, "Gambar", null, Color.white);
            UIKit.Stretch(_gambar, 4f, 4f, 4f, 4f);
            _gambar.preserveAspect = true;
            _gambar.raycastTarget  = false;

            _isi = UIKit.WrapLabel(card.transform, "", UITheme.FontSmall, UITheme.Text);
            UIKit.TopStretch(_isi, 16f, 16f, 208f, 186f);

            _titik = new Image[Judul.Length];
            float lebarTitik = Judul.Length * 10f + (Judul.Length - 1) * 10f;
            for (int i = 0; i < _titik.Length; i++)
            {
                _titik[i] = UIKit.NewImage(card.transform, "Titik" + i, UISpriteFactory.Circle(), UITheme.TextFaint);
                UIKit.TopLeft(_titik[i], (BodyWidth - lebarTitik) * 0.5f + i * 20f, 404f, 10f, 10f);
                _titik[i].raycastTarget = false;
            }

            Button lewati = UIKit.TextButton(card.transform, "LEWATI", UITheme.FontBody,
                                             delegate { App.CloseScreen(); });
            UIKit.TopLeft(lewati, 14f, 428f, 156f, 40f);

            _lanjut = UIKit.TextButton(card.transform, "LANJUT", UITheme.FontBody,
                                       delegate { Lanjut(); }, true);
            UIKit.TopLeft(_lanjut, BodyWidth - 14f - 156f, 428f, 156f, 40f);
        }

        public override void Show()
        {
            _halaman = 0;
            base.Show();
        }

        /// <summary>Panduan yang ditutup dengan cara apa pun dianggap sudah dilihat.</summary>
        public override void Hide()
        {
            bool tadi = Visible;
            base.Hide();
            if (tadi) App.PanduanSelesai();
        }

        void Lanjut()
        {
            if (_halaman >= Judul.Length - 1) { App.CloseScreen(); return; }
            _halaman++;
            Refresh();
        }

        public override void Refresh()
        {
            int h = Mathf.Clamp(_halaman, 0, Judul.Length - 1);
            _judul.text = (h + 1) + " / " + Judul.Length + "   " + Judul[h];
            _isi.text   = Isi[h];

            Sprite g = MuatGambar(h);
            _gambar.sprite = g;
            _bingkai.gameObject.SetActive(g != null);

            for (int i = 0; i < _titik.Length; i++)
                _titik[i].color = i == h ? UITheme.Gold : UITheme.TextFaint;

            UIKit.SetButtonCaption(_lanjut, h == Judul.Length - 1 ? "SELESAI" : "LANJUT");
        }

        /// <summary>Tekstur utuhnya yang dibaca, seperti logo di jendela Tentang.</summary>
        static Sprite MuatGambar(int h)
        {
            if (!GambarDicari[h])
            {
                GambarDicari[h] = true;
                Texture2D tex = Resources.Load<Texture2D>("Art/panduan_" + (h + 1));
                if (tex != null)
                    Gambar[h] = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                                              new Vector2(0.5f, 0.5f), 100f);
            }
            return Gambar[h];
        }
    }
}
