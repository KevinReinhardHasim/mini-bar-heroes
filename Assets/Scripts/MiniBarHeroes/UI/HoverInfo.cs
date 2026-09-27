using UnityEngine;
using UnityEngine.EventSystems;

namespace MiniBarHeroes
{
    /// <summary>
    /// Dipasang pada elemen antarmuka agar menampilkan keterangan saat
    /// kursor berada di atasnya.
    ///
    /// Kelas ini sengaja berada di berkasnya sendiri. Komponen yang namanya
    /// tidak sama dengan nama berkasnya tidak dapat disimpan Unity ke dalam
    /// scene, sehingga setiap kali Play ditekan dan dihentikan Unity harus
    /// "memperbaikinya" lalu memuat ulang seluruh skrip.
    /// </summary>
    public class HoverInfo : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        // Isi keterangan selalu diisi ulang oleh kode saat jendela disusun,
        // jadi tidak perlu disimpan ke scene. Dengan begitu scene tidak
        // membawa keterangan lama dari pratinjau Editor.
        [System.NonSerialized] public string Title = "";
        [System.NonSerialized] public Color  TitleColor = Color.white;
        [System.NonSerialized] public string Body  = "";

        public static HoverInfo Attach(GameObject target, string title, Color color, string body)
        {
            HoverInfo h = target.GetComponent<HoverInfo>();
            if (h == null) h = target.AddComponent<HoverInfo>();
            h.Title = title;
            h.TitleColor = color;
            h.Body = body;
            return h;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Body))
                UITooltip.Show(Title, TitleColor, Body);
        }

        public void OnPointerExit(PointerEventData e)
        {
            UITooltip.Hide();
        }

        void OnDisable() { UITooltip.Hide(); }
    }
}
