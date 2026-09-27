using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>Angka kerusakan / nama keahlian yang melayang naik lalu memudar.</summary>
    public class FloatingText : MonoBehaviour
    {
        TextMesh _mesh;
        Transform _scaler;
        float    _life = 0.9f;
        float    _age;
        float    _baseSize;
        float    _rise = 1.1f;
        bool     _crit;
        Color    _color;

        /// <summary>
        /// Pengali ukuran seluruh teks melayang. Diperbesar 1,3 kali atas
        /// persetujuan pemilik permainan supaya angka lebih mudah dibaca.
        /// </summary>
        const float SizeScale = 1.3f;

        /// <summary>
        /// Angka damage biasa. Serangan kritikal dibedakan dengan ukuran huruf
        /// lebih besar, warna emas, tanda seru, dan sentakan membesar saat
        /// muncul supaya langsung terlihat berbeda.
        /// </summary>
        public static void Damage(Transform parent, Vector3 worldPos, int amount, bool crit)
        {
            string text = crit ? amount.ToString() + "!" : amount.ToString();
            Color color = crit ? UITheme.Gold : Color.white;
            Spawn(parent, worldPos, text, color, crit ? 0.115f : 0.078f, crit, 1.15f);
        }

        /// <summary>Damage yang diterima pahlawan, dibedakan warnanya.</summary>
        public static void DamageOnHero(Transform parent, Vector3 worldPos, int amount, bool crit)
        {
            string text = crit ? amount.ToString() + "!" : amount.ToString();
            Spawn(parent, worldPos, text, crit ? UITheme.Gold : UITheme.Bad,
                  crit ? 0.115f : 0.078f, crit, 1.15f);
        }

        /// <summary>Teks penanda seperti nama skill atau MISS.</summary>
        public static void Show(Transform parent, Vector3 worldPos, string text, Color color, bool big)
        {
            Spawn(parent, worldPos, text, color, big ? 0.062f : 0.05f, false, 0.9f);
        }

        static void Spawn(Transform parent, Vector3 worldPos, string text, Color color,
                          float size, bool crit, float rise)
        {
            size *= SizeScale;

            GameObject go = new GameObject("FloatingText");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos + new Vector3(Random.Range(-0.2f, 0.2f), 1.0f, 0f);

            GameObject scaler = new GameObject("Scale");
            scaler.transform.SetParent(go.transform, false);

            TextMesh tm = scaler.AddComponent<TextMesh>();
            tm.text          = text;
            tm.font          = UIFonts.Runtime;
            tm.fontSize      = 64;
            tm.fontStyle     = crit ? FontStyle.Bold : FontStyle.Normal;
            tm.characterSize = size;
            tm.anchor        = TextAnchor.LowerCenter;
            tm.alignment     = TextAlignment.Center;
            tm.color         = color;

            MeshRenderer mr = scaler.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (tm.font != null) mr.sharedMaterial = tm.font.material;
                mr.sortingOrder = crit ? 95 : 90;
            }

            FloatingText ft = go.AddComponent<FloatingText>();
            ft._mesh     = tm;
            ft._scaler   = scaler.transform;
            ft._color    = color;
            ft._crit     = crit;
            ft._rise     = rise;
            ft._baseSize = size;
            ft._life     = crit ? 1.25f : 0.95f;
        }

        void Update()
        {
            _age += Time.deltaTime;
            float k = Mathf.Clamp01(_age / _life);

            transform.position += Vector3.up * (_rise * Time.deltaTime);

            if (_scaler != null)
            {
                // Sentakan membesar di awal, lebih kuat untuk kritikal.
                float punch = _crit ? 0.55f : 0.25f;
                float s = 1f + punch * Mathf.Max(0f, 1f - k * 5f);
                _scaler.localScale = Vector3.one * s;
            }

            if (_mesh != null)
            {
                Color c = _color;
                c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                _mesh.color = c;
            }
            if (k >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Akses terpusat ke font bawaan Unity agar tidak perlu aset font tambahan.</summary>
    public static class UIFonts
    {
        static Font _runtime;

        public static Font Runtime
        {
            get
            {
                if (_runtime == null)
                {
                    _runtime = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_runtime == null) _runtime = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _runtime;
            }
        }
    }
}
