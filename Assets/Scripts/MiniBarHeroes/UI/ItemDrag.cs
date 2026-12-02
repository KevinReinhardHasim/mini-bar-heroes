using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Barang yang bisa diseret dengan mouse, seperti di Taskbar Heroes
    /// (2026-11-06): dari Tas ke petak lain, ke slot perlengkapan, atau ke
    /// Kubus, dan dari slot perlengkapan kembali ke Tas.
    ///
    /// Selama diseret, salinan petaknya mengikuti kursor. Saat dilepas,
    /// <see cref="ItemDropTarget"/> pertama di bawah kursor yang memutuskan apa
    /// yang terjadi; bila tidak ada, barang tetap di tempatnya.
    ///
    /// Komponen ini ikut tersimpan di scene pada kotak slot perlengkapan, jadi
    /// berkasnya dipisah dan semua isiannya tidak diserialisasi.
    /// </summary>
    public class ItemDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>Barang yang sedang diseret, atau null.</summary>
        public static ItemDrag Current { get; private set; }

        /// <summary>uid barang; 0 berarti tidak ada yang bisa diseret (misalnya slot kosong).</summary>
        [System.NonSerialized] public int Uid;

        /// <summary>Indeks slot perlengkapan asal, atau -1 bila diseret dari Tas.</summary>
        [System.NonSerialized] public int FromSlot = -1;

        [System.NonSerialized] public ItemInstance Item;

        RectTransform _ghost, _canvas;
        static readonly List<RaycastResult> Hits = new List<RaycastResult>();

        public void OnBeginDrag(PointerEventData e)
        {
            Canvas c = GetComponentInParent<Canvas>();
            if (Uid == 0 || Item == null || c == null || e.button != PointerEventData.InputButton.Left)
            {
                e.pointerDrag = null;
                return;
            }

            _canvas = (RectTransform)c.rootCanvas.transform;
            Image icon;
            Image cell = UIKit.ItemSlot(_canvas, Item, out icon);
            cell.name = "SeretBarang";
            cell.raycastTarget = false;
            _ghost = (RectTransform)cell.transform;
            _ghost.anchorMin = _ghost.anchorMax = _ghost.pivot = new Vector2(0.5f, 0.5f);
            _ghost.sizeDelta = ((RectTransform)transform).rect.size;
            _ghost.SetAsLastSibling();

            CanvasGroup g = cell.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            g.alpha = 0.85f;

            Current = this;
            Follow(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_ghost != null) Follow(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_ghost == null) return;
            Bersihkan();

            Hits.Clear();
            if (EventSystem.current != null) EventSystem.current.RaycastAll(e, Hits);
            for (int i = 0; i < Hits.Count; i++)
            {
                ItemDropTarget t = Hits[i].gameObject.GetComponentInParent<ItemDropTarget>();
                if (t == null || t.Terima == null) continue;
                t.Terima(this);
                break;
            }
            Hits.Clear();
        }

        void Follow(PointerEventData e)
        {
            Vector2 lokal;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, e.position,
                                                                        e.pressEventCamera, out lokal))
                _ghost.anchoredPosition = lokal;
        }

        void Bersihkan()
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
            if (Current == this) Current = null;
        }

        // Petak Tas dibangun ulang saat isinya berubah; seretan yang sedang
        // berjalan ikut dibatalkan supaya salinannya tidak tertinggal.
        void OnDisable() { Bersihkan(); }
    }
}
