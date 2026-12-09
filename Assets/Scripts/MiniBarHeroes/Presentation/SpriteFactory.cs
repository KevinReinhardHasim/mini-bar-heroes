using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Penyedia sprite pixel art 2D untuk seluruh entitas permainan.
    ///
    /// Sprite dibangkitkan secara prosedural sebagai placeholder sehingga
    /// permainan dapat langsung dijalankan. Bila aset asli hasil kolaborasi
    /// dengan program studi DKV sudah tersedia, cukup letakkan file PNG pada
    /// folder Assets/Resources/Art dengan nama kunci yang sama (lihat konstanta
    /// di bawah) dan sprite tersebut otomatis dipakai menggantikan placeholder.
    /// </summary>
    public static class SpriteFactory
    {
        public const int   Ppu           = 16;
        public const string ResourceRoot = "Art/";

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // ============================================================
        //  Utilitas dasar
        // ============================================================
        static Sprite Get(string key, System.Func<Sprite> builder)
        {
            Sprite s;
            if (Cache.TryGetValue(key, out s) && s != null) return s;

            Sprite fromDisk = Resources.Load<Sprite>(ResourceRoot + key);
            s = fromDisk != null ? fromDisk : builder();
            Cache[key] = s;
            return s;
        }

        /// <summary>
        /// Sprite dari Resources/Art bila ada, atau null. Hasilnya ikut
        /// disimpan, termasuk ketiadaannya, supaya pencarian tidak diulang.
        /// </summary>
        static readonly Dictionary<string, Sprite> Optional = new Dictionary<string, Sprite>();

        static Sprite Find(string key)
        {
            Sprite s;
            if (Optional.TryGetValue(key, out s)) return s;
            s = Resources.Load<Sprite>(ResourceRoot + key);
            Optional[key] = s;
            return s;
        }

        static readonly Dictionary<string, Sprite[]> FrameCache = new Dictionary<string, Sprite[]>();

        /// <summary>
        /// Frame animasi berurutan &lt;key&gt;_&lt;anim&gt;_0, _1, dan seterusnya.
        /// Mengembalikan larik kosong bila animasi itu tidak ada pada aset.
        /// </summary>
        public static Sprite[] Frames(string key, string anim)
        {
            string id = key + "_" + anim;
            Sprite[] f;
            if (FrameCache.TryGetValue(id, out f)) return f;

            List<Sprite> list = new List<Sprite>();
            for (int i = 0; i < 16; i++)
            {
                Sprite s = Find(id + "_" + i);
                if (s == null) break;
                list.Add(s);
            }
            f = list.ToArray();
            FrameCache[id] = f;
            return f;
        }

        static Texture2D NewTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode   = TextureWrapMode.Clamp;
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);
            t.SetPixels32(px);
            return t;
        }

        /// <summary>Menggelapkan warna tanpa mengubah alpha.</summary>
        static Color Sh(Color c, float f)
        {
            return new Color(c.r * f, c.g * f, c.b * f, 1f);
        }

        /// <summary>Mencampur dua warna dan memastikan alpha penuh.</summary>
        static Color Mix(Color a, Color b, float t)
        {
            Color c = Color.Lerp(a, b, t);
            c.a = 1f;
            return c;
        }

        /// <summary>
        /// Penghalusan pixel 2x dengan algoritme Scale2x: setiap piksel menjadi
        /// empat piksel, dan sudutnya ikut warna tetangga bila dua tetangganya
        /// sewarna. Gambar tetap tajam tanpa warna kabur, tetapi kotaknya
        /// setengah ukuran sehingga tampilannya semi pixel.
        ///
        /// Hanya dipakai untuk gambar kode yang kecil; gambar asli beresolusi
        /// tinggi tidak disentuh. Ppu ikut digandakan sehingga ukurannya di
        /// layar tidak berubah.
        /// </summary>
        static Texture2D SemiPixel(Texture2D t, ref float ppu)
        {
            if (t == null || t.width > 64 || t.height > 64) return t;

            int w = t.width, h = t.height;
            Color32[] a = t.GetPixels32();
            Color32[] b = new Color32[w * 2 * h * 2];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 p     = a[y * w + x];
                    Color32 atas  = a[Mathf.Min(h - 1, y + 1) * w + x];
                    Color32 bawah = a[Mathf.Max(0, y - 1) * w + x];
                    Color32 kiri  = a[y * w + Mathf.Max(0, x - 1)];
                    Color32 kanan = a[y * w + Mathf.Min(w - 1, x + 1)];

                    Color32 kiriAtas   = Sama(kiri, atas)   && !Sama(kiri, bawah)  && !Sama(atas, kanan)  ? kiri  : p;
                    Color32 kananAtas  = Sama(atas, kanan)  && !Sama(atas, kiri)   && !Sama(kanan, bawah) ? kanan : p;
                    Color32 kiriBawah  = Sama(bawah, kiri)  && !Sama(bawah, kanan) && !Sama(kiri, atas)   ? kiri  : p;
                    Color32 kananBawah = Sama(kanan, bawah) && !Sama(kanan, atas)  && !Sama(bawah, kiri)  ? kanan : p;

                    int bx = x * 2, by = y * 2, bw = w * 2;
                    b[(by + 1) * bw + bx]     = kiriAtas;
                    b[(by + 1) * bw + bx + 1] = kananAtas;
                    b[by * bw + bx]           = kiriBawah;
                    b[by * bw + bx + 1]       = kananBawah;
                }
            }

            Texture2D hasil = new Texture2D(w * 2, h * 2, TextureFormat.RGBA32, false);
            hasil.filterMode = FilterMode.Point;
            hasil.wrapMode   = TextureWrapMode.Clamp;
            hasil.SetPixels32(b);
            ppu *= 2f;
            return hasil;
        }

        static bool Sama(Color32 a, Color32 b)
        {
            return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
        }

        static Sprite Finish(Texture2D t, float ppu)
        {
            t = SemiPixel(t, ref ppu);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height),
                                 new Vector2(0.5f, 0f), ppu, 0, SpriteMeshType.FullRect);
        }

        static Sprite FinishCentered(Texture2D t, float ppu)
        {
            t = SemiPixel(t, ref ppu);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height),
                                 new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Membangun tekstur dari peta karakter (baris paling atas lebih dulu).</summary>
        static Texture2D FromArt(string[] rows, Dictionary<char, Color> palette)
        {
            int h = rows.Length;
            int w = 0;
            for (int i = 0; i < h; i++) w = Mathf.Max(w, rows[i].Length);

            Texture2D t = NewTex(w, h);
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];    // balik agar baris pertama ada di atas
                for (int x = 0; x < row.Length; x++)
                {
                    char c = row[x];
                    Color col;
                    if (c != '.' && palette.TryGetValue(c, out col))
                        t.SetPixel(x, y, col);
                }
            }
            return t;
        }

        // ============================================================
        //  Sprite serba guna
        // ============================================================

        /// <summary>Kotak putih 1x1 - dipakai untuk seluruh elemen UI berwarna.</summary>
        public static Sprite White()
        {
            return Get("white", delegate
            {
                Texture2D t = NewTex(4, 4);
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++) t.SetPixel(x, y, Color.white);
                return FinishCentered(t, 4f);
            });
        }

        /// <summary>Lingkaran penuh - dipakai untuk proyektil sihir dan efek.</summary>
        public static Sprite Circle(int size, Color color, string key)
        {
            return Get("circle_" + key + "_" + size, delegate
            {
                Texture2D t = NewTex(size, size);
                float r = size * 0.5f - 0.2f;
                Vector2 c = new Vector2(size * 0.5f - 0.5f, size * 0.5f - 0.5f);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), c);
                        if (d <= r)
                        {
                            float k = 1f - d / Mathf.Max(0.01f, r);
                            t.SetPixel(x, y, Mix(color, Color.white, k * 0.45f));
                        }
                    }
                return FinishCentered(t, Ppu);
            });
        }

        // ============================================================
        //  Pahlawan
        // ============================================================
        static readonly string[] HeroArt =
        {
            "....HHHH....",
            "...HHHHHH...",
            "...HSSSSH...",
            "...HSEESH...",
            "...HSSSSH...",
            "....SSSS....",
            "...TBBBBT...",
            "..TBBBBBBT..",
            "..SBBBBBBS..",
            "..SBBBBBBS..",
            "...BBBBBB...",
            "...BB..BB...",
            "...BB..BB...",
            "...LL..LL...",
            "...LL..LL...",
            "..LLL..LLL.."
        };

        /// <summary>
        /// True bila sprite pahlawan masih memakai gambar placeholder buatan
        /// kode. Bila aset asli sudah tersedia di Resources, senjata terpisah
        /// tidak digambar karena biasanya sudah menyatu pada ilustrasinya.
        /// </summary>
        public static bool UsesPlaceholderHero(HeroClass k)
        {
            return Resources.Load<Sprite>(ResourceRoot + "hero_" + k) == null;
        }

        /// <summary>Kunci gambar pahlawan, sekaligus awalan nama frame animasinya.</summary>
        public static string HeroKey(HeroClass k) { return "hero_" + k; }

        /// <summary>Potret wajah pahlawan untuk tab menu; cadangannya gambar badan.</summary>
        public static Sprite Portrait(HeroClass k)
        {
            Sprite s = Find("potret_" + k);
            return s != null ? s : Hero(k);
        }

        /// <summary>Gambar full render pahlawan untuk kartu jendela Pahlawan; cadangannya gambar badan.</summary>
        public static Sprite FullRender(HeroClass k)
        {
            Sprite s = Find("full_" + k);
            return s != null ? s : Hero(k);
        }

        /// <summary>Efek tebasan senjata pahlawan, atau null bila tidak ada.</summary>
        public static Sprite Slash(HeroClass k) { return Find("fx_tebasan_" + k); }

        public static Sprite Hero(HeroClass k)
        {
            return Get("hero_" + k, delegate
            {
                Color body = GameDatabase.Hero(k).Tint;
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'H', Sh(body, 0.45f) },
                    { 'S', new Color(0.98f, 0.80f, 0.63f) },
                    { 'E', new Color(0.10f, 0.10f, 0.15f) },
                    { 'B', body },
                    { 'T', Sh(body, 0.72f) },
                    { 'L', new Color(0.24f, 0.22f, 0.28f) }
                };
                return Finish(FromArt(HeroArt, pal), Ppu);
            });
        }

        // ============================================================
        //  Musuh reguler - 2 kelas x 2 varian warna (Tabel 3.4)
        // ============================================================
        static readonly string[] EnemyMeleeArt =
        {
            "...MMMM...",
            "..MMMMMM..",
            "..MSSSSM..",
            "..MSEESM..",
            "...SSSS...",
            "..UUUUUU..",
            ".UUUUUUUU.",
            ".SUUUUUUS.",
            "..UUUUUU..",
            "..UU..UU..",
            "..UU..UU..",
            "..LL..LL..",
            "..LL..LL..",
            ".LLL..LLL."
        };

        static readonly string[] EnemyRangedArt =
        {
            "...MMMM...",
            "..MMMMMM..",
            "..MSSSSM..",
            "..MSEESM..",
            "...SSSS...",
            "..UUUUUU..",
            ".UUUUUUUU.",
            ".SUUUUUUS.",
            "..UUUUUU..",
            "...UUUU...",
            "..UU..UU..",
            "..LL..LL..",
            "..LL..LL..",
            ".LLL..LLL."
        };

        /// <summary>Warna seragam empat variasi musuh reguler.</summary>
        public static Color EnemyUniform(EnemyClass cls, int variant)
        {
            if (cls == EnemyClass.Melee)
                return variant == 0 ? new Color(0.62f, 0.24f, 0.24f)   // seragam merah tua
                                    : new Color(0.35f, 0.33f, 0.55f);  // seragam biru tua
            return variant == 0 ? new Color(0.30f, 0.48f, 0.34f)       // seragam hijau tua
                                : new Color(0.58f, 0.48f, 0.22f);      // seragam coklat emas
        }

        /// <summary>
        /// Kunci gambar asli musuh reguler suatu babak, misalnya enemy_Melee_d1.
        /// Babak yang belum punya gambar sendiri meminjam gambar babak lain.
        /// Mengembalikan null bila tidak ada gambar asli sama sekali.
        /// </summary>
        public static string EnemyArtKey(EnemyClass cls, int dungeon)
        {
            string key = "enemy_" + cls + "_d" + Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount);
            if (Find(key) != null) return key;
            for (int d = 1; d <= GameConfig.DungeonCount; d++)
                if (Find("enemy_" + cls + "_d" + d) != null) return "enemy_" + cls + "_d" + d;
            return null;
        }

        /// <summary>Gambar musuh reguler: gambar asli babaknya, atau placeholder per varian.</summary>
        public static Sprite Enemy(EnemyClass cls, int variant, int dungeon)
        {
            string key = EnemyArtKey(cls, dungeon);
            return key != null ? Find(key) : Enemy(cls, variant);
        }

        public static Sprite Enemy(EnemyClass cls, int variant)
        {
            return Get("enemy_" + cls + "_" + variant, delegate
            {
                Color uni = EnemyUniform(cls, variant);
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'M', Sh(uni, 0.55f) },
                    { 'S', new Color(0.94f, 0.78f, 0.64f) },
                    { 'E', new Color(0.12f, 0.08f, 0.08f) },
                    { 'U', uni },
                    { 'L', new Color(0.20f, 0.18f, 0.22f) }
                };
                string[] art = cls == EnemyClass.Melee ? EnemyMeleeArt : EnemyRangedArt;
                return Finish(FromArt(art, pal), Ppu);
            });
        }

        // ============================================================
        //  Bos - satu tipe mekanik, tiga skin era (bagian 3.1.2.2 D)
        // ============================================================
        static readonly string[] BossArt =
        {
            ".....CCCCCC.....",
            "....CCCCCCCC....",
            "...CCCCCCCCCC...",
            "....MSSSSSSM....",
            "....MSEEEESM....",
            "....MSSSSSSM....",
            ".....SSSSSS.....",
            "...AABBBBBBAA...",
            "..AABBBBBBBBAA..",
            "..ABBBBBBBBBBA..",
            "..SBBBBBBBBBBS..",
            "..SBBBBBBBBBBS..",
            "...BBBBBBBBBB...",
            "...BBBB..BBBB...",
            "...BBBB..BBBB...",
            "...LLLL..LLLL...",
            "...LLLL..LLLL...",
            "..LLLLL..LLLLL..",
            ".LLLLLL..LLLLLL."
        };

        /// <summary>Warna khas bos placeholder untuk tiap babak.</summary>
        public static Color BossTheme(int dungeon)
        {
            switch (Mathf.Clamp(dungeon, 1, 3))
            {
                case 1:  return new Color(0.72f, 0.20f, 0.22f);   // Babak 1 - merah anggur
                case 2:  return new Color(0.90f, 0.55f, 0.15f);   // Babak 2 - jingga
                default: return new Color(0.85f, 0.85f, 0.90f);   // Babak 3 - putih perak
            }
        }

        /// <summary>
        /// Kunci gambar asli bos suatu babak. Bos yang belum punya gambar
        /// meminjam gambar bos babak 1 (atau babak lain yang tersedia).
        /// Mengembalikan null bila tidak ada gambar bos asli sama sekali.
        /// </summary>
        public static string BossArtKey(int dungeon)
        {
            string key = "boss_" + Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount);
            if (Find(key) != null) return key;
            for (int d = 1; d <= GameConfig.DungeonCount; d++)
                if (Find("boss_" + d) != null) return "boss_" + d;
            return null;
        }

        /// <summary>
        /// Gambar Mr Rius, bos rahasia easter egg GameDev (2026-12-02):
        /// boss_rius.png beserta frame boss_rius_attack_* dan boss_rius_ultimate_*.
        /// Bila berkasnya tidak ada, dipinjam gambar bos Babak 3.
        /// </summary>
        public static Sprite BossRius()
        {
            Sprite s = Find(GameConfig.MrRiusArt);
            return s != null ? s : Boss(GameConfig.DungeonCount);
        }

        /// <summary>
        /// Uji alfa (2026-12-06): ikon Penghargaan GameDev UNTAR, yaitu Batu Segel
        /// GameDev dalam cincin emas berpita (Resources/Art/award_gamedev).
        /// Bila berkasnya tidak ada, dipakai ikon Batu Segel GameDev.
        /// </summary>
        public static Sprite PenghargaanGameDev()
        {
            Sprite s = Find("award_gamedev");
            return s != null ? s : SealStoneIcon(SealStone.GameDev);
        }

        /// <summary>Gambar apa pun di Resources/Art menurut namanya (tanpa .png), atau null.</summary>
        public static Sprite Art(string key)
        {
            return string.IsNullOrEmpty(key) ? null : Find(key);
        }

        public static Sprite Boss(int dungeon)
        {
            string art = BossArtKey(dungeon);
            if (art != null) return Find(art);

            return Get("boss_" + dungeon, delegate
            {
                Color main = BossTheme(dungeon);
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'C', Sh(main, 0.75f) },
                    { 'M', Sh(main, 0.45f) },
                    { 'S', new Color(0.92f, 0.76f, 0.62f) },
                    { 'E', new Color(0.95f, 0.25f, 0.20f) },
                    { 'A', Sh(main, 0.60f) },
                    { 'B', main },
                    { 'L', new Color(0.18f, 0.16f, 0.20f) }
                };
                return Finish(FromArt(BossArt, pal), Ppu);
            });
        }

        // ============================================================
        //  Senjata
        // ============================================================
        public static Sprite Weapon(HeroClass k)
        {
            return Get("weapon_" + k, delegate
            {
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'B', new Color(0.85f, 0.87f, 0.92f) },   // bilah
                    { 'G', new Color(0.55f, 0.38f, 0.20f) },   // gagang
                    { 'S', new Color(0.95f, 0.78f, 0.30f) }    // hiasan emas
                };

                string[] art;
                if (k == HeroClass.Thrower)          // tombak Kanjeng Kyai Pleret
                    art = new[] { ".B.", "BBB", ".S.", ".G.", ".G.", ".G.", ".G.", ".G.", ".G." };
                else if (k == HeroClass.Warrior)     // golok Ciomas
                    art = new[] { "..B", ".BB", ".BB", ".B.", ".B.", "BB.", "B..", "G..", "G.." };
                else                                 // parang kelewang
                    art = new[] { ".B.", ".B.", ".B.", ".B.", ".B.", ".B.", "BBB", ".G.", ".G." };

                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        public static Sprite EnemyWeapon(EnemyClass cls)
        {
            return Get("enemyweapon_" + cls, delegate
            {
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'B', new Color(0.72f, 0.74f, 0.80f) },
                    { 'G', new Color(0.40f, 0.28f, 0.18f) },
                    { 'W', new Color(0.38f, 0.26f, 0.15f) },
                    { 'S', new Color(0.90f, 0.88f, 0.60f) }
                };
                string[] art = cls == EnemyClass.Melee
                    ? new[] { ".B.", ".B.", ".B.", ".B.", "BBB", ".G." }
                    : new[] { "WS.", "W.S", "W.S", "W.S", "WS.", "..." };
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        // ============================================================
        //  Proyektil
        // ============================================================
        /// <summary>Tombak lemparan Sultan Agung, mata tombak menghadap kanan.</summary>
        public static Sprite Spear()
        {
            return Get("proj_spear", delegate
            {
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'S', new Color(0.90f, 0.92f, 0.96f) },   // mata tombak
                    { 'W', new Color(0.52f, 0.36f, 0.20f) },   // gagang kayu
                    { 'F', new Color(0.95f, 0.78f, 0.30f) }    // hiasan emas
                };
                string[] art = { "..........FS..", "WWWWWWWWWWFSSS", "..........FS.." };
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        public static Sprite Bolt()
        {
            return Get("proj_bolt", delegate
            {
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'D', new Color(0.30f, 0.28f, 0.32f) },
                    { 'S', new Color(0.75f, 0.72f, 0.70f) }
                };
                string[] art = { ".DDDDS", "DDDDSS", ".DDDDS" };
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        public static Sprite Blast()    { return Circle(24, new Color(1f, 0.35f, 0.25f), "blast"); }

        // ============================================================
        //  Ikon objek (Peti Harta, permata, perlengkapan)
        // ============================================================
        public static Sprite Chest(ChestType type)
        {
            return Get("chest_" + type, delegate
            {
                Color wood = type == ChestType.Bos
                    ? new Color(0.85f, 0.68f, 0.25f)
                    : new Color(0.55f, 0.36f, 0.20f);
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'W', wood },
                    { 'D', Sh(wood, 0.6f) },
                    { 'M', new Color(0.92f, 0.85f, 0.40f) },
                    { 'K', new Color(0.30f, 0.24f, 0.16f) }
                };
                string[] art =
                {
                    "..DDDDDD..",
                    ".DWWWWWWD.",
                    "DWWWWWWWWD",
                    "DWWWMMWWWD",
                    "DDDDMMDDDD",
                    "DWWWMMWWWD",
                    "DWWWWWWWWD",
                    "DWWWWWWWWD",
                    "KKKKKKKKKK"
                };
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        /// <summary>
        /// Ikon sebuah skill. Diambil dari Assets/Resources/Art/skill_&lt;id&gt;
        /// bila tersedia, misalnya skill_warrior_charge. Selama aset belum ada,
        /// dipakai lambang sementara berwarna khas kelas pemiliknya.
        /// </summary>
        public static Sprite SkillIcon(SkillDef def)
        {
            if (def == null) return White();

            return Get("skill_" + def.Id, delegate
            {
                Color c = GameDatabase.Hero(def.Owner).Tint;
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'A', c },
                    { 'B', Mix(c, Color.white, 0.55f) },
                    { 'C', Sh(c, 0.45f) }
                };
                string[] art =
                {
                    "..CCCC..",
                    ".CBBBBC.",
                    "CBAABBBC",
                    "CBAAAABC",
                    "CBAAAABC",
                    "CBBBAABC",
                    ".CBBBBC.",
                    "..CCCC.."
                };
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        public static Sprite Gem(GemType g)
        {
            return Get("gem_" + g, delegate
            {
                Color c = GameDatabase.GemColors[(int)g];
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'A', c },
                    { 'B', Mix(c, Color.white, 0.45f) },
                    { 'C', Sh(c, 0.6f) }
                };
                string[] art =
                {
                    "...BB...",
                    "..BAAB..",
                    ".BAAAAB.",
                    "BAAAAAAB",
                    "CAAAAAAC",
                    ".CAAAAC.",
                    "..CAAC..",
                    "...CC..."
                };
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        /// <summary>
        /// Ikon Batu Segel. Sejak 2026-11-11 dipakai gambar dari perancang visual
        /// (Drive "Segel 1-3", disimpan sebagai seal_Fajar/Senja/Purnama.png:
        /// Segel 1 untuk Babak 1 dan seterusnya); gambar piksel di bawah ini
        /// hanya cadangan bila berkasnya tidak ada.
        /// </summary>
        public static Sprite SealStoneIcon(SealStone s)
        {
            return Get("seal_" + s, delegate
            {
                Color[] cols =
                {
                    new Color(1.00f, 0.72f, 0.35f),   // Fajar
                    new Color(0.85f, 0.40f, 0.55f),   // Senja
                    new Color(0.75f, 0.82f, 1.00f)    // Purnama
                };
                Color c = cols[Mathf.Clamp((int)s, 0, 2)];
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'A', c },
                    { 'B', Mix(c, Color.white, 0.5f) },
                    { 'C', Sh(c, 0.55f) }
                };
                string[] art =
                {
                    ".CCCCC.",
                    "CABBBAC",
                    "CABBBAC",
                    "CAABAAC",
                    "CAAAAAC",
                    "CAAAAAC",
                    ".CCCCC."
                };
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        public static Sprite EquipIcon(EquipSlot slot, HeroClass k)
        {
            return Get("equip_" + slot + "_" + k, delegate
            {
                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'B', new Color(0.85f, 0.87f, 0.92f) },
                    { 'G', new Color(0.55f, 0.38f, 0.20f) },
                    { 'W', new Color(0.42f, 0.28f, 0.16f) },
                    { 'S', new Color(0.95f, 0.92f, 0.55f) },
                    { 'M', new Color(0.60f, 0.42f, 0.95f) },
                    { 'C', new Color(0.55f, 0.60f, 0.72f) },
                    { 'T', new Color(0.40f, 0.55f, 0.85f) },
                    { 'L', new Color(0.45f, 0.32f, 0.22f) }
                };

                string[] art;
                switch (slot)
                {
                    case EquipSlot.Senjata:
                        if (k == HeroClass.Thrower)          // tombak Kanjeng Kyai Pleret
                            art = new[] { ".....BB", "....BBB", "...SB..", "..G....", ".G.....", "G......", "......." };
                        else if (k == HeroClass.Warrior)     // golok Ciomas
                            art = new[] { "......B", ".....BB", "....BB.", "...BB..", "..BB...", ".G.....", "G......" };
                        else                                 // parang kelewang dan perisai
                            art = new[] { "CC...B.", "CCC..B.", "CSC..B.", "CCC..B.", "CCC.BB.", ".C..G..", "....G.." };
                        break;

                    case EquipSlot.PelindungKepala:
                        art = new[] { "..CCC..", ".CCCCC.", "CCCCCCC", "CC...CC", "CC...CC", ".......", "......." };
                        break;

                    case EquipSlot.Baju:
                        art = new[] { ".TT.TT.", "TTTTTTT", "TTTTTTT", "TTTTTTT", ".TTTTT.", ".TT.TT.", "......." };
                        break;

                    case EquipSlot.SarungTangan:
                        art = new[] { ".L.L.L.", "LLLLLLL", "LLLLLLL", "LLLLLL.", ".LLLL..", ".......", "......." };
                        break;

                    default: // Sepatu
                        art = new[] { ".LL....", ".LL....", ".LL....", ".LLLL..", ".LLLLLL", "LLLLLLL", "......." };
                        break;
                }
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        /// <summary>
        /// Ubin ikon perlengkapan bergambar asli untuk satu tingkat kelangkaan
        /// (Umum = tingkat 1 sampai Legenda = tingkat 5), misalnya
        /// equip_Senjata_Thrower_3 atau equip_PelindungKepala_5. Senjata berbeda
        /// tiap kelas, perlengkapan lain sama untuk ketiga pahlawan. Mengembalikan
        /// null bila ubinnya belum ada.
        /// </summary>
        public static Sprite EquipTile(EquipSlot slot, HeroClass k, Rarity r)
        {
            int t = (int)r + 1;
            return slot == EquipSlot.Senjata ? Find("equip_" + slot + "_" + k + "_" + t)
                                             : Find("equip_" + slot + "_" + t);
        }

        /// <summary>Ubin Batu Magis bergambar asli, misalnya gem_Nilam_2, atau null.</summary>
        public static Sprite GemTile(GemType g, Rarity r)
        {
            return Find("gem_" + g + "_" + ((int)r + 1));
        }

        /// <summary>Ubin Batu Magis bila ada, atau lambang permata buatan kode.</summary>
        public static Sprite GemIcon(GemType g, Rarity r)
        {
            Sprite s = GemTile(g, r);
            return s != null ? s : Gem(g);
        }

        /// <summary>Koin Stuiver untuk jumlah emas, atau lingkaran emas bila belum ada.</summary>
        public static Sprite CoinIcon()
        {
            Sprite s = Find("ui_emas");
            return s != null ? s : Circle(10, UITheme.Gold, "koin");
        }

        /// <summary>Bola pengalaman, atau lingkaran biru bila belum ada.</summary>
        public static Sprite ExpIcon()
        {
            Sprite s = Find("ui_pengalaman");
            return s != null ? s : Circle(10, UITheme.BarExp, "pengalaman");
        }

        /// <summary>Logo utama "Mini Bar Heroes: War of Batavia", atau null.</summary>
        public static Sprite MainLogo() { return Find("logo_utama"); }

        // ============================================================
        //  Latar belakang & lantai per tema dungeon
        // ============================================================

        /// <summary>
        /// Panorama latar belakang satu dungeon, dimuat dari
        /// Assets/Resources/Art/bg_1, bg_2, atau bg_3. Mengembalikan null bila
        /// aset belum tersedia, sehingga arena memakai lapisan prosedural.
        /// </summary>

        // ============================================================
        //  Ikon antarmuka
        // ============================================================
        /// <summary>
        /// Lambang kecil untuk tombol menu dan tab. Seluruhnya dapat ditimpa
        /// dengan aset dari tim visual: cukup taruh berkas bernama
        /// Assets/Resources/Art/ikon_&lt;nama&gt;.png, misalnya ikon_Pahlawan.png.
        /// </summary>
        public static Sprite Ui(UiIcon icon)
        {
            string key = "ikon_" + icon;
            return Get(key, delegate
            {
                Color c;
                string[] art;
                switch (icon)
                {
                    case UiIcon.Pahlawan:
                        c = new Color32(0xF2, 0xD9, 0xA8, 0xFF);
                        art = new[]
                        {
                            "..CCCC..",
                            ".CAAAAC.",
                            ".CABBAC.",
                            ".CAAAAC.",
                            "..CAAC..",
                            ".CAAAAC.",
                            "CAAAAAAC",
                            "CAAAAAAC"
                        };
                        break;
                    case UiIcon.Status:
                        c = new Color32(0x7E, 0xC8, 0xF0, 0xFF);
                        art = new[]
                        {
                            "......AA",
                            "......AA",
                            "...AA.AA",
                            "...AA.AA",
                            "AA.AA.AA",
                            "AA.AA.AA",
                            "AA.AA.AA",
                            "CCCCCCCC"
                        };
                        break;
                    case UiIcon.Portal:
                        c = new Color32(0x7B, 0xD0, 0x8A, 0xFF);
                        art = new[]
                        {
                            ".AAAAA..",
                            ".ABBBA..",
                            ".AAAAA..",
                            ".A......",
                            ".A......",
                            ".A......",
                            "CCCCCCCC",
                            "........"
                        };
                        break;
                    case UiIcon.Kubus:
                        c = new Color32(0xB9, 0x7C, 0xE8, 0xFF);
                        art = new[]
                        {
                            "..AAAA..",
                            ".ABBBBA.",
                            "ABBBBBBA",
                            "AAAAAAAA",
                            "ACCCCCCA",
                            "ACCCCCCA",
                            ".ACCCCA.",
                            "..AAAA.."
                        };
                        break;
                    case UiIcon.Pengaturan:
                        c = new Color32(0xC9, 0xC3, 0xD8, 0xFF);
                        art = new[]
                        {
                            "..A..A..",
                            ".AAAAAA.",
                            "AAACCAAA",
                            ".ACCCCA.",
                            ".ACCCCA.",
                            "AAACCAAA",
                            ".AAAAAA.",
                            "..A..A.."
                        };
                        break;
                    case UiIcon.PanahKiri:
                        c = new Color32(0xE0, 0xB2, 0x3C, 0xFF);
                        art = new[]
                        {
                            "....A...",
                            "...AA...",
                            "..AAA...",
                            ".AAAA...",
                            ".AAAA...",
                            "..AAA...",
                            "...AA...",
                            "....A..."
                        };
                        break;
                    case UiIcon.PanahKanan:
                        c = new Color32(0xE0, 0xB2, 0x3C, 0xFF);
                        art = new[]
                        {
                            "...A....",
                            "...AA...",
                            "...AAA..",
                            "...AAAA.",
                            "...AAAA.",
                            "...AAA..",
                            "...AA...",
                            "...A...."
                        };
                        break;
                    case UiIcon.Tutup:
                        c = new Color32(0xE0, 0x7A, 0x6A, 0xFF);
                        art = new[]
                        {
                            "AA....AA",
                            "AAA..AAA",
                            ".AAAAAA.",
                            "..AAAA..",
                            "..AAAA..",
                            ".AAAAAA.",
                            "AAA..AAA",
                            "AA....AA"
                        };
                        break;
                    case UiIcon.Inventaris:
                        c = new Color32(0xC7, 0x9A, 0x5B, 0xFF);
                        art = new[]
                        {
                            "..A..A..",
                            ".AAAAAA.",
                            "AAAAAAAA",
                            "ABBBBBBA",
                            "ABBBBBBA",
                            "ABBBBBBA",
                            "AAAAAAAA",
                            ".AAAAAA."
                        };
                        break;
                    case UiIcon.Formasi:
                        c = new Color32(0xF2, 0xC2, 0x4B, 0xFF);
                        art = new[]
                        {
                            "......AA",
                            "......AA",
                            "...AA...",
                            "...AA...",
                            "AA......",
                            "AA......",
                            "........",
                            "CCCCCCCC"
                        };
                        break;
                    case UiIcon.Semua:
                        c = new Color32(0xC9, 0xC3, 0xD8, 0xFF);
                        art = new[]
                        {
                            "AAA.AAA.",
                            "AAA.AAA.",
                            "AAA.AAA.",
                            "........",
                            "AAA.AAA.",
                            "AAA.AAA.",
                            "AAA.AAA.",
                            "........"
                        };
                        break;
                    case UiIcon.Senjata:
                        c = new Color32(0xD8, 0xDC, 0xE6, 0xFF);
                        art = new[]
                        {
                            "......AA",
                            ".....AAA",
                            "....AAA.",
                            "...AAA..",
                            ".CAAA...",
                            ".CCA....",
                            "CC......",
                            "C......."
                        };
                        break;
                    case UiIcon.Pelindung:
                        c = new Color32(0x8F, 0xA8, 0xC8, 0xFF);
                        art = new[]
                        {
                            "AAAAAAAA",
                            "ABBBBBBA",
                            "ABBBBBBA",
                            "ABBBBBBA",
                            ".ABBBBA.",
                            "..ABBA..",
                            "...AA...",
                            "........"
                        };
                        break;
                    case UiIcon.Buku:
                        // Buku bersampul merah bata dengan lambang emas (2026-12-02).
                        c = new Color32(0xE0, 0x7A, 0x5C, 0xFF);
                        art = new[]
                        {
                            ".CCCCCC.",
                            "CAAAAAAC",
                            "CAABBAAC",
                            "CABAABAC",
                            "CAABBAAC",
                            "CAAAAAAC",
                            "CBBBBBBC",
                            ".CCCCCC."
                        };
                        break;
                    case UiIcon.Permata:
                        c = new Color32(0xB9, 0x7C, 0xE8, 0xFF);
                        art = new[]
                        {
                            "..CCCC..",
                            ".CBBBBC.",
                            "CBAAAABC",
                            "CBAAAABC",
                            ".CBAABC.",
                            "..CBBC..",
                            "...CC...",
                            "........"
                        };
                        break;
                    case UiIcon.Kunci:
                        c = new Color32(0xF2, 0xC2, 0x4B, 0xFF);
                        art = new[]
                        {
                            ".AAA....",
                            "A..CA...",
                            "A..CA...",
                            ".AAA....",
                            "..A.....",
                            "..AAA...",
                            "..A.....",
                            "..AAA..."
                        };
                        break;
                    case UiIcon.Tingkat:
                        c = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
                        art = new[]
                        {
                            "...AA...",
                            "..AAAA..",
                            ".AAAAAA.",
                            "AAAAAAAA",
                            ".AAAAAA.",
                            "..AAAA..",
                            "...AA...",
                            "........"
                        };
                        break;
                    case UiIcon.UrutJenis:
                        c = new Color32(0xC9, 0xC3, 0xD8, 0xFF);
                        art = new[]
                        {
                            "AA.AAAAA",
                            "........",
                            "AA.AAAAA",
                            "........",
                            "AA.AAAAA",
                            "........",
                            "AA.AAAAA",
                            "........"
                        };
                        break;
                    case UiIcon.UrutBaru:
                        c = new Color32(0x7E, 0xC8, 0xF0, 0xFF);
                        art = new[]
                        {
                            ".CCCCC..",
                            "CAAAAAC.",
                            "CAABAAC.",
                            "CAABAAC.",
                            "CAABBAC.",
                            "CAAAAAC.",
                            ".CCCCC..",
                            "........"
                        };
                        break;
                    case UiIcon.Mudah:
                        c = new Color32(0x7B, 0xD0, 0x8A, 0xFF);
                        art = new[]
                        {
                            "........",
                            "........",
                            "...AA...",
                            "...AA...",
                            "...AA...",
                            "........",
                            "........",
                            "........"
                        };
                        break;
                    case UiIcon.Sedang:
                        c = new Color32(0xF2, 0xC2, 0x4B, 0xFF);
                        art = new[]
                        {
                            "........",
                            "........",
                            ".AA..AA.",
                            ".AA..AA.",
                            ".AA..AA.",
                            "........",
                            "........",
                            "........"
                        };
                        break;
                    case UiIcon.Sulit:
                        c = new Color32(0xE0, 0x7A, 0x6A, 0xFF);
                        art = new[]
                        {
                            "........",
                            "........",
                            "AA.AA.AA",
                            "AA.AA.AA",
                            "AA.AA.AA",
                            "........",
                            "........",
                            "........"
                        };
                        break;
                    case UiIcon.Umum:
                        c = new Color32(0xC9, 0xC3, 0xD8, 0xFF);
                        art = new[]
                        {
                            "........",
                            "CCCCCCCC",
                            "..AA....",
                            "........",
                            "CCCCCCCC",
                            ".....AA.",
                            "........",
                            "........"
                        };
                        break;
                    case UiIcon.Grafik:
                        c = new Color32(0x7E, 0xC8, 0xF0, 0xFF);
                        art = new[]
                        {
                            "AAAAAAAA",
                            "ABBBBBBA",
                            "ABBBBBBA",
                            "ABBBBBBA",
                            "AAAAAAAA",
                            "...AA...",
                            "...AA...",
                            ".AAAAAA."
                        };
                        break;
                    case UiIcon.Suara:
                        c = new Color32(0xF2, 0xC2, 0x4B, 0xFF);
                        art = new[]
                        {
                            "....AA..",
                            "...AAA..",
                            ".AAAAA.C",
                            "AAAAAA.C",
                            "AAAAAA.C",
                            ".AAAAA.C",
                            "...AAA..",
                            "....AA.."
                        };
                        break;
                    default:
                        c = new Color32(0xC9, 0xC3, 0xD8, 0xFF);
                        art = new[]
                        {
                            "........",
                            "........",
                            "........",
                            "AA.AA.AA",
                            "AA.AA.AA",
                            "........",
                            "........",
                            "........"
                        };
                        break;
                }

                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'A', c },
                    { 'B', Mix(c, Color.white, 0.55f) },
                    { 'C', Sh(c, 0.45f) }
                };
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        // ============================================================
        //  Ikon mode Cube
        // ============================================================
        /// <summary>
        /// Ikon kecil untuk pemilih mode Cube. Dapat ditimpa dengan aset
        /// Assets/Resources/Art/cube_0.png sampai cube_3.png.
        /// </summary>
        public static Sprite CubeModeIcon(int mode)
        {
            int m = Mathf.Clamp(mode, 0, 3);
            return Get("cube_" + m, delegate
            {
                Color c;
                string[] art;

                switch (m)
                {
                    case 0:   // Synthesis: dua kepingan menyatu ke atas
                        c = new Color32(0x7E, 0xC8, 0xF0, 0xFF);
                        art = new[]
                        {
                            "...AA...",
                            "..AAAA..",
                            ".AAAAAA.",
                            "...BB...",
                            "...BB...",
                            ".CC..CC.",
                            "CCC..CCC",
                            "CCC..CCC"
                        };
                        break;

                    case 1:   // Alchemy: keping Gold
                        c = new Color32(0xF2, 0xC2, 0x4B, 0xFF);
                        art = new[]
                        {
                            "..CCCC..",
                            ".CAAAAC.",
                            "CAABBAAC",
                            "CABBBBAC",
                            "CABBBBAC",
                            "CAABBAAC",
                            ".CAAAAC.",
                            "..CCCC.."
                        };
                        break;

                    case 2:   // Decoration: permata bersudut
                        c = new Color32(0xB9, 0x7C, 0xE8, 0xFF);
                        art = new[]
                        {
                            "..CCCC..",
                            ".CBBBBC.",
                            "CBAAAABC",
                            "CBAAAABC",
                            ".CBAABC.",
                            "..CBBC..",
                            "...CC...",
                            "........"
                        };
                        break;

                    default:  // Removal: palu pelepas
                        c = new Color32(0xE0, 0x7A, 0x6A, 0xFF);
                        art = new[]
                        {
                            "CCCCC...",
                            "CAAAAC..",
                            "CAABBAC.",
                            "CCCCCBC.",
                            "...CBBC.",
                            "...CBC..",
                            "..CBC...",
                            "..CC...."
                        };
                        break;
                }

                Dictionary<char, Color> pal = new Dictionary<char, Color>
                {
                    { 'A', c },
                    { 'B', Mix(c, Color.white, 0.55f) },
                    { 'C', Sh(c, 0.42f) }
                };
                return FinishCentered(FromArt(art, pal), Ppu);
            });
        }

        // ============================================================
        //  Peta Portal
        // ============================================================
        /// <summary>
        /// Posisi relatif simpul stage ke-index (0..9) pada peta, dalam satuan
        /// 0..1. Dipakai bersama oleh penggambar peta dan layar Portal supaya
        /// jalur yang tergambar selalu melewati simpulnya.
        /// </summary>
        public static Vector2 MapNodeUv(int index)
        {
            // Peta tegak: tahap pertama di bawah, tahap bos di paling atas, dan
            // jalurnya berkelok ke kiri dan ke kanan seperti acuan Taskbar Heroes.
            float i = Mathf.Clamp(index, 0, GameConfig.StagesPerDungeon - 1);
            float v = 0.06f + 0.86f * (i / (GameConfig.StagesPerDungeon - 1));
            float u = 0.50f + 0.28f * Mathf.Sin(i * 0.9f + 0.4f);
            return new Vector2(u, v);
        }

        /// <summary>
        /// Letak kesepuluh simpul tahap di atas jalan yang tergambar pada Map 1-3
        /// dari perancang visual (Drive, 2026-11-09), dalam satuan 0..1 dari kiri
        /// bawah gambar. Tahap 1 di ujung bawah jalan dan tahap bos di bangunan
        /// paling atas. Jarak antarsimpul cukup untuk simpul aktif yang bercincin
        /// emas (lihat MiniBarHeroesValidator).
        /// </summary>
        static readonly Vector2[][] ArtMapNodeUv =
        {
            new[] {   // Babak 1 - Benteng Holandia: jalan setapak naik ke gerbang benteng
                new Vector2(0.470f, 0.070f), new Vector2(0.440f, 0.170f), new Vector2(0.570f, 0.270f),
                new Vector2(0.560f, 0.370f), new Vector2(0.470f, 0.460f), new Vector2(0.380f, 0.530f),
                new Vector2(0.470f, 0.600f), new Vector2(0.520f, 0.690f), new Vector2(0.480f, 0.780f),
                new Vector2(0.480f, 0.895f)
            },
            new[] {   // Babak 2 - Teluk Banten: jalan pasir menyusuri teluk ke kastel
                new Vector2(0.164f, 0.073f), new Vector2(0.229f, 0.194f), new Vector2(0.429f, 0.223f),
                new Vector2(0.600f, 0.274f), new Vector2(0.529f, 0.375f), new Vector2(0.736f, 0.462f),
                new Vector2(0.857f, 0.543f), new Vector2(0.786f, 0.677f), new Vector2(0.543f, 0.785f),
                new Vector2(0.514f, 0.892f)
            },
            new[] {   // Babak 3 - Pejongkoran: jalan berkelok di antara perkampungan
                new Vector2(0.786f, 0.133f), new Vector2(0.471f, 0.200f), new Vector2(0.171f, 0.281f),
                new Vector2(0.471f, 0.328f), new Vector2(0.886f, 0.382f), new Vector2(0.614f, 0.500f),
                new Vector2(0.157f, 0.543f), new Vector2(0.229f, 0.626f), new Vector2(0.600f, 0.751f),
                new Vector2(0.514f, 0.872f)
            }
        };

        /// <summary>Apakah babak ini sudah memakai gambar peta dari perancang visual.</summary>
        public static bool HasArtMap(int dungeon)
        {
            return Find("map_" + Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount)) != null;
        }

        /// <summary>
        /// Posisi simpul tahap ke-index pada peta babak tertentu. Peta dari
        /// perancang visual memakai letak jalannya sendiri; peta sementara
        /// buatan kode memakai jalur berkelok <see cref="MapNodeUv(int)"/>.
        /// </summary>
        public static Vector2 MapNodeUv(int dungeon, int index)
        {
            int d = Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount);
            int i = Mathf.Clamp(index, 0, GameConfig.StagesPerDungeon - 1);
            if (HasArtMap(d) && d - 1 < ArtMapNodeUv.Length && i < ArtMapNodeUv[d - 1].Length)
                return ArtMapNodeUv[d - 1][i];
            return MapNodeUv(i);
        }

        /// <summary>
        /// Latar peta satu ACT. Bila tim visual sudah mengirim gambarnya,
        /// berkas Assets/Resources/Art/map_&lt;dungeon&gt;.png dipakai apa adanya;
        /// selama belum ada, peta sementara digambar dari kode dengan gaya
        /// piksel yang sama.
        /// </summary>
        public static Sprite ActMap(int dungeon)
        {
            int d = Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount);
            return Get("map_" + d, delegate { return BuildActMap(d); });
        }

        /// <summary>
        /// Gambar kecil untuk tab babak di Portal: potongan bagian atas peta
        /// (map_tab_&lt;dungeon&gt;.png) dengan perbandingan sisi tab, supaya
        /// petanya tidak gepeng. Cadangannya peta babak itu sendiri.
        /// </summary>
        public static Sprite ActMapTab(int dungeon)
        {
            int d = Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount);
            Sprite s = Find("map_tab_" + d);
            return s != null ? s : ActMap(d);
        }

        const int MapW = 178, MapH = 200;

        static Sprite BuildActMap(int dungeon)
        {
            Color baseC, landC, darkC, accentC, roadC;
            switch (dungeon)
            {
                case 1:   // Era Portugis: pesisir dan perkampungan
                    baseC   = new Color32(0xD9, 0xC4, 0x9A, 0xFF);
                    landC   = new Color32(0xC6, 0xAD, 0x7E, 0xFF);
                    darkC   = new Color32(0x6B, 0x5B, 0x3E, 0xFF);
                    accentC = new Color32(0x7C, 0x8C, 0x5A, 0xFF);
                    break;
                case 2:   // Era VOC: dataran gersang dan gudang rempah
                    baseC   = new Color32(0xE2, 0xCA, 0x91, 0xFF);
                    landC   = new Color32(0xCE, 0xB0, 0x73, 0xFF);
                    darkC   = new Color32(0x7A, 0x62, 0x36, 0xFF);
                    accentC = new Color32(0xA8, 0x8C, 0x4E, 0xFF);
                    break;
                default:  // Era Kekaisaran Jepang: pegunungan bersalju
                    baseC   = new Color32(0xDD, 0xD7, 0xC6, 0xFF);
                    landC   = new Color32(0xC3, 0xBF, 0xAE, 0xFF);
                    darkC   = new Color32(0x6E, 0x6A, 0x5C, 0xFF);
                    accentC = new Color32(0x8E, 0x9A, 0xA8, 0xFF);
                    break;
            }
            roadC = Mix(darkC, baseC, 0.45f);

            Texture2D t = NewTex(MapW, MapH);
            Rect(t, 0, 0, MapW, MapH, baseC);

            // Bilangan acak berbenih tetap supaya peta selalu sama.
            System.Random rng = new System.Random(1000 + dungeon);

            // Petak daratan yang lebih gelap, memberi kesan kontur.
            for (int i = 0; i < 26; i++)
            {
                int w = 14 + rng.Next(40);
                int h = 5 + rng.Next(12);
                Rect(t, rng.Next(MapW - w), rng.Next(MapH - h), w, h,
                     Mix(landC, baseC, (float)rng.NextDouble() * 0.5f));
            }

            // Gunung atau bukit di bagian atas peta.
            int peaks = dungeon == 3 ? 9 : 6;
            for (int i = 0; i < peaks; i++)
            {
                int px = 10 + rng.Next(MapW - 30);
                int ph = 12 + rng.Next(dungeon == 3 ? 22 : 14);
                Triangle(t, px, MapH - ph - 4, ph, darkC);
                if (dungeon == 3) Triangle(t, px, MapH - ph - 4 + ph / 2, ph / 2,
                                           new Color32(0xF2, 0xF2, 0xF2, 0xFF));
            }

            // Bangunan kecil dan pepohonan sebagai penanda wilayah.
            for (int i = 0; i < 34; i++)
            {
                int bx = 6 + rng.Next(MapW - 14);
                int by = 6 + rng.Next(MapH - 20);
                if (rng.Next(2) == 0)
                {
                    Rect(t, bx, by, 5, 4, darkC);
                    Triangle(t, bx + 2, by + 4, 3, Sh(darkC, 0.8f));
                }
                else
                {
                    Rect(t, bx + 1, by, 1, 3, Sh(accentC, 0.6f));
                    Rect(t, bx - 1, by + 3, 5, 3, accentC);
                }
            }

            // Jalur yang menghubungkan kesepuluh simpul stage.
            Vector2 prev = MapNodeUv(0);
            for (int i = 1; i < GameConfig.StagesPerDungeon; i++)
            {
                Vector2 cur = MapNodeUv(i);
                Line(t, prev.x * MapW, prev.y * MapH, cur.x * MapW, cur.y * MapH, roadC);
                prev = cur;
            }

            // Bingkai gelap tipis di tepi peta.
            Rect(t, 0, 0, MapW, 2, Sh(darkC, 0.7f));
            Rect(t, 0, MapH - 2, MapW, 2, Sh(darkC, 0.7f));
            Rect(t, 0, 0, 2, MapH, Sh(darkC, 0.7f));
            Rect(t, MapW - 2, 0, 2, MapH, Sh(darkC, 0.7f));

            t.Apply();
            return Finish(t, 1f);
        }

        static void Rect(Texture2D t, int x, int y, int w, int h, Color c)
        {
            for (int i = 0; i < w; i++)
                for (int j = 0; j < h; j++)
                {
                    int px = x + i, py = y + j;
                    if (px < 0 || py < 0 || px >= t.width || py >= t.height) continue;
                    t.SetPixel(px, py, c);
                }
        }

        /// <summary>Segitiga sederhana dengan puncak di tengah atas.</summary>
        static void Triangle(Texture2D t, int cx, int baseY, int height, Color c)
        {
            for (int j = 0; j < height; j++)
            {
                int half = height - j;
                Rect(t, cx - half, baseY + j, half * 2 + 1, 1, c);
            }
        }

        static void Line(Texture2D t, float x0, float y0, float x1, float y1, Color c)
        {
            int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2f) + 1;
            for (int i = 0; i <= steps; i++)
            {
                float k = (float)i / steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, k));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, k));
                Rect(t, px - 1, py - 1, 3, 3, c);
            }
        }

        public static Sprite Background(int dungeon)
        {
            string key = "bg_" + Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount);
            Sprite s;
            if (Cache.TryGetValue(key, out s)) return s;

            // Versi langit kosong diutamakan: langitnya benar-benar dihapus
            // (alfa 0) supaya aplikasi di belakang permainan terlihat utuh dan
            // klik ikut tembus di sana. Ujungnya sudah dibaurkan sehingga bisa
            // diulang tanpa dicerminkan.
            s = Resources.Load<Sprite>(ResourceRoot + key + "_langit_kosong");
            if (s == null) s = Resources.Load<Sprite>(ResourceRoot + key + "_tanpa_langit");
            if (s == null) s = Resources.Load<Sprite>(ResourceRoot + key);

            // Selama panorama khusus dungeon ini belum tersedia, panorama yang
            // sudah ada dipakai untuk seluruh dungeon. Lebih baik memakai aset
            // asli daripada latar prosedural.
            for (int d = 1; s == null && d <= GameConfig.DungeonCount; d++)
            {
                s = Resources.Load<Sprite>(ResourceRoot + "bg_" + d + "_langit_kosong");
                if (s == null) s = Resources.Load<Sprite>(ResourceRoot + "bg_" + d + "_tanpa_langit");
                if (s == null) s = Resources.Load<Sprite>(ResourceRoot + "bg_" + d);
            }

            Cache[key] = s;
            return s;
        }

        /// <summary>
        /// Aset bernomor pertama yang benar-benar ada di Resources, dicari dari
        /// dungeon 1 sampai dungeon terakhir. Dipakai sebagai cadangan supaya
        /// dungeon yang asetnya belum dikirim tetap memakai gambar asli.
        /// </summary>
        static Sprite FirstAvailable(string prefix)
        {
            for (int d = 1; d <= GameConfig.DungeonCount; d++)
            {
                Sprite found = Resources.Load<Sprite>(ResourceRoot + prefix + d);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>
        /// Apakah dungeon ini memiliki aset lantai sendiri di Resources.
        /// Bila ada, tinggi lantai itulah yang menentukan garis pijak karakter.
        /// </summary>
        public static Sprite FloorAsset(int dungeon)
        {
            string key = "floorasset_" + Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount);
            Sprite s;
            if (Cache.TryGetValue(key, out s)) return s;

            s = Resources.Load<Sprite>(ResourceRoot + "floor_" +
                                       Mathf.Clamp(dungeon, 1, GameConfig.DungeonCount));

            // Sama seperti panorama: lantai yang sudah ada dipakai untuk
            // seluruh dungeon sampai aset penggantinya dikirim.
            if (s == null) s = FirstAvailable("floor_");

            Cache[key] = s;
            return s;
        }

        /// <summary>Warna langit atas dan bawah untuk tiap era dungeon.</summary>
        public static void ThemeSky(int dungeon, out Color top, out Color bottom)
        {
            switch (Mathf.Clamp(dungeon, 1, 3))
            {
                case 1:  // Era Portugis - pesisir senja
                    top = new Color(0.16f, 0.20f, 0.36f); bottom = new Color(0.52f, 0.34f, 0.30f); break;
                case 2:  // Era VOC - pelabuhan berkabut
                    top = new Color(0.12f, 0.18f, 0.24f); bottom = new Color(0.34f, 0.40f, 0.42f); break;
                default: // Era Kekaisaran Jepang - malam bersalju
                    top = new Color(0.10f, 0.12f, 0.22f); bottom = new Color(0.30f, 0.32f, 0.46f); break;
            }
        }

        public static Color ThemeFloor(int dungeon)
        {
            switch (Mathf.Clamp(dungeon, 1, 3))
            {
                case 1:  return new Color(0.45f, 0.36f, 0.24f);
                case 2:  return new Color(0.32f, 0.31f, 0.30f);
                default: return new Color(0.38f, 0.40f, 0.46f);
            }
        }

        /// <summary>Panel gradien vertikal untuk latar belakang.</summary>
        public static Sprite SkyGradient(int dungeon)
        {
            return Get("sky_" + dungeon, delegate
            {
                Color top, bot;
                ThemeSky(dungeon, out top, out bot);
                int w = 8, h = 48;
                Texture2D t = NewTex(w, h);
                for (int y = 0; y < h; y++)
                {
                    Color c = Color.Lerp(bot, top, y / (float)(h - 1));
                    for (int x = 0; x < w; x++) t.SetPixel(x, y, c);
                }
                t.wrapMode = TextureWrapMode.Clamp;
                return FinishCentered(t, Ppu);
            });
        }

        /// <summary>Siluet bangunan / pepohonan yang bergulir (parallax).</summary>
        public static Sprite Skyline(int dungeon, int layer)
        {
            return Get("skyline_" + dungeon + "_" + layer, delegate
            {
                int w = 160, h = 26;
                Texture2D t = NewTex(w, h);
                Color top, bot;
                ThemeSky(dungeon, out top, out bot);
                Color silhouette = Mix(top, Color.black, layer == 0 ? 0.35f : 0.60f);

                System.Random rng = new System.Random(dungeon * 100 + layer);
                int x = 0;
                while (x < w)
                {
                    int bw = rng.Next(6, 18);
                    int bh = rng.Next(layer == 0 ? 6 : 10, layer == 0 ? 15 : 24);
                    for (int px = x; px < Mathf.Min(w, x + bw); px++)
                        for (int py = 0; py < bh; py++)
                            t.SetPixel(px, py, silhouette);

                    // Atap khas era: kapal (Portugis), gudang (VOC), pagoda (Jepang)
                    if (dungeon == 3)
                    {
                        for (int k = 0; k < 4 && x + bw / 2 - k >= 0; k++)
                            for (int px = x + k; px < Mathf.Min(w, x + bw - k); px++)
                                t.SetPixel(px, bh + k, silhouette);
                    }
                    else if (dungeon == 1)
                    {
                        int mast = x + bw / 2;
                        for (int py = bh; py < Mathf.Min(h, bh + 8); py++)
                            if (mast < w) t.SetPixel(mast, py, silhouette);
                    }
                    x += bw + rng.Next(2, 7);
                }
                t.wrapMode = TextureWrapMode.Repeat;
                return FinishCentered(t, Ppu);
            });
        }

        /// <summary>Ubin lantai yang bergulir.</summary>
        public static Sprite Floor(int dungeon)
        {
            return Get("floor_" + dungeon, delegate
            {
                int w = 64, h = 14;
                Texture2D t = NewTex(w, h);
                Color baseCol = ThemeFloor(dungeon);
                System.Random rng = new System.Random(dungeon * 31 + 7);

                for (int y = 0; y < h; y++)
                {
                    float shade = 1f - (h - 1 - y) * 0.020f;
                    for (int x = 0; x < w; x++)
                    {
                        t.SetPixel(x, y, Sh(baseCol, shade));
                    }
                }
                // Garis nat dan butiran agar terlihat bergulir.
                for (int x = 0; x < w; x += 8)
                    for (int y = 0; y < h - 2; y++)
                        t.SetPixel(x, y, Sh(baseCol, 0.72f));

                for (int i = 0; i < 90; i++)
                {
                    int px = rng.Next(0, w), py = rng.Next(0, h - 2);
                    t.SetPixel(px, py, Sh(baseCol, 0.82f + (float)rng.NextDouble() * 0.3f));
                }
                // Tepi atas lantai dibuat lebih terang.
                for (int x = 0; x < w; x++)
                    t.SetPixel(x, h - 1, Mix(baseCol, Color.white, 0.25f));

                t.wrapMode = TextureWrapMode.Repeat;
                return FinishCentered(t, Ppu);
            });
        }

        /// <summary>Bayangan lonjong di bawah karakter.</summary>
        public static Sprite Shadow()
        {
            return Get("shadow", delegate
            {
                int w = 14, h = 5;
                Texture2D t = NewTex(w, h);
                Vector2 c = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = (x - c.x) / (w * 0.5f);
                        float dy = (y - c.y) / (h * 0.5f);
                        if (dx * dx + dy * dy <= 1f)
                            t.SetPixel(x, y, new Color(0f, 0f, 0f, 0.35f));
                    }
                return FinishCentered(t, Ppu);
            });
        }
    }
}
