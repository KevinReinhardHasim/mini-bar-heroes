using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Menjaga tulisan tombol tetap muat dalam satu baris.
    ///
    /// Ukuran tulisan aslinya diingat, lalu dikecilkan secukupnya bila
    /// tulisannya lebih panjang daripada tombolnya. Tanpa ini tulisan seperti
    /// "PASANG" pecah menjadi dua baris dan terpotong.
    ///
    /// Pemeriksaannya hanya berjalan ketika tulisan atau lebar tombolnya
    /// berubah, jadi tidak membebani tiap frame.
    /// </summary>
    public class CaptionFit : MonoBehaviour
    {
        /// <summary>Ukuran tulisan asli, sebelum dikecilkan.</summary>
        [System.NonSerialized] public int BaseSize;

        [System.NonSerialized] public Text Caption;

        string _teksTerakhir;
        float  _lebarTerakhir;

        /// <summary>Ukuran tulisan terkecil yang masih dianggap terbaca.</summary>
        public const int MinSize = 9;

        void LateUpdate()
        {
            if (Caption == null) return;

            RectTransform rt = transform as RectTransform;
            if (rt == null) return;

            float lebar = rt.rect.width;
            if (Caption.text == _teksTerakhir && Mathf.Approximately(lebar, _lebarTerakhir)) return;

            _teksTerakhir  = Caption.text;
            _lebarTerakhir = lebar;
            Fit();
        }

        /// <summary>Mengecilkan tulisan secukupnya supaya muat dalam satu baris.</summary>
        public void Fit()
        {
            if (Caption == null) return;

            RectTransform rt = transform as RectTransform;
            float ruang = (rt != null ? rt.rect.width : 0f) - 10f;
            if (ruang <= 1f || BaseSize <= 0) return;

            Caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            Caption.verticalOverflow   = VerticalWrapMode.Overflow;

            int ukuran = BaseSize;
            Caption.fontSize = ukuran;
            while (ukuran > MinSize && Caption.preferredWidth > ruang)
            {
                ukuran--;
                Caption.fontSize = ukuran;
            }
        }
    }
}
