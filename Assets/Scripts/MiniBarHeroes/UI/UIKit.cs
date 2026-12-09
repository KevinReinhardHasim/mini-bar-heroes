using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Pustaka penyusun antarmuka Mini Bar Heroes.
    ///
    /// Seluruh layar dibangun dari kode memakai widget di kelas ini, dan semua
    /// warna serta sprite-nya berasal dari UITheme dan UISpriteFactory. Dengan
    /// begitu, mengganti tampilan (misalnya memakai aset buatan tim DKV) cukup
    /// dilakukan dari dua berkas tersebut tanpa menyentuh logika layar.
    /// </summary>
    public static class UIKit
    {
        // ============================================================
        //  Penempatan
        // ============================================================
        public static RectTransform NewRect(Transform parent, string name)
        {
            bool created;
            GameObject go = SceneTree.Acquire(parent, name, out created, typeof(RectTransform));
            return SceneTree.Comp<RectTransform>(go);
        }

        public static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            RectTransform rt = NewRect(parent, name);
            Image img = SceneTree.Comp<Image>(rt);
            img.sprite = sprite != null ? sprite : UISpriteFactory.Solid();
            img.type   = sprite != null && sprite.border.sqrMagnitude > 0f
                       ? Image.Type.Sliced : Image.Type.Simple;
            img.color  = color;
            return img;
        }

        public static Image NewSolid(Transform parent, string name, Color color)
        {
            return NewImage(parent, name, UISpriteFactory.Solid(), color);
        }

        /// <summary>Menempatkan elemen dengan jangkar, pivot, dan ukuran eksplisit.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
                                          Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            // Tata letak objek yang berasal dari scene tidak ditimpa, supaya
            // perubahan yang dilakukan langsung di Editor tetap bertahan.
            if (SceneTree.FromScene(rt)) return rt;

            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot     = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Elemen ditempel di kiri-atas induk (x ke kanan, y ke bawah).</summary>
        public static RectTransform TopLeft(Component c, float x, float y, float w, float h)
        {
            return Place((RectTransform)c.transform,
                         new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                         new Vector2(x, -y), new Vector2(w, h));
        }

        /// <summary>
        /// Memindahkan elemen kiri-atas ke letak barunya. Objek dari scene hanya
        /// ikut dipindah bila letaknya masih persis susunan lama dari kode
        /// (<paramref name="old"/>), sehingga hasil geser tangan di Editor tetap
        /// dihormati.
        /// </summary>
        public static RectTransform MoveTopLeft(Component c, Rect old, float x, float y, float w, float h)
        {
            RectTransform rt = (RectTransform)c.transform;
            if (SceneTree.FromScene(rt))
            {
                bool untouched = rt.anchorMin == new Vector2(0f, 1f) && rt.anchorMax == new Vector2(0f, 1f) &&
                                 (rt.anchoredPosition - new Vector2(old.x, -old.y)).sqrMagnitude < 0.01f &&
                                 (rt.sizeDelta - old.size).sqrMagnitude < 0.01f;
                if (!untouched) return rt;
            }
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>
        /// Memindahkan elemen kanan-atas ke letak barunya, dengan aturan yang
        /// sama seperti <see cref="MoveTopLeft"/>.
        /// </summary>
        public static RectTransform MoveTopRight(Component c, Rect old, float x, float y, float w, float h)
        {
            return MovePlace((RectTransform)c.transform,
                             new Vector2(1f, 1f), new Vector2(-old.x, -old.y), old.size,
                             new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-x, -y), new Vector2(w, h));
        }

        /// <summary>
        /// Memindahkan elemen dari satu jangkar ke jangkar lain. Objek dari scene
        /// hanya ikut dipindah bila jangkar, letak, dan ukurannya masih persis
        /// susunan lama dari kode, sehingga hasil geser tangan tetap dihormati.
        /// </summary>
        public static RectTransform MovePlace(RectTransform rt, Vector2 oldAnchor, Vector2 oldPos, Vector2 oldSize,
                                              Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            if (SceneTree.FromScene(rt))
            {
                bool untouched = rt.anchorMin == oldAnchor && rt.anchorMax == oldAnchor &&
                                 (rt.anchoredPosition - oldPos).sqrMagnitude < 0.01f &&
                                 (rt.sizeDelta - oldSize).sqrMagnitude < 0.01f;
                if (!untouched) return rt;
            }
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Elemen melebar mengikuti induk, ditempel dari atas.</summary>
        public static RectTransform TopStretch(Component c, float left, float right, float y, float h)
        {
            return Place((RectTransform)c.transform,
                         new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                         new Vector2(left, -y), new Vector2(-(left + right), h));
        }

        /// <summary>Elemen ditempel di kanan-atas induk.</summary>
        public static RectTransform TopRight(Component c, float x, float y, float w, float h)
        {
            return Place((RectTransform)c.transform,
                         new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                         new Vector2(-x, -y), new Vector2(w, h));
        }

        public static RectTransform BottomLeft(Component c, float x, float y, float w, float h)
        {
            return Place((RectTransform)c.transform,
                         new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                         new Vector2(x, y), new Vector2(w, h));
        }

        public static RectTransform BottomRight(Component c, float x, float y, float w, float h)
        {
            return Place((RectTransform)c.transform,
                         new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                         new Vector2(-x, y), new Vector2(w, h));
        }

        public static RectTransform Center(Component c, float x, float y, float w, float h)
        {
            return Place((RectTransform)c.transform,
                         new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                         new Vector2(x, y), new Vector2(w, h));
        }

        /// <summary>Meregangkan elemen memenuhi induknya dengan margin tertentu.</summary>
        public static RectTransform Stretch(Component c, float left, float bottom, float right, float top)
        {
            RectTransform rt = (RectTransform)c.transform;
            if (SceneTree.FromScene(rt)) return rt;

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        // ============================================================
        //  Wadah
        // ============================================================
        public static Image Panel(Transform parent, string name)
        {
            return NewImage(parent, name, UISpriteFactory.Panel(), Color.white);
        }

        public static Image Card(Transform parent, string name)
        {
            return NewImage(parent, name, UISpriteFactory.Card(), Color.white);
        }

        public static Image Slot(Transform parent, string name)
        {
            return NewImage(parent, name, UISpriteFactory.Slot(), Color.white);
        }

        /// <summary>Banner judul panel, seperti tulisan "LOADOUT" pada rancangan.</summary>
        public static Text Banner(Transform parent, string title, float width)
        {
            Image bg = NewImage(parent, "Banner", UISpriteFactory.Banner(), Color.white);
            Place((RectTransform)bg.transform,
                  new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                  new Vector2(0f, 6f), new Vector2(width, 30f));

            Text t = Label(bg.transform, title, UITheme.FontTitle, UITheme.Gold,
                           TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t, 8f, 0f, 8f, 0f);
            return t;
        }

        // ============================================================
        //  Teks
        // ============================================================
        public static Text Label(Transform parent, string text, int size, Color color,
                                 TextAnchor anchor = TextAnchor.MiddleLeft,
                                 FontStyle style = FontStyle.Normal)
        {
            return Label(parent, "Label", text, size, color, anchor, style);
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color,
                                 TextAnchor anchor = TextAnchor.MiddleLeft,
                                 FontStyle style = FontStyle.Normal)
        {
            RectTransform rt = NewRect(parent, name);
            Text t = SceneTree.Comp<Text>(rt);
            t.font      = UIFonts.Runtime;
            t.text      = text;
            t.fontSize  = size;
            t.color     = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow   = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            // Garis tepi gelap tipis: tulisan tetap terbaca walau berada di
            // atas gambar arena yang terang maupun gelap.
            Outline o = SceneTree.Comp<Outline>(rt);
            o.effectColor    = UITheme.TextOutline;
            o.effectDistance = new Vector2(1f, -1f);
            o.useGraphicAlpha = true;
            return t;
        }

        public static Text WrapLabel(Transform parent, string text, int size, Color color,
                                     TextAnchor anchor = TextAnchor.UpperLeft)
        {
            Text t = Label(parent, text, size, color, anchor);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow   = VerticalWrapMode.Truncate;
            return t;
        }

        // ============================================================
        //  Tombol
        // ============================================================
        public static Button TextButton(Transform parent, string caption, int fontSize,
                                        UnityAction onClick, bool primary = false)
        {
            Image bg = NewImage(parent, "Btn_" + caption,
                                primary ? UISpriteFactory.ButtonActive() : UISpriteFactory.Button(),
                                Color.white);

            Button b = SceneTree.Comp<Button>(bg);
            b.targetGraphic = bg;
            b.transition = Selectable.Transition.ColorTint;

            ColorBlock cb = b.colors;
            cb.normalColor      = Color.white;
            cb.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
            cb.pressedColor     = new Color(0.78f, 0.78f, 0.78f, 1f);
            cb.selectedColor    = Color.white;
            cb.disabledColor    = new Color(0.45f, 0.45f, 0.45f, 0.65f);
            cb.fadeDuration     = 0.08f;
            b.colors = cb;

            // Teks bawaan diberi nama "Caption" agar dapat disembunyikan tanpa
            // salah mengenai label lain yang ditaruh di atas tombol.
            Text t = Label(bg.transform, "Caption", caption, fontSize,
                           primary ? UITheme.Gold : UITheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t, 6f, 2f, 6f, 2f);

            // Tulisan tombol dijaga tetap satu baris: bila tidak muat,
            // ukurannya dikecilkan secukupnya, bukan dipotong.
            CaptionFit fit = SceneTree.Comp<CaptionFit>(bg);
            fit.BaseSize = fontSize;
            fit.Caption  = t;

            // Tombol dipakai ulang dari scene, jadi pendengar lama dibuang dulu.
            // Tanpa ini satu klik bisa terhitung dua kali.
            b.onClick.RemoveAllListeners();

            if (onClick != null)
            {
                b.onClick.AddListener(delegate { AudioManager.PlayClick(); });
                b.onClick.AddListener(onClick);
            }
            return b;
        }

        /// <summary>Tombol tab: aktif berlatar merah dengan teks emas.</summary>
        public static Button Tab(Transform parent, string caption, UnityAction onClick)
        {
            return TextButton(parent, caption, UITheme.FontBody, onClick);
        }

        /// <summary>
        /// Menyembunyikan teks bawaan tombol, dipakai ketika isi tombol
        /// digambar sendiri memakai ikon dan label terpisah.
        /// </summary>
        /// <summary>
        /// Tombol berisi lambang saja, tanpa tulisan. Nama dan keterangannya
        /// muncul sebagai tooltip ketika kursor diarahkan ke tombolnya,
        /// sehingga baris menu tetap ringkas walau menunya banyak.
        /// </summary>
        public static Button IconButton(Transform parent, string name, Sprite icon,
                                        string title, string info, UnityAction onClick,
                                        float pad = 9f)
        {
            Image bg = NewImage(parent, "Ikon_" + name, UISpriteFactory.Button(), Color.white);

            Button b = SceneTree.Comp<Button>(bg);
            b.targetGraphic = bg;
            b.transition = Selectable.Transition.ColorTint;

            ColorBlock cb = b.colors;
            cb.normalColor      = Color.white;
            cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            cb.pressedColor     = new Color(0.78f, 0.78f, 0.78f, 1f);
            cb.selectedColor    = Color.white;
            cb.disabledColor    = new Color(0.45f, 0.45f, 0.45f, 0.65f);
            cb.fadeDuration     = 0.08f;
            b.colors = cb;

            Image img = NewImage(bg.transform, "Glyph", icon, Color.white);
            Stretch(img, pad, pad, pad, pad);
            img.preserveAspect = true;
            img.raycastTarget = false;

            // Tombol dipakai ulang dari scene, jadi pendengar lama dibuang dulu.
            // Tanpa ini satu klik bisa terhitung dua kali.
            b.onClick.RemoveAllListeners();

            if (onClick != null)
            {
                b.onClick.AddListener(delegate { AudioManager.PlayClick(); });
                b.onClick.AddListener(onClick);
            }

            HoverInfo.Attach(bg.gameObject, title, UITheme.Gold, info);
            return b;
        }

        /// <summary>Lambang di dalam sebuah tombol ikon.</summary>
        public static Image Glyph(Button b)
        {
            if (b == null) return null;
            Transform g = b.transform.Find("Glyph");
            return g != null ? g.GetComponent<Image>() : null;
        }

        /// <summary>Menandai tombol ikon yang sedang terpilih.</summary>
        public static void SetIconActive(Button b, bool active)
        {
            if (b == null) return;

            Image bg = b.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = active ? UISpriteFactory.ButtonActive() : UISpriteFactory.Button();
                bg.type   = Image.Type.Sliced;
                bg.color  = Color.white;
            }

            Image g = Glyph(b);
            if (g != null) g.color = active ? Color.white : new Color(1f, 1f, 1f, 0.55f);
        }

        /// <summary>Mengganti keterangan tooltip sebuah tombol ikon.</summary>
        public static void SetIconInfo(Button b, string title, string info)
        {
            if (b == null) return;
            HoverInfo.Attach(b.gameObject, title, UITheme.Gold, info);
        }

        /// <summary>Teks bawaan sebuah tombol, terlepas dari label lain di atasnya.</summary>
        public static Text Caption(Button b)
        {
            if (b == null) return null;
            Transform cap = b.transform.Find("Caption");
            return cap != null ? cap.GetComponent<Text>() : b.GetComponentInChildren<Text>(true);
        }

        public static void HideCaption(Button b)
        {
            if (b == null) return;
            Transform cap = b.transform.Find("Caption");
            if (cap != null) cap.gameObject.SetActive(false);
        }

        public static void SetTabActive(Button b, bool active)
        {
            if (b == null) return;
            Image img = b.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = active ? UISpriteFactory.ButtonActive() : UISpriteFactory.Button();
                img.type   = Image.Type.Sliced;
            }
            Text t = Caption(b);
            if (t != null) t.color = active ? UITheme.Gold : UITheme.TextDim;
        }

        public static void SetButtonStyle(Button b, Sprite sprite, Color textColor)
        {
            if (b == null) return;
            Image img = b.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = sprite;
                img.type   = Image.Type.Sliced;
                img.color  = Color.white;
            }
            Text t = Caption(b);
            if (t != null) t.color = textColor;
        }

        public static void SetButtonCaption(Button b, string caption)
        {
            if (b == null) return;
            Text t = Caption(b);
            if (t != null) t.text = caption;

            CaptionFit fit = b.GetComponent<CaptionFit>();
            if (fit != null) fit.Fit();
        }

        public static void SetButtonTint(Button b, Color tint)
        {
            if (b == null) return;
            Image img = b.GetComponent<Image>();
            if (img != null) img.color = tint;
        }

        // ============================================================
        //  Bilah kemajuan
        // ============================================================
        /// <summary>
        /// Ikon koin Emas yang menempel tepat di depan tulisan rata kanan.
        /// Ikon menjadi anak tulisan itu, jadi ikut berpindah bila tulisannya
        /// digeser di Editor; jaraknya disesuaikan <see cref="FollowText"/>.
        /// </summary>
        public static Image CoinBeforeText(Text t)
        {
            Image coin = NewImage(t.transform, "IkonEmas", SpriteFactory.CoinIcon(), Color.white);
            float s = t.fontSize + 3f;
            Place(coin.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                  Vector2.zero, new Vector2(s, s));
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            return coin;
        }

        /// <summary>Menggeser ikon koin ke depan tulisan rata kanan setelah isinya berubah.</summary>
        public static void FollowText(Image coin, Text t)
        {
            if (coin == null || t == null) return;
            float w = Mathf.Min(t.preferredWidth, t.rectTransform.rect.width);
            coin.rectTransform.anchoredPosition = new Vector2(-(w + 3f), 0f);
            coin.enabled = t.text.Length > 0;
        }

        public static Image ProgressBar(Transform parent, Color fill)
        {
            Image track = NewImage(parent, "Bar", UISpriteFactory.BarTrack(), Color.white);
            Stretch(track, 0f, 0f, 0f, 0f);

            Image fg = NewImage(track.transform, "Fill", UISpriteFactory.BarFill(), fill);
            Stretch(fg, 2f, 2f, 2f, 2f);
            fg.type       = Image.Type.Filled;
            fg.fillMethod = Image.FillMethod.Horizontal;
            fg.fillOrigin = 0;
            fg.fillAmount = 1f;
            return fg;
        }

        // ============================================================
        //  Slider & checkbox
        // ============================================================
        public static Slider HSlider(Transform parent, float value, UnityAction<float> onChange)
        {
            Image bg = NewImage(parent, "Slider", UISpriteFactory.BarTrack(), Color.white);
            Slider s = SceneTree.Comp<Slider>(bg);

            Image fill = NewImage(bg.transform, "Fill", UISpriteFactory.BarFill(), UITheme.Gold);
            Stretch(fill, 2f, 2f, 2f, 2f);

            RectTransform handle = NewRect(bg.transform, "Handle");
            Image hImg = SceneTree.Comp<Image>(handle);
            hImg.sprite = UISpriteFactory.Slot();
            hImg.type   = Image.Type.Sliced;
            hImg.color  = UITheme.Text;
            handle.sizeDelta = new Vector2(14f, 4f);

            s.fillRect      = (RectTransform)fill.transform;
            s.handleRect    = handle;
            s.targetGraphic = hImg;
            s.direction     = Slider.Direction.LeftToRight;
            s.minValue      = 0f;
            s.maxValue      = 1f;
            s.SetValueWithoutNotify(Mathf.Clamp01(value));
            s.onValueChanged.RemoveAllListeners();
            if (onChange != null) s.onValueChanged.AddListener(onChange);
            return s;
        }

        public static Toggle CheckBox(Transform parent, bool value, UnityAction<bool> onChange)
        {
            Image box = NewImage(parent, "Toggle", UISpriteFactory.Slot(), Color.white);
            Toggle t = SceneTree.Comp<Toggle>(box);

            Image check = NewImage(box.transform, "Check", UISpriteFactory.BarFill(), UITheme.Gold);
            Stretch(check, 4f, 4f, 4f, 4f);

            t.targetGraphic = box;
            t.graphic       = check;
            t.SetIsOnWithoutNotify(value);
            t.onValueChanged.RemoveAllListeners();
            if (onChange != null) t.onValueChanged.AddListener(onChange);
            return t;
        }

        // ============================================================
        //  Daftar
        // ============================================================
        public static ScrollRect VerticalList(Transform parent, out RectTransform content,
                                              float spacing = 5f, int padding = 6)
        {
            Image viewport = NewImage(parent, "List", UISpriteFactory.Slot(), Color.white);
            ScrollRect sr = SceneTree.Comp<ScrollRect>(viewport);
            SceneTree.Comp<RectMask2D>(viewport);

            content = NewRect(viewport.transform, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot     = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vlg = SceneTree.Comp<VerticalLayoutGroup>(content);
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(padding, padding, padding, padding);
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth  = true;
            vlg.childControlHeight     = true;
            vlg.childControlWidth      = true;

            ContentSizeFitter fitter = SceneTree.Comp<ContentSizeFitter>(content);
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.content     = content;
            sr.viewport    = (RectTransform)viewport.transform;
            sr.horizontal  = false;
            sr.vertical    = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 28f;
            return sr;
        }

        public static ScrollRect GridList(Transform parent, out RectTransform content,
                                          Vector2 cellSize, Vector2 spacing, int columns, int padding = 8)
        {
            Image viewport = NewImage(parent, "Grid", UISpriteFactory.Slot(), Color.white);
            ScrollRect sr = SceneTree.Comp<ScrollRect>(viewport);
            SceneTree.Comp<RectMask2D>(viewport);

            content = NewRect(viewport.transform, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot     = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;

            GridLayoutGroup grid = SceneTree.Comp<GridLayoutGroup>(content);
            grid.cellSize    = cellSize;
            grid.spacing     = spacing;
            grid.padding     = new RectOffset(padding, padding, padding, padding);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis   = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint  = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Mathf.Max(1, columns);

            ContentSizeFitter fitter = SceneTree.Comp<ContentSizeFitter>(content);
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.content     = content;
            sr.viewport    = (RectTransform)viewport.transform;
            sr.horizontal  = false;
            sr.vertical    = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 28f;
            sr.horizontalNormalizedPosition = 0f;
            return sr;
        }

        public static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
                SceneTree.Kill(t.GetChild(i).gameObject);
        }

        public static LayoutElement Size(Component c, float width, float height)
        {
            LayoutElement le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = SceneTree.Comp<LayoutElement>(c);
            if (width  > 0f) { le.minWidth  = width;  le.preferredWidth  = width; }
            if (height > 0f) { le.minHeight = height; le.preferredHeight = height; }
            return le;
        }

        // ============================================================
        //  Slot item
        // ============================================================

        /// <summary>Kotak item dengan bingkai berwarna sesuai rarity.</summary>
        public static Image ItemSlot(Transform parent, ItemInstance item, out Image icon)
        {
            Image frame = NewImage(parent, "ItemSlot",
                                   item != null ? UISpriteFactory.RarityFrame(item.Tier)
                                                : UISpriteFactory.Slot(),
                                   Color.white);

            icon = NewImage(frame.transform, "Icon", IconSprite(item), Color.white);
            icon.type = Image.Type.Simple;
            float inset = IconInset(item, 5f);
            Stretch(icon, inset, inset, inset, inset);
            icon.preserveAspect = true;
            icon.raycastTarget  = false;
            if (item == null) icon.color = new Color(1f, 1f, 1f, 0.16f);
            OwnerBadge(frame.transform, item);

            // Jumlah tumpukan ditulis kecil di sudut kanan bawah kotak.
            if (item != null && item.count > 1)
            {
                Text jumlah = Label(frame.transform, "Jumlah", item.count.ToString(),
                                    UITheme.FontTiny, UITheme.Text, TextAnchor.LowerRight, FontStyle.Bold);
                Stretch(jumlah, 2f, 2f, 3f, 1f);
                jumlah.raycastTarget = false;
            }
            return frame;
        }

        /// <summary>
        /// Ubin bergambar asli untuk barang ini sesuai tingkat kelangkaannya,
        /// atau null bila belum ada. Ubin sudah memuat latar dan bingkai warna
        /// kelangkaannya sendiri, jadi digambar hampir memenuhi kotaknya.
        /// </summary>
        public static Sprite TileSprite(ItemInstance item)
        {
            if (item == null) return null;
            if (item.Kind == ItemKind.Equipment) return SpriteFactory.EquipTile(item.Slot, item.Klass, item.Tier);
            if (item.Kind == ItemKind.Gem)       return SpriteFactory.GemTile(item.Gem, item.Tier);
            return null;
        }

        /// <summary>Jarak ikon ke tepi kotaknya: ubin hampir memenuhi kotak, ikon lain diberi ruang.</summary>
        public static float IconInset(ItemInstance item, float normal)
        {
            return TileSprite(item) != null ? 2f : normal;
        }

        /// <summary>
        /// Mengatur jarak ikon ke tepi kotaknya saat isinya berganti. Berbeda
        /// dengan Stretch, nilai ini selalu diterapkan, termasuk pada objek
        /// yang tersimpan di scene, sebab bergantung pada barang yang tampil.
        /// </summary>
        public static void SetIconInset(Image icon, float left, float bottom, float right, float top)
        {
            RectTransform rt = icon.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>
        /// Potret mini pemilik di sudut kiri atas kotak senjata. Senjata hanya
        /// dapat dipakai satu pahlawan, sedangkan perlengkapan lain bebas
        /// dipakai siapa saja sehingga tidak diberi tanda. size adalah bagian
        /// lebar kotak yang ditempati potret.
        /// </summary>
        public static void OwnerBadge(Transform frame, ItemInstance item, float size = 0.44f)
        {
            if (frame == null || item == null || item.Kind != ItemKind.Equipment || !item.classBound) return;

            Image back = NewImage(frame, "Pemilik", UISpriteFactory.Solid(), new Color(0.08f, 0.06f, 0.05f, 0.92f));
            RectTransform rt = back.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f - size);
            rt.anchorMax = new Vector2(size, 1f);
            rt.offsetMin = new Vector2(1f, 0f);
            rt.offsetMax = new Vector2(0f, -1f);
            back.raycastTarget = false;

            Image face = NewImage(back.transform, "Potret", SpriteFactory.Portrait(item.Klass), Color.white);
            face.type = Image.Type.Simple;
            face.preserveAspect = true;
            face.raycastTarget = false;
            RectTransform fr = face.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = new Vector2(1f, 1f);
            fr.offsetMax = new Vector2(-1f, -1f);
        }

        public static Sprite IconSprite(ItemInstance item)
        {
            if (item == null) return UISpriteFactory.Solid();
            Sprite tile = TileSprite(item);
            if (tile != null) return tile;
            switch (item.Kind)
            {
                case ItemKind.Equipment: return SpriteFactory.EquipIcon(item.Slot, item.Klass);
                case ItemKind.Gem:       return SpriteFactory.Gem(item.Gem);
                case ItemKind.BatuSegel: return item.Penghargaan ? SpriteFactory.PenghargaanGameDev()
                                                                 : SpriteFactory.SealStoneIcon(item.Seal);
                default:                 return SpriteFactory.Chest(item.Chest);
            }
        }

        public static string FormatNumber(long v)
        {
            return v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
        }

        /// <summary>
        /// Jumlah Emas yang diringkas bila sudah banyak (2026-11-07): mulai 1 juta
        /// ditulis "1,3 jt", mulai 1 miliar "2,1 M". Satu angka desimal, dibulatkan
        /// ke bawah supaya tidak terlihat lebih banyak daripada aslinya. Di bawah
        /// 1 juta ditulis lengkap. Biaya dan hadiah tetap memakai FormatNumber.
        /// </summary>
        public static string FormatGold(long v)
        {
            if (v >= 1000000000L) return Ringkas(v, 1000000000L) + " M";
            if (v >= 1000000L)    return Ringkas(v, 1000000L) + " jt";
            return FormatNumber(v);
        }

        static string Ringkas(long v, long satuan)
        {
            long persepuluh = v / (satuan / 10);
            long utuh = persepuluh / 10, desimal = persepuluh % 10;
            return FormatNumber(utuh) + (desimal > 0 ? "," + desimal : "");
        }

        /// <summary>Angka pecahan cara Indonesia, misalnya 1,5.</summary>
        public static string FormatDecimal(float v)
        {
            return v.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
        }
    }
}
