using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Arena pertarungan: lorong memanjang horizontal yang bergulir
    /// (parallax scrolling) sesuai tema era tiap dungeon.
    ///
    /// Tersedia dua mode latar belakang:
    ///
    ///  1. Panorama utuh. Bila tersedia berkas Resources/Art/bg_1, bg_2, atau
    ///     bg_3 (diutamakan versi bg_N_tanpa_langit), gambar tersebut dipakai
    ///     sebagai satu lapisan penuh setinggi arena dan diulang berderet tanpa
    ///     dicerminkan. Versi tanpa langit sudah dibuat bisa disambung: ujung
    ///     kanannya dibaurkan ke ujung kiri, dan langitnya dibuat tipis supaya
    ///     aplikasi di belakang permainan tetap terlihat.
    ///
    ///  2. Lapisan prosedural. Bila berkas panorama belum ada, arena disusun
    ///     dari langit, dua lapis siluet, dan lantai yang dibangkitkan kode.
    ///
    /// Kecepatan gulir diatur BattleManager: arena hanya bergulir ketika seluruh
    /// pahlawan sedang berjalan, dan berhenti mulus begitu pertarungan dimulai.
    /// </summary>
    public class ArenaView : MonoBehaviour
    {
        class Layer
        {
            public Transform Tr;
            public float     Factor;      // pengali kecepatan relatif
            public float     WrapWidth;   // jarak pengulangan
            public float     OriginX;
        }

        readonly List<Layer> _layers = new List<Layer>();
        float _speed;

        public bool UsingPanorama { get; private set; }

        /// <summary>Kecepatan gulir dasar dalam unit per detik.</summary>
        public void SetScrollSpeed(float unitsPerSecond)
        {
            _speed = Mathf.Max(0f, unitsPerSecond);
        }

        /// <summary>
        /// Tinggi garis pijak karakter dari tepi bawah arena, dalam piksel.
        ///
        /// Bila dungeon memiliki aset lantai sendiri, karakter berpijak tepat di
        /// tepi atas lantai tersebut. Bila hanya ada panorama, garis pijaknya
        /// mengikuti garis tanah yang sudah tergambar pada panorama.
        /// </summary>
        public static float GroundPixelsFor(int dungeon)
        {
            Sprite floor = SpriteFactory.FloorAsset(dungeon);
            if (floor != null)
                return Mathf.Clamp(floor.rect.height, 8f, GameConfig.MaxGroundOffsetPx);

            if (SpriteFactory.Background(dungeon) != null)
                return GameConfig.BackgroundGroundFraction * GameConfig.ArenaHeightPx;

            return GameConfig.GroundOffsetPx;
        }

        public void Build(int dungeon, float halfWidth, float topY, float bottomY)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                SceneTree.Kill(transform.GetChild(i).gameObject);
            _layers.Clear();

            Sprite panorama = SpriteFactory.Background(dungeon);
            Sprite floor    = SpriteFactory.FloorAsset(dungeon);
            UsingPanorama = panorama != null;

            if (UsingPanorama) BuildPanorama(panorama, halfWidth, topY, bottomY, floor != null);
            else               BuildBackdropOnly(dungeon, halfWidth, topY, bottomY);

            // Lantai digambar paling depan, dengan tepi atasnya tepat di garis
            // pijak (y = 0) sehingga karakter benar-benar berdiri di atasnya.
            if (floor != null) BuildFloorBand(floor, halfWidth, bottomY);
        }

        /// <summary>
        /// Warna tema Dermaga VOC diterapkan pada gambar arenanya sendiri,
        /// bukan sebagai lapisan yang menutupi seluruh pita. Dengan begitu
        /// langit yang kosong tetap benar-benar kosong, tidak berubah menjadi
        /// kotak warna melayang di atas aplikasi lain.
        /// </summary>
        static Color Tint(Color lapisan)
        {
            Color warna = new Color(lapisan.r, lapisan.g, lapisan.b, 1f);
            return Color.Lerp(Color.white, warna, lapisan.a);
        }

        /// <summary>Pita lantai bergulir dengan tepi atas tepat di garis pijak.</summary>
        void BuildFloorBand(Sprite floor, float halfWidth, float bottomY)
        {
            float bandHeight = -bottomY;                       // dari garis pijak ke tepi bawah
            float scale  = bandHeight / Mathf.Max(0.001f, floor.bounds.size.y);
            float tileW  = floor.bounds.size.x * scale;
            float step   = tileW * 0.998f;

            GameObject root = new GameObject("Floor");
            root.transform.SetParent(transform, false);

            float startX = -halfWidth - tileW;
            root.transform.position = new Vector3(startX, bottomY + bandHeight * 0.5f, 0f);

            int copies = Mathf.CeilToInt((halfWidth * 2f + tileW * 3f) / step) + 2;
            if (copies % 2 == 1) copies++;

            for (int i = 0; i < copies; i++)
            {
                GameObject tile = new GameObject("FloorTile" + i);
                tile.transform.SetParent(root.transform, false);
                tile.transform.localPosition = new Vector3(i * step, 0f, 0f);
                tile.transform.localScale    = new Vector3(scale * 1.002f, scale, 1f);

                SpriteRenderer sr = SceneTree.Comp<SpriteRenderer>(tile);
                sr.sprite = floor;
                sr.sortingOrder = -8;
                sr.flipX = (i % 2 == 1);
                sr.color = Tint(UITheme.ArenaTintBottom);
            }

            _layers.Add(new Layer
            {
                Tr = root.transform,
                Factor = 1f,
                WrapWidth = step * 2f,
                OriginX = startX
            });
        }

        // ============================================================
        //  Latar belakang panorama
        // ============================================================
        void BuildPanorama(Sprite sprite, float halfWidth, float topY, float bottomY, bool hasFloor)
        {
            float groundToBottom = -bottomY;                    // ruang di bawah garis tanah
            float groundToTop    = topY;                        // ruang di atas garis tanah
            float g = Mathf.Clamp(GameConfig.BackgroundGroundFraction, 0.02f, 0.9f);

            // Tinggi gambar dihitung dari ruang di ATAS garis tanah, sehingga
            // langit pada panorama selalu terlihat utuh sampai tepi atas arena.
            float imgH = groundToTop / (1f - g);

            // Tanpa aset lantai, panorama juga harus menutup ruang di bawah
            // garis tanah. Bila ada aset lantai, ruang itu sudah tertutup pita
            // lantai, jadi panorama tidak perlu dibesarkan dan tidak terpotong.
            if (!hasFloor) imgH = Mathf.Max(imgH, groundToBottom / g);
            float scale = imgH / Mathf.Max(0.001f, sprite.bounds.size.y);
            float tileW = sprite.bounds.size.x * scale;

            // Pusat gambar ditempatkan agar garis tanahnya jatuh tepat di y = 0.
            float centerY = imgH * (0.5f - g);

            GameObject root = new GameObject("Panorama");
            root.transform.SetParent(transform, false);

            float startX = -halfWidth - tileW;
            root.transform.position = new Vector3(startX, centerY, 0f);

            // Ubin dibuat sedikit bertumpuk agar pembulatan piksel tidak
            // menyisakan garis tipis pada sambungannya.
            float step = tileW * 0.998f;

            int copies = Mathf.CeilToInt((halfWidth * 2f + tileW * 3f) / step) + 2;

            for (int i = 0; i < copies; i++)
            {
                GameObject tile = new GameObject("Tile" + i);
                tile.transform.SetParent(root.transform, false);
                tile.transform.localPosition = new Vector3(i * step, 0f, 0f);
                tile.transform.localScale    = new Vector3(scale * 1.002f, scale, 1f);

                // Semua salinan menghadap arah yang sama, tidak dicerminkan.
                SpriteRenderer sr = SceneTree.Comp<SpriteRenderer>(tile);
                sr.sprite = sprite;
                sr.sortingOrder = -30;
                sr.color = Tint(UITheme.ArenaTintTop);
            }

            _layers.Add(new Layer
            {
                Tr = root.transform,
                Factor = GameConfig.BackgroundParallax,
                WrapWidth = step,                // pola berulang tiap satu ubin
                OriginX = startX
            });
        }

        // ============================================================
        //  Latar belakang prosedural (placeholder)
        // ============================================================
        void BuildBackdropOnly(int dungeon, float halfWidth, float topY, float bottomY)
        {
            float width  = halfWidth * 2f;

            GameObject sky = NewLayer("Sky", SpriteFactory.SkyGradient(dungeon), -30);
            SpriteRenderer skySr = sky.GetComponent<SpriteRenderer>();
            Vector2 skySize = skySr.sprite.bounds.size;
            sky.transform.position   = new Vector3(0f, (topY + bottomY) * 0.5f, 0f);
            sky.transform.localScale = new Vector3((width + 4f) / Mathf.Max(0.01f, skySize.x),
                                                   (topY - bottomY) / Mathf.Max(0.01f, skySize.y), 1f);

            AddTiledLayer("SkylineFar", SpriteFactory.Skyline(dungeon, 1), -20,
                          new Vector3(0f, 0.95f, 0f), width, 10f, 0.30f);

            AddTiledLayer("SkylineNear", SpriteFactory.Skyline(dungeon, 0), -15,
                          new Vector3(0f, 0.60f, 0f), width, 10f, 0.60f);

            // Lantai prosedural hanya dipakai bila dungeon belum punya aset lantai.
            if (SpriteFactory.FloorAsset(dungeon) == null)
                AddTiledLayer("FloorProc", SpriteFactory.Floor(dungeon), -10,
                              new Vector3(0f, bottomY * 0.5f, 0f), width, 4f, 1.0f);
        }

        GameObject NewLayer(string name, Sprite sprite, int order)
        {
            // Lapisan arena dibangun ulang setiap kali stage berganti, jadi
            // objeknya memang dibuat baru dan tidak ikut disimpan ke scene.
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = SceneTree.Comp<SpriteRenderer>(go);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return go;
        }

        void AddTiledLayer(string name, Sprite sprite, int order, Vector3 pos,
                           float width, float tileWidth, float factor)
        {
            GameObject go = NewLayer(name, sprite, order);
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(width + tileWidth * 2f, sprite.bounds.size.y);
            go.transform.position = pos;

            _layers.Add(new Layer
            {
                Tr = go.transform,
                Factor = factor,
                WrapWidth = tileWidth,
                OriginX = pos.x
            });
        }

        // ============================================================
        //  Gulir
        // ============================================================
        void Update()
        {
            if (_speed <= 0.001f) return;
            float dt = Time.deltaTime;

            for (int i = 0; i < _layers.Count; i++)
            {
                Layer l = _layers[i];
                if (l.Tr == null) continue;

                Vector3 p = l.Tr.position;
                p.x -= _speed * l.Factor * dt;

                // Dikembalikan tepat satu periode agar sambungan tidak terlihat.
                while (p.x <= l.OriginX - l.WrapWidth) p.x += l.WrapWidth;
                l.Tr.position = p;
            }
        }
    }
}
