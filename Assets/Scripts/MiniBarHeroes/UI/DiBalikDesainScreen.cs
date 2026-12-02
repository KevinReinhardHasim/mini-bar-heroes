using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela Di Balik Desain (2026-12-02), dibuka dari Pengaturan &gt; Lainnya.
    /// Berisi pengenalan dan cerita di balik setiap desain game, satu halaman
    /// per desain: gambar, nama, dan ceritanya. Isinya dibaca dari bagian
    /// "desain" pada Resources/Kisah/kisah.json; desain yang ditandai rahasia
    /// baru tampil setelah Mr Rius dikalahkan.
    /// </summary>
    public class DiBalikDesainScreen : UIScreen
    {
        int _page;
        readonly List<KisahEntri> _daftar = new List<KisahEntri>();

        Text  _title, _counter, _story;
        Image _image;
        ScrollRect _scroll;
        Button _prev, _next;

        protected override float BannerWidth { get { return 260f; } }

        protected override void BuildBody()
        {
            float w = BodyWidth;

            _prev = UIKit.IconButton(Body, "Sebelumnya", SpriteFactory.Ui(UiIcon.PanahKiri), "Sebelumnya",
                                     "Desain sebelumnya.", delegate { Geser(-1); }, 8f);
            UIKit.TopLeft(_prev, 0f, 0f, 40f, 40f);
            _next = UIKit.IconButton(Body, "Berikutnya", SpriteFactory.Ui(UiIcon.PanahKanan), "Berikutnya",
                                     "Desain berikutnya.", delegate { Geser(1); }, 8f);
            UIKit.TopRight(_next, 0f, 0f, 40f, 40f);

            _title = UIKit.Label(Body, "JudulDesain", "", UITheme.FontHeader, UITheme.Gold,
                                 TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopLeft(_title, 46f, 0f, w - 92f, 24f);
            _counter = UIKit.Label(Body, "Halaman", "", UITheme.FontTiny, UITheme.TextDim, TextAnchor.MiddleCenter);
            UIKit.TopLeft(_counter, 46f, 24f, w - 92f, 16f);

            Image frame = UIKit.Card(Body, "KartuGambar");
            UIKit.TopLeft(frame, 0f, 48f, w, 204f);
            _image = UIKit.NewImage(frame.transform, "Gambar", null, Color.white);
            UIKit.Stretch(_image, 10f, 10f, 10f, 10f);
            _image.preserveAspect = true;
            _image.raycastTarget = false;

            Image card = UIKit.Card(Body, "KartuCerita");
            UIKit.TopLeft(card, 0f, 258f, w, BodyHeight - 258f);
            Text head = UIKit.Label(card.transform, "Judul", "CERITA DI BALIK DESAIN", UITheme.FontTiny, UITheme.Gold,
                                    TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopStretch(head, 10f, 10f, 4f, 16f);

            RectTransform content;
            _scroll = UIKit.VerticalList(card.transform, out content, 0f, 6);
            UIKit.Stretch((RectTransform)_scroll.transform, 8f, 8f, 8f, 24f);
            _story = UIKit.Label(content, "Teks", "", UITheme.FontSmall, UITheme.Text, TextAnchor.UpperLeft);
            _story.horizontalOverflow = HorizontalWrapMode.Wrap;
            _story.verticalOverflow   = VerticalWrapMode.Overflow;
        }

        void Geser(int arah)
        {
            if (_daftar.Count == 0) return;
            _page = (_page + arah + _daftar.Count) % _daftar.Count;
            Refresh();
        }

        public override void Show()
        {
            _page = 0;
            base.Show();
        }

        public override void Refresh()
        {
            _daftar.Clear();
            KisahEntri[] semua = KisahDatabase.Data.desain;
            for (int i = 0; i < semua.Length; i++)
            {
                KisahEntri e = semua[i];
                if (e == null) continue;
                if (e.rahasia && !Profile.mrRiusKalah) continue;
                _daftar.Add(e);
            }

            if (_daftar.Count == 0)
            {
                _title.text = "Belum ada desain";
                _counter.text = "";
                _image.enabled = false;
                _story.text = "Tambahkan desain pada bagian \"desain\" di berkas Resources/Kisah/kisah.json.";
                return;
            }

            _page = Mathf.Clamp(_page, 0, _daftar.Count - 1);
            KisahEntri d = _daftar[_page];

            _title.text   = d.nama;
            _counter.text = (_page + 1) + " / " + _daftar.Count;

            Sprite s = string.IsNullOrEmpty(d.gambar) ? null : SpriteFactory.Art(d.gambar);
            _image.enabled = s != null;
            _image.sprite  = s;

            bool kosong = KisahDatabase.Kosong(d.kisah);
            _story.text      = kosong ? "Cerita belum diisi." : d.kisah;
            _story.fontStyle = kosong ? FontStyle.Italic : FontStyle.Normal;
            _story.color     = kosong ? UITheme.TextFaint : UITheme.Text;
            _scroll.verticalNormalizedPosition = 1f;
        }
    }
}
