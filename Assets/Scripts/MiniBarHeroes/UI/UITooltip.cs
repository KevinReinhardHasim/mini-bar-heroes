using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Kotak keterangan yang muncul saat kursor diarahkan ke sebuah elemen.
    ///
    /// Dipakai agar kotak barang, lambang, dan tombol cukup menampilkan ikon,
    /// sementara rincian lengkapnya muncul ketika di-hover.
    ///
    /// Susunannya: judul tebal, garis tipis, lalu isi dengan tulisan terang.
    /// Tinggi kotak mengikuti panjang isi supaya tidak pernah terpotong.
    /// </summary>
    public class UITooltip : MonoBehaviour
    {
        public static UITooltip Instance { get; private set; }

        RectTransform _root;
        RectTransform _canvasRect;
        Image  _panel, _divider;
        Text   _title, _body;

        const float Width = 340f;
        const float Pad   = 14f;

        public static void Create(Transform canvas)
        {
            if (Instance != null) return;

            bool made;
            GameObject go = SceneTree.Acquire(canvas, "Tooltip", out made, typeof(RectTransform));
            UITooltip t = SceneTree.Comp<UITooltip>(go);
            t.Build(canvas);
            Instance = t;
        }

        void Build(Transform canvas)
        {
            _canvasRect = canvas as RectTransform;

            _root = (RectTransform)transform;
            _root.anchorMin = new Vector2(0f, 0f);
            _root.anchorMax = new Vector2(0f, 0f);
            _root.pivot     = new Vector2(0f, 0f);
            _root.sizeDelta = new Vector2(Width, 120f);

            _panel = UIKit.Panel(_root, "Box");
            UIKit.Stretch(_panel, 0f, 0f, 0f, 0f);
            _panel.raycastTarget = false;

            _title = UIKit.WrapLabel(_panel.transform, "", UITheme.FontHeader, UITheme.Text);
            _title.fontStyle = FontStyle.Bold;
            _title.raycastTarget = false;
            Row(_title.rectTransform, Pad, 20f);

            Color line = UITheme.GoldBorder;
            line.a = 0.35f;
            _divider = UIKit.NewSolid(_panel.transform, "Garis", line);
            _divider.raycastTarget = false;
            Row(_divider.rectTransform, Pad + 24f, 1f);

            _body = UIKit.WrapLabel(_panel.transform, "", UITheme.FontBody, UITheme.Text);
            _body.raycastTarget = false;
            Row(_body.rectTransform, Pad + 30f, 200f);

            gameObject.SetActive(false);
        }

        /// <summary>
        /// Meletakkan elemen selebar kotak (dikurangi jarak tepi) pada jarak
        /// tertentu dari tepi atas. Diatur langsung, bukan lewat UIKit, supaya
        /// tetap berlaku pada objek yang sudah tersimpan di scene.
        /// </summary>
        static void Row(RectTransform rt, float top, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot     = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(Pad, -top - height);
            rt.offsetMax = new Vector2(-Pad, -top);
        }

        /// <summary>Menampilkan keterangan pada posisi kursor.</summary>
        public static void Show(string title, Color titleColor, string body)
        {
            if (Instance == null) return;
            Instance.ShowInternal(title, titleColor, body);
        }

        public static void Hide()
        {
            if (Instance != null) Instance.gameObject.SetActive(false);
        }

        void ShowInternal(string title, Color titleColor, string body)
        {
            _root.sizeDelta = new Vector2(Width, _root.sizeDelta.y);

            _title.text  = title;
            _title.color = titleColor;
            _body.text   = body;

            bool hasBody = !string.IsNullOrEmpty(body);
            _body.gameObject.SetActive(hasBody);
            _divider.gameObject.SetActive(hasBody);

            float titleHeight = Mathf.Ceil(Mathf.Max(20f, _title.preferredHeight));
            Row(_title.rectTransform, Pad, titleHeight);

            float height = Pad + titleHeight + Pad;
            if (hasBody)
            {
                Row(_divider.rectTransform, Pad + titleHeight + 4f, 1f);

                float bodyTop = Pad + titleHeight + 10f;
                float bodyHeight = Mathf.Ceil(_body.preferredHeight);
                Row(_body.rectTransform, bodyTop, bodyHeight);
                height = bodyTop + bodyHeight + Pad;
            }
            _root.sizeDelta = new Vector2(Width, height);

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            FollowCursor();
        }

        void Update()
        {
            if (gameObject.activeSelf) FollowCursor();
        }

        void FollowCursor()
        {
            if (_canvasRect == null) return;

            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRect, InputCompat.MousePosition, null, out local);

            // Diletakkan di kanan atas kursor, lalu dijaga tetap di dalam layar.
            Vector2 pos = local + new Vector2(_canvasRect.rect.width * 0.5f,
                                              _canvasRect.rect.height * 0.5f)
                                + new Vector2(18f, 18f);

            pos.x = Mathf.Clamp(pos.x, 4f, _canvasRect.rect.width  - _root.sizeDelta.x - 4f);
            pos.y = Mathf.Clamp(pos.y, 4f, _canvasRect.rect.height - _root.sizeDelta.y - 4f);
            _root.anchoredPosition = pos;
        }
    }
}
