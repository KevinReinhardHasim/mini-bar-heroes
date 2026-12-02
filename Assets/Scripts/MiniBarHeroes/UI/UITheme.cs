using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Palet warna dan ukuran baku antarmuka Mini Bar Heroes.
    ///
    /// Nilai di sini diambil dari rancangan tampilan pada dokumen skripsi
    /// (Gambar 3.43 sampai Gambar 3.53): panel plum gelap dengan bingkai emas,
    /// banner judul merah tua, kartu berlatar lebih terang, serta teks emas
    /// untuk penekanan.
    ///
    /// Mengubah tampilan seluruh permainan cukup dilakukan dari berkas ini.
    /// </summary>
    public static class UITheme
    {
        static Color Hex(string rgb, float a = 1f)
        {
            int r = System.Convert.ToInt32(rgb.Substring(0, 2), 16);
            int g = System.Convert.ToInt32(rgb.Substring(2, 2), 16);
            int b = System.Convert.ToInt32(rgb.Substring(4, 2), 16);
            return new Color(r / 255f, g / 255f, b / 255f, a);
        }

        // ============================================================
        //  Tema panel menu (2026-12-02)
        //
        //  Warna panel, kartu, kotak, pita judul, tombol, bilah, dan pita HUD
        //  mengikuti tema yang dipilih di Pengaturan. Tema Klasik adalah warna
        //  bawaan; Tema Hijau GameDev adalah hadiah mengalahkan Mr Rius. Warna
        //  tulisan sama pada kedua tema. Mengganti tema di tengah permainan
        //  dilakukan GameApp.GantiTema: gambar panel digambar ulang di tempat
        //  (UISpriteFactory.GambarUlangTema), jadi seluruh jendela ikut berubah.
        // ============================================================
        public class Palet
        {
            public Color PanelFill, PanelInner, GoldBorder, GoldSoft;
            public Color CardFill, CardBorder, SlotFill, SlotBorder, BannerFill;
            public Color ButtonFill, ButtonBorder, ButtonActiveFill, ButtonOffFill, ButtonOffBorder;
            public Color BarTrack, BarTrackBorder, HudFill, HudBorder;
        }

        public static readonly Palet Klasik = new Palet
        {
            PanelFill   = Hex("241C14", 0.985f),
            PanelInner  = Hex("5C452C", 0.9f),
            GoldBorder  = Hex("C9A227"),
            GoldSoft    = Hex("8A6E23"),
            CardFill    = Hex("17303F", 0.98f),
            CardBorder  = Hex("2C5870"),
            SlotFill    = Hex("0E2029", 0.98f),
            SlotBorder  = Hex("27505F"),
            BannerFill  = Hex("7E2222"),
            ButtonFill       = Hex("2F2419"),
            ButtonBorder     = Hex("7A5E33"),
            ButtonActiveFill = Hex("7E2222"),
            ButtonOffFill    = Hex("231C13", 0.9f),
            ButtonOffBorder  = Hex("4A3B28"),
            BarTrack       = Hex("0B1A22", 0.95f),
            BarTrackBorder = Hex("27505F"),
            HudFill   = Hex("1A140D", 0.80f),
            HudBorder = Hex("7A5E33", 0.85f)
        };

        /// <summary>Tema Hijau GameDev: hijau logo Game Development FTI UNTAR dengan bingkai hijau muda.</summary>
        public static readonly Palet Hijau = new Palet
        {
            PanelFill   = Hex("10261A", 0.985f),
            PanelInner  = Hex("2E6B40", 0.9f),
            GoldBorder  = Hex("7FD39A"),
            GoldSoft    = Hex("3F8A55"),
            CardFill    = Hex("123526", 0.98f),
            CardBorder  = Hex("2F7A4E"),
            SlotFill    = Hex("0A2116", 0.98f),
            SlotBorder  = Hex("276548"),
            BannerFill  = Hex("1D7A40"),
            ButtonFill       = Hex("173A27"),
            ButtonBorder     = Hex("3F8A55"),
            ButtonActiveFill = Hex("1D7A40"),
            ButtonOffFill    = Hex("10241A", 0.9f),
            ButtonOffBorder  = Hex("2A4A35"),
            BarTrack       = Hex("0A1D14", 0.95f),
            BarTrackBorder = Hex("276548"),
            HudFill   = Hex("0D1F14", 0.80f),
            HudBorder = Hex("3F8A55", 0.85f)
        };

        static Palet _p = Klasik;

        /// <summary>Tema yang sedang dipakai (GameConfig.TemaKlasik atau GameConfig.TemaHijau).</summary>
        public static int Tema { get; private set; }

        public static Palet Aktif { get { return _p; } }

        /// <summary>Memilih tema. Gambar panel yang sudah dibuat perlu digambar ulang lewat UISpriteFactory.</summary>
        public static void Pakai(int tema)
        {
            Tema = tema == GameConfig.TemaHijau ? GameConfig.TemaHijau : GameConfig.TemaKlasik;
            _p = Tema == GameConfig.TemaHijau ? Hijau : Klasik;
        }

        // ── Panel & kartu ────────────────────────────────────────────
        public static Color PanelFill   { get { return _p.PanelFill; } }
        public static Color PanelInner  { get { return _p.PanelInner; } }
        public static Color GoldBorder  { get { return _p.GoldBorder; } }
        public static Color GoldSoft    { get { return _p.GoldSoft; } }

        public static Color CardFill    { get { return _p.CardFill; } }
        public static Color CardBorder  { get { return _p.CardBorder; } }

        public static Color SlotFill    { get { return _p.SlotFill; } }
        public static Color SlotBorder  { get { return _p.SlotBorder; } }

        public static Color BannerFill  { get { return _p.BannerFill; } }

        // ── Tombol ───────────────────────────────────────────────────
        public static Color ButtonFill        { get { return _p.ButtonFill; } }
        public static Color ButtonBorder      { get { return _p.ButtonBorder; } }
        public static Color ButtonActiveFill  { get { return _p.ButtonActiveFill; } }
        public static Color ButtonOffFill     { get { return _p.ButtonOffFill; } }
        public static Color ButtonOffBorder   { get { return _p.ButtonOffBorder; } }

        // ── Bilah ────────────────────────────────────────────────────
        public static Color BarTrack       { get { return _p.BarTrack; } }
        public static Color BarTrackBorder { get { return _p.BarTrackBorder; } }
        public static readonly Color BarHp          = Hex("5FBF6A");
        public static readonly Color BarHpLow       = Hex("E0A03C");
        public static readonly Color BarHpCritical  = Hex("D95757");
        public static readonly Color BarExp         = Hex("57A8E0");
        public static readonly Color BarSkill       = Hex("C9A227");
        public static readonly Color BarBoss        = Hex("D24A4A");

        // ── Pita HUD di arena ────────────────────────────────────────
        public static Color HudFill   { get { return _p.HudFill; } }
        public static Color HudBorder { get { return _p.HudBorder; } }

        // ── Teks ─────────────────────────────────────────────────────
        public static readonly Color Text     = Hex("F3E7CF");
        // Abu-abu dibuat lebih terang agar keterangan mudah dibaca
        // (sebelumnya A99AA8 dan 6E5F70).
        public static readonly Color TextDim  = Hex("C9C2AE");
        public static readonly Color TextFaint= Hex("9A907A");
        public static readonly Color Gold     = Hex("E0B23C");
        public static readonly Color Good     = Hex("6FCF7F");
        public static readonly Color Bad      = Hex("E06060");
        public static readonly Color Info     = Hex("7FC0F0");

        // ── Status stage pada Portal ─────────────────────────────────
        /// <summary>Tinta gelap untuk teks di atas permukaan terang, misalnya peta.</summary>
        public static readonly Color Ink = Hex("2A2118");

        public static readonly Color StageCleared     = Hex("2F6B3C");
        public static readonly Color StageClearedEdge = Hex("57B06A");
        public static readonly Color StageOpen        = Hex("8A6A22");
        public static readonly Color StageOpenEdge    = Hex("E0B23C");
        public static readonly Color StageLocked      = Hex("241A28", 0.85f);
        public static readonly Color StageLockedEdge  = Hex("3A2C3E");
        public static readonly Color StageBoss        = Hex("7E2222");
        public static readonly Color StageBossEdge    = Hex("D95757");

        // ── Ukuran baku ──────────────────────────────────────────────
        // Tulisan jendela menu dinaikkan satu piksel lagi (sebelumnya 19, 16,
        // 15, 13, dan 12), dan seluruh tulisan diberi garis tepi gelap supaya
        // tetap terbaca di atas gambar apa pun.
        public const int FontTitle  = 20;
        public const int FontHeader = 17;
        public const int FontBody   = 16;
        public const int FontSmall  = 14;

        // Tulisan terkecil tetap 12 piksel: keterangan peran pahlawan dan
        // cerita babak sudah pas pada kotaknya dengan ukuran ini.
        public const int FontTiny   = 12;

        // Tulisan pada pita arena dibuat lebih besar daripada tulisan menu,
        // sebab pita arena harus tetap terbaca pada skala 1x yang hanya
        // setengah ukuran rancangan.
        public const int HudFontBig   = 20;
        public const int HudFontSmall = 15;

        /// <summary>Warna garis tepi tulisan.</summary>
        public static readonly Color TextOutline = Hex("070603", 0.85f);

        public const float HeaderHeight = 34f;
        public const float PanelPadding = 12f;
    }
}
