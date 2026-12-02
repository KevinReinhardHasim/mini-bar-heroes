using UnityEngine;
using UnityEngine.EventSystems;

namespace MiniBarHeroes
{
    /// <summary>
    /// Mengenali klik dua kali pada sebuah gambar antarmuka (2026-12-02),
    /// misalnya gambar pahlawan berdiri di Ensiklopedia yang membuka kisahnya.
    /// Klik pertama memanggil <see cref="SekaliKlik"/>, klik kedua yang datang
    /// dalam <see cref="Jeda"/> detik memanggil <see cref="DuaKali"/>. Waktunya
    /// memakai jam asli, jadi tetap jalan walau permainan sedang dijeda.
    /// </summary>
    public class KlikGanda : MonoBehaviour, IPointerClickHandler
    {
        public float Jeda = 0.4f;

        [System.NonSerialized] public System.Action SekaliKlik;
        [System.NonSerialized] public System.Action DuaKali;

        float _terakhir = -10f;

        public void OnPointerClick(PointerEventData e)
        {
            if (e != null && e.button != PointerEventData.InputButton.Left) return;

            float now = Time.unscaledTime;
            if (now - _terakhir <= Jeda)
            {
                _terakhir = -10f;
                if (DuaKali != null) DuaKali();
                return;
            }

            _terakhir = now;
            if (SekaliKlik != null) SekaliKlik();
        }
    }
}
