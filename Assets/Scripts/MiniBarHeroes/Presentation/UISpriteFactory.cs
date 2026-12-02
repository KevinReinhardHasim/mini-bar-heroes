using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Pembangkit sprite antarmuka: panel bersudut membulat, bingkai emas,
    /// banner judul, kartu, dan bingkai rarity. Seluruh sprite dibuat sebagai
    /// 9-slice sehingga dapat diregangkan ke ukuran apa pun tanpa terdistorsi.
    ///
    /// Bila berkas PNG dengan nama kunci yang sama tersedia di
    /// Assets/Resources/Art, berkas itulah yang dipakai, sehingga desain buatan
    /// tim DKV dapat menggantikan sprite ini tanpa mengubah kode.
    /// </summary>
    public static class UISpriteFactory
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        static Sprite Get(string key, System.Func<Sprite> builder)
        {
            Sprite s;
            if (Cache.TryGetValue(key, out s) && s != null) return s;

            Sprite fromDisk = Resources.Load<Sprite>("Art/ui/" + key);
            s = fromDisk != null ? fromDisk : builder();
            Cache[key] = s;
            return s;
        }

        static Texture2D NewTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode   = TextureWrapMode.Clamp;
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);
            t.SetPixels32(px);
            return t;
        }

        /// <summary>
        /// Persegi bersudut membulat dengan garis tepi, dibungkus sebagai
        /// sprite 9-slice. Radius sudut menentukan lebar border 9-slice.
        /// </summary>
        static Sprite RoundRect(string key, int radius, int borderWidth,
                                Color fill, Color border, Color innerGlow, bool studs)
        {
            int size = radius * 2 + 8;
            Texture2D t = NewTex(size, size);
            PaintRoundRect(t, radius, borderWidth, fill, border, innerGlow, studs);

            int b = radius + 2;
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                                 100f, 0, SpriteMeshType.FullRect,
                                 new Vector4(b, b, b, b));
        }

        // ============================================================
        //  Tema (2026-12-02)
        // ============================================================
        static readonly List<System.Action> _gambarUlang = new List<System.Action>();

        /// <summary>
        /// Persegi membulat yang warnanya mengikuti tema UITheme. Teksturnya
        /// dicatat supaya bisa digambar ulang di tempat saat tema berganti;
        /// semua Image yang memakai sprite ini langsung ikut berubah.
        /// </summary>
        static Sprite RoundRectTema(string key, int radius, int borderWidth,
                                    System.Func<Color> fill, System.Func<Color> border,
                                    System.Func<Color> innerGlow, bool studs)
        {
            Sprite s = RoundRect(key, radius, borderWidth, fill(), border(), innerGlow(), studs);
            Texture2D t = s.texture;
            _gambarUlang.Add(delegate
            {
                if (t != null) PaintRoundRect(t, radius, borderWidth, fill(), border(), innerGlow(), studs);
            });
            return s;
        }

        /// <summary>Menggambar ulang seluruh panel, kartu, kotak, dan tombol dengan warna tema yang aktif.</summary>
        public static void GambarUlangTema()
        {
            for (int i = 0; i < _gambarUlang.Count; i++) _gambarUlang[i]();
        }

        static Color Tanpa() { return new Color(0, 0, 0, 0); }

        static void PaintRoundRect(Texture2D t, int radius, int borderWidth,
                                   Color fill, Color border, Color innerGlow, bool studs)
        {
            int size = t.width;
            Color32[] kosong = new Color32[size * t.height];
            t.SetPixels32(kosong);

            float r  = radius;
            float bw = borderWidth;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Jarak dari tepi terdekat, memakai sudut membulat.
                    float dx = Mathf.Min(x, size - 1 - x);
                    float dy = Mathf.Min(y, size - 1 - y);

                    float dist;
                    if (dx < r && dy < r)
                    {
                        float ox = r - dx, oy = r - dy;
                        dist = r - Mathf.Sqrt(ox * ox + oy * oy);
                    }
                    else
                    {
                        dist = Mathf.Min(dx, dy);
                    }

                    if (dist < -0.5f) continue;                     // di luar sudut membulat

                    Color c;
                    if (dist < bw)
                    {
                        c = border;
                        // Tepi luar sedikit lebih gelap agar terlihat timbul.
                        if (dist < bw * 0.35f) c = Mul(border, 0.72f);
                    }
                    else if (dist < bw + 1.5f && innerGlow.a > 0f)
                    {
                        c = innerGlow;
                    }
                    else
                    {
                        c = fill;
                    }

                    // Anti-alias pada tepi terluar.
                    float a = Mathf.Clamp01(dist + 0.5f);
                    c.a *= a;
                    t.SetPixel(x, y, c);
                }
            }

            if (studs)
            {
                Color stud = border;
                int inset = radius - 2;
                DrawStud(t, inset, inset, stud);
                DrawStud(t, size - 1 - inset, inset, stud);
                DrawStud(t, inset, size - 1 - inset, stud);
                DrawStud(t, size - 1 - inset, size - 1 - inset, stud);
            }

            t.Apply();
        }

        /// <summary>
        /// Sinar memancar untuk latar Batu Segel GameDev (2026-12-02): kipas
        /// garis terang yang memudar ke tepi, diputar pelan oleh PutarPelan.
        /// </summary>
        public static Sprite Sinar()
        {
            return Get("sinar", delegate
            {
                const int n = 128;
                Texture2D t = NewTex(n, n);
                float c = (n - 1) * 0.5f;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x - c, dy = y - c;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / c;
                        if (d > 1f) continue;
                        float sudut = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 360f;
                        float pita = Mathf.Repeat(sudut, 30f);
                        float garis = pita < 11f ? 1f : 0f;
                        float a = garis * Mathf.Clamp01(1f - d) * Mathf.Clamp01(d * 4f);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f,
                                     0, SpriteMeshType.FullRect);
            });
        }

        static void DrawStud(Texture2D t, int cx, int cy, Color c)
        {
            for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                {
                    int px = cx + x, py = cy + y;
                    if (px < 0 || py < 0 || px >= t.width || py >= t.height) continue;
                    if (Mathf.Abs(x) + Mathf.Abs(y) > 3) continue;
                    t.SetPixel(px, py, c);
                }
        }

        static Color Mul(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, c.a); }

        // ============================================================
        //  Sprite antarmuka
        // ============================================================

        /// <summary>
        /// Gradasi tegak dua warna, dipakai sebagai lapisan warna tipis di atas
        /// pita arena. Warna bawah berada di bagian bawah gambar.
        /// </summary>
        public static Sprite VerticalGradient(Color bottom, Color top, string key)
        {
            return Get("grad_" + key, delegate
            {
                const int H = 64;
                Texture2D t = NewTex(4, H);
                for (int y = 0; y < H; y++)
                {
                    Color c = Color.Lerp(bottom, top, y / (float)(H - 1));
                    for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
                }
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, 4, H), new Vector2(0.5f, 0.5f),
                                     100f, 0, SpriteMeshType.FullRect);
            });
        }

        /// <summary>
        /// Panel utama untuk jendela menu, kotak info, dan daftar pilihan:
        /// plum gelap dengan bingkai emas, polos tanpa paku di sudutnya.
        /// </summary>
        public static Sprite Panel()
        {
            return Get("panel", delegate
            {
                return RoundRectTema("panel", 14, 3, () => UITheme.PanelFill, () => UITheme.GoldBorder,
                                     () => UITheme.PanelInner, false);
            });
        }

        /// <summary>Kartu di dalam panel: latar sedikit lebih terang, tepi tipis.</summary>
        public static Sprite Card()
        {
            return Get("card", delegate
            {
                return RoundRectTema("card", 8, 2, () => UITheme.CardFill, () => UITheme.CardBorder,
                                     Tanpa, false);
            });
        }

        /// <summary>Kartu gelap untuk slot dan daftar.</summary>
        public static Sprite Slot()
        {
            return Get("slot", delegate
            {
                return RoundRectTema("slot", 6, 2, () => UITheme.SlotFill, () => UITheme.SlotBorder,
                                     Tanpa, false);
            });
        }

        /// <summary>Banner judul panel: merah tua dengan bingkai emas.</summary>
        public static Sprite Banner()
        {
            return Get("banner", delegate
            {
                return RoundRectTema("banner", 10, 2, () => UITheme.BannerFill, () => UITheme.GoldBorder,
                                     Tanpa, false);
            });
        }

        /// <summary>
        /// Medali bundar untuk simpul stage pada peta Portal. Bagian dalamnya
        /// terang seperti batu, cincinnya menandai keadaan stage.
        /// </summary>
        public static Sprite MapNode(int state)
        {
            int st = Mathf.Clamp(state, 0, 3);
            return Get("mapnode_" + st, delegate
            {
                Color fill, ring;
                NodeColors(st, out fill, out ring);
                return Circle(fill, ring, 64, 0f);
            });
        }

        /// <summary>
        /// Medali simpul tahap yang sedang dimainkan (2026-11-11): medali biasa
        /// yang dikelilingi cincin emas, supaya letak pemain langsung terlihat
        /// di atas gambar peta. Sprite ini dipasang pada tombol yang 10 satuan
        /// lebih besar, sehingga medali di dalamnya tetap seukuran simpul lain.
        /// </summary>
        public static Sprite MapNodeCurrent(int state)
        {
            int st = Mathf.Clamp(state, 0, 3);
            return Get("mapnode_kini_" + st, delegate
            {
                Color fill, ring;
                NodeColors(st, out fill, out ring);
                return Circle(fill, ring, 80, 10f);
            });
        }

        static void NodeColors(int st, out Color fill, out Color ring)
        {
            switch (st)
            {
                case 1:  // sudah tuntas
                    fill = new Color32(0xF3, 0xEE, 0xDF, 0xFF);
                    ring = new Color32(0x4E, 0x8C, 0x50, 0xFF);
                    break;
                case 2:  // terkunci
                    fill = new Color32(0x9B, 0x86, 0x63, 0xFF);
                    ring = new Color32(0x5B, 0x4A, 0x33, 0xFF);
                    break;
                case 3:  // stage bos
                    fill = new Color32(0xE0, 0x50, 0x44, 0xFF);
                    ring = new Color32(0x6E, 0x1A, 0x16, 0xFF);
                    break;
                default: // terbuka, belum tuntas
                    fill = new Color32(0xEA, 0xDC, 0xB8, 0xFF);
                    ring = new Color32(0x7A, 0x5E, 0x33, 0xFF);
                    break;
            }
        }

        /// <summary>
        /// Medali bundar. Bila <paramref name="gold"/> lebih dari nol, tepi
        /// luarnya diberi cincin emas setebal itu (dalam piksel tekstur).
        /// </summary>
        static Sprite Circle(Color fill, Color ring, int size, float gold)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode   = TextureWrapMode.Clamp;

            Color goldFill = new Color32(0xFF, 0xD5, 0x4A, 0xFF);
            Color goldEdge = new Color32(0x8A, 0x6A, 0x12, 0xFF);

            float c = (size - 1) * 0.5f;
            float rOuter = c - 1f;
            float rNode  = rOuter - gold;
            float rRing  = rNode - 5f * rNode / 30.5f;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    Color px;
                    if (d > rOuter)      px = new Color(0f, 0f, 0f, 0f);
                    else if (d > rNode)  px = (d > rOuter - 1.5f || d < rNode + 1f) ? goldEdge : goldFill;
                    else if (d > rRing)  px = ring;
                    else                 px = d < rRing * 0.55f
                                            ? Color.Lerp(fill, Color.white, 0.25f) : fill;
                    t.SetPixel(x, y, px);
                }

            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Kain bendera merah berujung belah untuk penanda tahap yang sedang
        /// dimainkan pada peta Portal (2026-11-11). Tulisan tahapnya, misalnya
        /// "1-8", diletakkan di atas kain ini oleh PortalScreen.
        /// </summary>
        public static Sprite FlagCloth()
        {
            return Get("bendera_kain", delegate
            {
                const int W = 72, H = 36;
                const float Notch = 10f, Edge = 3f;
                Texture2D t = NewTex(W, H);

                Color fill = new Color32(0xC8, 0x2E, 0x28, 0xFF);
                Color edge = new Color32(0x5A, 0x10, 0x0C, 0xFF);
                float cy = (H - 1) * 0.5f;

                for (int y = 0; y < H; y++)
                {
                    // Tepi kanan masuk ke dalam di tengah tinggi kain (ujung belah).
                    float right = (W - 1) - Notch * (1f - Mathf.Abs(y - cy) / cy);
                    for (int x = 0; x < W; x++)
                    {
                        if (x > right) continue;
                        bool tepi = x < Edge || y < Edge || y >= H - Edge || right - x < Edge * 1.3f;
                        t.SetPixel(x, y, tepi ? edge : fill);
                    }
                }

                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            });
        }

        public static Sprite Button()
        {
            return Get("button", delegate
            {
                return RoundRectTema("button", 7, 2, () => UITheme.ButtonFill, () => UITheme.ButtonBorder,
                                     Tanpa, false);
            });
        }

        public static Sprite ButtonActive()
        {
            return Get("button_active", delegate
            {
                return RoundRectTema("button_active", 7, 2, () => UITheme.ButtonActiveFill, () => UITheme.GoldBorder,
                                     Tanpa, false);
            });
        }

        public static Sprite ButtonDisabled()
        {
            return Get("button_off", delegate
            {
                return RoundRectTema("button_off", 7, 2, () => UITheme.ButtonOffFill, () => UITheme.ButtonOffBorder,
                                     Tanpa, false);
            });
        }

        /// <summary>Bingkai berwarna sesuai tingkat rarity untuk slot item.</summary>
        public static Sprite RarityFrame(Rarity r)
        {
            return Get("rarity_" + (int)r, delegate
            {
                Color border = GameDatabase.RarityColors[(int)r];
                Color fill   = new Color(border.r * 0.16f, border.g * 0.16f, border.b * 0.18f, 0.95f);
                return RoundRect("rarity", 6, 2, fill, border, new Color(0, 0, 0, 0), false);
            });
        }

        /// <summary>Latar bilah HP / EXP.</summary>
        public static Sprite BarTrack()
        {
            return Get("bar_track", delegate
            {
                return RoundRectTema("bar_track", 4, 1, () => UITheme.BarTrack, () => UITheme.BarTrackBorder,
                                     Tanpa, false);
            });
        }

        public static Sprite BarFill()
        {
            return Get("bar_fill", delegate
            {
                return RoundRect("bar_fill", 4, 0, Color.white, Color.white,
                                 new Color(0, 0, 0, 0), false);
            });
        }

        /// <summary>Pita HUD pada arena: gelap transparan tanpa sudut atas.</summary>
        public static Sprite HudStrip()
        {
            return Get("hud_strip", delegate
            {
                return RoundRectTema("hud_strip", 6, 1, () => UITheme.HudFill, () => UITheme.HudBorder,
                                     Tanpa, false);
            });
        }

        /// <summary>Lingkaran putih bertepi halus, misalnya untuk lencana jumlah.</summary>
        public static Sprite Circle()
        {
            return Get("circle", delegate
            {
                const int n = 32;
                Texture2D t = NewTex(n, n);
                t.filterMode = FilterMode.Bilinear;
                float r = n * 0.5f - 0.5f;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Mathf.Sqrt((x - r) * (x - r) + (y - r) * (y - r));
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r + 0.5f - d)));
                    }
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n,
                                     0, SpriteMeshType.FullRect);
            });
        }

        /// <summary>Kotak putih polos untuk isian sederhana.</summary>
        public static Sprite Solid()
        {
            return Get("solid", delegate
            {
                Texture2D t = NewTex(4, 4);
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++) t.SetPixel(x, y, Color.white);
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f,
                                     0, SpriteMeshType.FullRect);
            });
        }
    }
}
