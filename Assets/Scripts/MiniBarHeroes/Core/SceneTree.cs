using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jembatan antara kode penyusun objek dan isi scene.
    ///
    /// Seluruh kerangka permainan (kamera, audio, arena, kanvas, dan setiap
    /// panel menu) dituliskan sekali oleh alat editor Mini Bar Heroes lalu
    /// disimpan ke dalam scene, sehingga terlihat dan dapat diubah langsung
    /// dari jendela Hierarchy. Saat permainan dijalankan, kode yang sama tidak
    /// membuat objek baru melainkan memakai objek yang sudah ada di scene.
    ///
    /// Aturannya sederhana:
    ///
    /// - <see cref="Building"/> menyala hanya selama kerangka statis disusun.
    /// - <see cref="Reuse"/> menyala bila kerangka itu sudah tersedia di scene.
    /// - Objek yang diambil dari scene ditandai, dan seluruh penataan posisi
    ///   terhadapnya dilewati, supaya perubahan tata letak yang dilakukan di
    ///   Editor tidak ditimpa kembali oleh kode setiap kali permainan mulai.
    ///
    /// Objek yang dibuat di luar masa penyusunan, misalnya kotak Inventory dan
    /// baris daftar yang isinya berubah-ubah, tetap dibuat dan ditata seperti
    /// biasa.
    /// </summary>
    public static class SceneTree
    {
        /// <summary>Menyala hanya selama kerangka statis sedang disusun.</summary>
        public static bool Building { get; private set; }

        /// <summary>Menyala bila kerangka sudah tersedia di dalam scene.</summary>
        public static bool Reuse { get; private set; }

        /// <summary>Nama objek akar kerangka antarmuka di dalam scene.</summary>
        public const string UiRootName = "UI";

        /// <summary>
        /// Nomor susunan kerangka. Dinaikkan setiap kali susunan objek pada
        /// kode berubah, misalnya ketika sebuah tab berganti bentuk menjadi
        /// tombol lambang.
        ///
        /// Kerangka yang tersimpan di dalam scene membawa nomor ini. Bila
        /// nomornya tidak lagi cocok, permainan menyusun ulang kerangkanya
        /// sendiri di dalam memori saat dijalankan, sehingga sisa objek lama
        /// tidak pernah ikut tergambar. Berkas scene-nya sendiri tidak
        /// disentuh; untuk menuliskannya ulang, pakai menu
        /// Mini Bar Heroes > Bangun Ulang Kerangka.
        /// </summary>
        public const int Version = 13;

        static readonly Dictionary<string, int> _counter = new Dictionary<string, int>();
        static readonly HashSet<int> _fromScene = new HashSet<int>();

        public static void BeginBuild(bool reuse)
        {
            Building = true;
            Reuse    = reuse;
            _counter.Clear();
            _fromScene.Clear();
        }

        /// <summary>
        /// Menghapus objek dengan cara yang sesuai keadaan: Destroy ketika
        /// permainan berjalan, dan DestroyImmediate ketika masih di dalam
        /// Editor, sehingga kode yang sama bisa dipakai pratinjau di Editor.
        /// </summary>
        public static void Kill(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Object.Destroy(go);
            else                       Object.DestroyImmediate(go);
        }

        public static void EndBuild()
        {
            Building = false;
            _counter.Clear();
        }

        /// <summary>
        /// Mengambil objek bernama tertentu di bawah sebuah induk. Bila
        /// kerangka sudah ada di scene objek itu dipakai kembali, kalau tidak
        /// objek baru dibuat.
        /// </summary>
        public static GameObject Acquire(Transform parent, string name,
                                         out bool created, params System.Type[] components)
        {
            string unique = Building ? UniqueName(parent, name) : name;

            if (Building && Reuse && parent != null)
            {
                Transform found = parent.Find(unique);
                if (found != null)
                {
                    _fromScene.Add(found.gameObject.GetInstanceID());
                    created = false;
                    return found.gameObject;
                }
            }

            created = true;
            GameObject go = components != null && components.Length > 0
                          ? new GameObject(unique, components)
                          : new GameObject(unique);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>
        /// Nama unik di antara saudara sekandung. Urutan pemanggilannya sama
        /// persis antara saat kerangka ditulis dan saat permainan dijalankan,
        /// sehingga nama yang dihasilkan selalu cocok.
        /// </summary>
        static string UniqueName(Transform parent, string name)
        {
            int pid = parent != null ? parent.GetInstanceID() : 0;
            string key = pid + "/" + name;

            int n;
            _counter.TryGetValue(key, out n);
            n++;
            _counter[key] = n;

            return n == 1 ? name : name + " " + n;
        }

        /// <summary>Apakah objek ini berasal dari scene, bukan baru dibuat.</summary>
        public static bool FromScene(Component c)
        {
            return Building && Reuse && c != null &&
                   _fromScene.Contains(c.gameObject.GetInstanceID());
        }

        /// <summary>
        /// Komponen yang sudah ada dipakai kembali; hanya ditambahkan bila
        /// belum ada. Diperlukan karena objek dari scene sudah membawa
        /// komponennya sendiri.
        /// </summary>
        public static T Comp<T>(GameObject go) where T : Component
        {
            T existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }

        public static T Comp<T>(Component c) where T : Component
        {
            return Comp<T>(c.gameObject);
        }
    }
}
