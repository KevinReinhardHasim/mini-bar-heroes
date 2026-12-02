using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Animasi diam gambar full render pahlawan di jendela Pahlawan: badannya
    /// naik-turun pelan seperti bernapas, dengan kaki tetap menapak di dasar
    /// bingkai. Drive hanya berisi satu gambar diam per pahlawan, jadi
    /// gerakannya dibuat dari kode.
    ///
    /// Kelas ini sengaja berada di berkasnya sendiri karena dipasang pada
    /// objek scene (lihat keterangan pada HoverInfo).
    /// </summary>
    public class IdleBreath : MonoBehaviour
    {
        /// <summary>Lama satu tarikan napas, dalam detik.</summary>
        public float Period = 2.6f;

        /// <summary>Besar regangan tinggi badan pada puncak napas.</summary>
        public float Amount = 0.025f;

        RectTransform _rt;
        Vector2 _basePos;
        bool    _hasBase;

        void OnDisable()
        {
            if (!_hasBase || _rt == null) return;
            _rt.localScale = Vector3.one;
            _rt.anchoredPosition = _basePos;
            _hasBase = false;
        }

        void Update()
        {
            if (_rt == null) _rt = transform as RectTransform;
            if (_rt == null) return;
            if (!_hasBase) { _basePos = _rt.anchoredPosition; _hasBase = true; }

            float wave = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / Period);
            float sy = 1f + Amount * wave;
            float sx = 1f - Amount * 0.4f * wave;
            _rt.localScale = new Vector3(sx, sy, 1f);

            // Ditahan di dasar: titik putar ikut naik sebesar pertambahan tinggi di bawahnya.
            _rt.anchoredPosition = _basePos + new Vector2(0f, (sy - 1f) * _rt.rect.height * _rt.pivot.y);
        }
    }
}
