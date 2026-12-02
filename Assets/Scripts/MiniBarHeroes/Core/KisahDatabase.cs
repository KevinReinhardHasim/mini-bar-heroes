using System;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>Satu entri kisah: pahlawan, babak, tokoh, atau desain.</summary>
    [Serializable]
    public class KisahEntri
    {
        public string id = "";
        public string nama = "";
        public string kisah = "";

        /// <summary>Khusus desain: nama berkas gambar di Resources/Art, tanpa .png.</summary>
        public string gambar = "";

        /// <summary>Khusus desain: baru tampil setelah Mr Rius dikalahkan.</summary>
        public bool rahasia;
    }

    [Serializable]
    public class KisahData
    {
        public string catatan = "";
        public KisahEntri[] pahlawan = new KisahEntri[0];
        public KisahEntri[] babak    = new KisahEntri[0];
        public KisahEntri[] tokoh    = new KisahEntri[0];
        public KisahEntri[] desain   = new KisahEntri[0];
    }

    /// <summary>
    /// Kisah pahlawan, babak, tokoh, dan cerita di balik desain game
    /// (2026-12-02). Seluruh naskah dibaca dari satu berkas,
    /// Assets/Resources/Kisah/kisah.json, supaya pemilik game cukup menempel
    /// naskahnya di sana tanpa menyentuh kode. Kisah yang masih kosong tampil
    /// sebagai <see cref="BelumDiisi"/>.
    /// </summary>
    public static class KisahDatabase
    {
        public const string ResourcePath = "Kisah/kisah";
        public const string BelumDiisi   = "Kisah belum diisi.";

        static KisahData _data;

        public static KisahData Data
        {
            get
            {
                if (_data == null) Muat();
                return _data;
            }
        }

        /// <summary>Membaca ulang berkas kisah, misalnya setelah naskahnya diganti.</summary>
        public static void Muat()
        {
            _data = null;
            TextAsset ta = Resources.Load<TextAsset>(ResourcePath);
            if (ta != null)
            {
                try { _data = JsonUtility.FromJson<KisahData>(ta.text); }
                catch (Exception e) { Debug.LogWarning("[MBH] Berkas kisah tidak terbaca: " + e.Message); }
            }
            if (_data == null) _data = new KisahData();
            if (_data.pahlawan == null) _data.pahlawan = new KisahEntri[0];
            if (_data.babak    == null) _data.babak    = new KisahEntri[0];
            if (_data.tokoh    == null) _data.tokoh    = new KisahEntri[0];
            if (_data.desain   == null) _data.desain   = new KisahEntri[0];
        }

        static KisahEntri Cari(KisahEntri[] daftar, string id)
        {
            if (daftar == null || id == null) return null;
            for (int i = 0; i < daftar.Length; i++)
                if (daftar[i] != null && daftar[i].id == id) return daftar[i];
            return null;
        }

        static string Isi(KisahEntri e)
        {
            return e != null && !string.IsNullOrEmpty(e.kisah) ? e.kisah : "";
        }

        public static string Pahlawan(HeroClass k)    { return Isi(Cari(Data.pahlawan, k.ToString())); }
        public static string Babak(int babak)         { return Isi(Cari(Data.babak, babak.ToString())); }
        public static string Tokoh(string id)         { return Isi(Cari(Data.tokoh, id)); }

        /// <summary>Nama tokoh dari berkas kisah, atau nama cadangan bila belum ada.</summary>
        public static string NamaTokoh(string id, string cadangan)
        {
            KisahEntri e = Cari(Data.tokoh, id);
            return e != null && !string.IsNullOrEmpty(e.nama) ? e.nama : cadangan;
        }

        /// <summary>Kisah siap tampil: naskahnya, atau keterangan bahwa kisahnya belum diisi.</summary>
        public static string Tampil(string kisah)
        {
            return string.IsNullOrEmpty(kisah) ? BelumDiisi : kisah;
        }

        public static bool Kosong(string kisah) { return string.IsNullOrEmpty(kisah); }

        public static string TokohMusuhDekat(int babak) { return "musuh_dekat_" + babak; }
        public static string TokohMusuhJauh(int babak)  { return "musuh_jauh_" + babak; }
        public static string TokohBos(int babak)        { return "bos_" + babak; }
        public const string TokohMrRius = "mr_rius";
    }
}
