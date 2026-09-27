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

        // ── Panel & kartu ────────────────────────────────────────────
        public static readonly Color PanelFill   = Hex("241C14", 0.985f);
        public static readonly Color PanelInner  = Hex("5C452C", 0.9f);
        public static readonly Color GoldBorder  = Hex("C9A227");
        public static readonly Color GoldSoft    = Hex("8A6E23");

        public static readonly Color CardFill    = Hex("17303F", 0.98f);
        public static readonly Color CardBorder  = Hex("2C5870");

        public static readonly Color SlotFill    = Hex("0E2029", 0.98f);
        public static readonly Color SlotBorder  = Hex("27505F");

        public static readonly Color BannerFill  = Hex("7E2222");

        /// <summary>
        /// Lapisan warna tipis di atas pita arena agar senada dengan tema
        /// Dermaga VOC: cokelat kayu di bagian atas dan biru laut di bawah.
        /// Gambar panorama aslinya tidak diubah.
        /// </summary>
        public static readonly Color ArenaTintTop    = Hex("3A3018", 0.22f);
        public static readonly Color ArenaTintBottom = Hex("0C2838", 0.30f);

        // ── Tombol ───────────────────────────────────────────────────
        public static readonly Color ButtonFill        = Hex("2F2419");
        public static readonly Color ButtonBorder      = Hex("7A5E33");
        public static readonly Color ButtonActiveFill  = Hex("7E2222");
        public static readonly Color ButtonOffFill     = Hex("231C13", 0.9f);
        public static readonly Color ButtonOffBorder   = Hex("4A3B28");

        // ── Bilah ────────────────────────────────────────────────────
        public static readonly Color BarTrack       = Hex("0B1A22", 0.95f);
        public static readonly Color BarTrackBorder = Hex("27505F");
        public static readonly Color BarHp          = Hex("5FBF6A");
        public static readonly Color BarHpLow       = Hex("E0A03C");
        public static readonly Color BarHpCritical  = Hex("D95757");
        public static readonly Color BarExp         = Hex("57A8E0");
        public static readonly Color BarSkill       = Hex("C9A227");
        public static readonly Color BarBoss        = Hex("D24A4A");

        // ── Pita HUD di arena ────────────────────────────────────────
        public static readonly Color HudFill   = Hex("1A140D", 0.80f);
        public static readonly Color HudBorder = Hex("7A5E33", 0.85f);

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
