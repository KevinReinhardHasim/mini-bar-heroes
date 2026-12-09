using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela kecil easter egg GameDev (2026-12-02), tampil sendirian di tengah:
    ///
    /// - Temuan: Batu Segel GameDev baru saja didapat (uji alfa: simpul 3-3 di peta
    ///   Sulit diklik cepat 3 kali). Pemain diberi tahu bahwa batu ini easter egg
    ///   dari game ini dan tidak dapat dijual. Tombolnya membuka Portal Rahasia.
    /// - Menang: Mr Rius dikalahkan untuk pertama kali. Hadiahnya Tema Hijau
    ///   GameDev untuk seluruh panel menu, dan batunya berubah menjadi
    ///   Penghargaan GameDev UNTAR, kenang-kenangan dari GameDev UNTAR.
    /// </summary>
    public class RahasiaScreen : UIScreen
    {
        enum Mode { Temuan, Menang }

        Mode _mode = Mode.Temuan;
        RectTransform _grupTemuan, _grupMenang;
        Text _teksTemuan, _teksMenang;

        protected override float WindowHeight { get { return 410f; } }
        protected override float BottomMargin { get { return 14f; } }
        protected override float BannerWidth  { get { return 260f; } }

        protected override void BuildBody()
        {
            float w = BodyWidth;

            // ── Temuan ──
            _grupTemuan = UIKit.NewRect(Body, "Temuan");
            UIKit.Stretch(_grupTemuan, 0f, 0f, 0f, 0f);

            Image card = UIKit.Card(_grupTemuan, "Kartu");
            UIKit.TopLeft(card, 0f, 0f, w, 250f);
            Text t1 = UIKit.Label(card.transform, "Judul", "Kamu menemukan easter egg!", UITheme.FontHeader,
                                  UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(t1, 10f, 10f, 8f, 22f);

            Image sinar = UIKit.NewImage(card.transform, "Sinar", UISpriteFactory.Sinar(), new Color(1f, 0.95f, 0.7f, 0.5f));
            UIKit.Place(sinar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                        new Vector2(0f, -116f), new Vector2(230f, 230f));
            sinar.raycastTarget = false;
            SceneTree.Comp<PutarPelan>(sinar);

            Image batu = UIKit.NewImage(card.transform, "Batu", SpriteFactory.SealStoneIcon(SealStone.GameDev), Color.white);
            UIKit.Place(batu.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                        new Vector2(0f, -116f), new Vector2(150f, 150f));
            batu.preserveAspect = true;
            batu.raycastTarget = false;
            SceneTree.Comp<IdleBreath>(batu);

            Text nama = UIKit.Label(card.transform, "Nama", GameDatabase.SealNames[(int)SealStone.GameDev],
                                    UITheme.FontTitle, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(nama, 10f, 10f, 196f, 26f);
            Text sub = UIKit.Label(card.transform, "Tempat",
                                   "Tahap " + GameConfig.RahasiaBabak + "-" + GameConfig.RahasiaTahap + "  " +
                                   UIManager.DifficultyName(GameConfig.RahasiaKesulitan),
                                   UITheme.FontSmall, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(sub, 10f, 10f, 222f, 18f);

            _teksTemuan = UIKit.WrapLabel(_grupTemuan, "", UITheme.FontSmall, UITheme.TextDim, TextAnchor.UpperCenter);
            UIKit.TopLeft(_teksTemuan, 4f, 256f, w - 8f, 52f);

            Button buka = UIKit.TextButton(_grupTemuan, "BUKA PORTAL", UITheme.FontBody,
                                           delegate { App.BukaPortalRahasia(); }, true);
            UIKit.TopLeft(buka, 30f, 312f, w - 60f, 40f);

            // ── Menang ──
            _grupMenang = UIKit.NewRect(Body, "Menang");
            UIKit.Stretch(_grupMenang, 0f, 0f, 0f, 0f);

            Image card2 = UIKit.Card(_grupMenang, "Kartu");
            UIKit.TopLeft(card2, 0f, 0f, w, 250f);
            Text t2 = UIKit.Label(card2.transform, "Judul", GameConfig.MrRiusNama + " dikalahkan!", UITheme.FontHeader,
                                  UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(t2, 10f, 10f, 8f, 22f);

            // Sejak hadiahnya dua (2026-12-02), gambar Mr Rius diperkecil dan
            // baris hadiah naik supaya Batu Segel GameDev muat di bawahnya.
            Image rius = UIKit.NewImage(card2.transform, "MrRius", SpriteFactory.BossRius(),
                                        new Color(0.75f, 0.8f, 0.78f, 1f));
            UIKit.Place(rius.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -32f), new Vector2(96f, 100f));
            Pindah(rius, new Vector2(0f, -34f), new Vector2(120f, 140f), new Vector2(0f, -32f), new Vector2(96f, 100f));
            rius.preserveAspect = true;
            rius.raycastTarget = false;

            Text label = UIKit.Label(card2.transform, "LabelHadiah", "Hadiah pertama menang:", UITheme.FontTiny,
                                     UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(label, 10f, 10f, 136f, 16f);
            Pindah(label, new Vector2(10f, -178f), new Vector2(-20f, 16f), new Vector2(10f, -136f), new Vector2(-20f, 16f));

            Image tile = UIKit.Slot(card2.transform, "UbinHadiah");
            UIKit.TopLeft(tile, 44f, 156f, 44f, 44f);
            Pindah(tile, new Vector2(44f, -198f), new Vector2(44f, 44f), new Vector2(44f, -156f), new Vector2(44f, 44f));
            Image swatch = UIKit.NewImage(tile.transform, "Contoh",
                                          UISpriteFactory.VerticalGradient(new Color32(0x0F, 0x3A, 0x22, 0xFF),
                                                                           new Color32(0x3B, 0xB5, 0x5E, 0xFF),
                                                                           "tema_hijau"), Color.white);
            UIKit.Stretch(swatch, 4f, 4f, 4f, 4f);
            swatch.raycastTarget = false;
            Image swIcon = UIKit.NewImage(tile.transform, "Ikon", SpriteFactory.Ui(UiIcon.Pengaturan), Color.white);
            UIKit.Stretch(swIcon, 10f, 10f, 10f, 10f);
            swIcon.preserveAspect = true;
            swIcon.raycastTarget = false;

            Text hadiah = UIKit.Label(card2.transform, "NamaHadiah", "Tema Hijau GameDev", UITheme.FontBody,
                                      UITheme.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(hadiah, 98f, 158f, w - 108f, 20f);
            Pindah(hadiah, new Vector2(98f, -200f), new Vector2(w - 108f, 20f), new Vector2(98f, -158f), new Vector2(w - 108f, 20f));
            Text hadiahSub = UIKit.Label(card2.transform, "KeteranganHadiah", "Semua panel menu jadi hijau",
                                         UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(hadiahSub, 98f, 180f, w - 108f, 16f);
            Pindah(hadiahSub, new Vector2(98f, -222f), new Vector2(w - 108f, 16f), new Vector2(98f, -180f), new Vector2(w - 108f, 16f));

            // Hadiah kedua: Batu Segel GameDev menjadi Penghargaan GameDev UNTAR (uji alfa).
            Image ubinBatu = UIKit.Slot(card2.transform, "UbinBatu");
            UIKit.TopLeft(ubinBatu, 44f, 204f, 44f, 44f);
            Image ikonBatu = UIKit.NewImage(ubinBatu.transform, "Ikon", SpriteFactory.PenghargaanGameDev(),
                                            Color.white);
            UIKit.Stretch(ikonBatu, 3f, 3f, 3f, 3f);
            ikonBatu.preserveAspect = true;
            ikonBatu.raycastTarget = false;
            Text namaBatu = UIKit.Label(card2.transform, "NamaBatu", GameDatabase.NamaPenghargaan,
                                        UITheme.FontBody, UITheme.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(namaBatu, 98f, 206f, w - 108f, 20f);
            Text subBatu = UIKit.Label(card2.transform, "KeteranganBatu", "Kenang-kenangan dari GameDev UNTAR",
                                       UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(subBatu, 98f, 228f, w - 108f, 16f);

            _teksMenang = UIKit.WrapLabel(_grupMenang, "", UITheme.FontSmall, UITheme.TextDim, TextAnchor.UpperCenter);
            UIKit.TopLeft(_teksMenang, 4f, 256f, w - 8f, 52f);

            Button lanjut = UIKit.TextButton(_grupMenang, "LANJUTKAN", UITheme.FontBody,
                                             delegate { App.CloseScreen(); }, true);
            UIKit.TopLeft(lanjut, 30f, 312f, w - 60f, 40f);
        }

        /// <summary>
        /// Memindahkan objek ke letak barunya. Objek dari scene hanya ikut dipindah
        /// bila letaknya masih persis susunan lama, sehingga hasil geser tangan di
        /// Editor tetap dihormati.
        /// </summary>
        static void Pindah(Component c, Vector2 posLama, Vector2 ukuranLama, Vector2 pos, Vector2 ukuran)
        {
            RectTransform rt = (RectTransform)c.transform;
            if (SceneTree.FromScene(rt) &&
                ((rt.anchoredPosition - posLama).sqrMagnitude > 0.01f || (rt.sizeDelta - ukuranLama).sqrMagnitude > 0.01f))
                return;
            rt.anchoredPosition = pos;
            rt.sizeDelta = ukuran;
        }

        public void SiapkanTemuan() { _mode = Mode.Temuan; }
        public void SiapkanMenang() { _mode = Mode.Menang; }

        public override void Refresh()
        {
            _grupTemuan.gameObject.SetActive(_mode == Mode.Temuan);
            _grupMenang.gameObject.SetActive(_mode == Mode.Menang);
            if (TitleText != null) TitleText.text = _mode == Mode.Temuan ? "TEMUAN RAHASIA" : "MENANG!";

            // Uji alfa (2026-12-06): pemain langsung diberi tahu bahwa batu ini
            // easter egg dari game ini dan tidak dapat dijual.
            _teksTemuan.text = "Batu ini adalah easter egg dari game Mini Bar Heroes dan tidak dapat dijual. " +
                               "Batu ini membuka Portal Rahasia di menu Portal.";

            _teksMenang.text = "Klik " + GameDatabase.NamaPenghargaan + " di Tas untuk membaca penjelasannya. " +
                               "Ganti tema di Pengaturan, tab Umum.";
        }
    }
}
