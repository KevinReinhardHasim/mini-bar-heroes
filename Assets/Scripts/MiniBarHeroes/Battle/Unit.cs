using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>Bilah HP kecil berbasis SpriteRenderer yang mengikuti sebuah unit.</summary>
    public class WorldBar
    {
        readonly Transform      _root;
        readonly SpriteRenderer _fill;
        readonly float          _width;
        float _display = 1f;

        public WorldBar(Transform parent, float width, float height, float yOffset,
                        Color fillColor, int sortingOrder)
        {
            _width = width;

            GameObject root = new GameObject("HpBar");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, yOffset, 0f);
            _root = root.transform;

            SpriteRenderer bg = MakeQuad(root.transform, new Color(0.04f, 0.03f, 0.05f, 0.85f), sortingOrder);
            bg.name = "Background";
            bg.transform.localScale = new Vector3(width, height, 1f);

            _fill = MakeQuad(root.transform, fillColor, sortingOrder + 1);
            _fill.name = "Fill";
            _fill.transform.localScale = new Vector3(width, height * 0.7f, 1f);
            SetRatio(1f, true);
        }

        static SpriteRenderer MakeQuad(Transform parent, Color c, int order)
        {
            GameObject go = new GameObject("Quad");
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.White();
            sr.color  = c;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Bilah menyusut halus agar perubahan HP tidak terlihat patah.</summary>
        public void SetRatio(float ratio, bool instant = false)
        {
            ratio = Mathf.Clamp01(ratio);
            _display = instant ? ratio : Mathf.MoveTowards(_display, ratio, Time.deltaTime * 1.6f + 0.02f);
            if (instant) _display = ratio;

            Transform t = _fill.transform;
            Vector3 s = t.localScale;
            s.x = _width * _display;
            t.localScale = s;
            t.localPosition = new Vector3(-_width * 0.5f + s.x * 0.5f, 0f, 0f);

            _fill.color = _display > 0.5f ? UITheme.BarHp
                        : (_display > 0.22f ? UITheme.BarHpLow : UITheme.BarHpCritical);
        }

        public void SetColor(Color c) { _fill.color = c; }
        public void SetVisible(bool v) { if (_root != null) _root.gameObject.SetActive(v); }
    }

    /// <summary>Entitas pertarungan dasar: pahlawan, musuh reguler, maupun bos.</summary>
    public abstract class Unit : MonoBehaviour
    {
        public StatBlock Stats;
        public float     Hp;
        public bool      IsDead;
        public bool      IsHero;
        public float     Range = 1f;

        protected SpriteRenderer Body;
        protected Transform      BodyPivot;
        protected Transform      Shadow;
        protected WorldBar       Bar;
        protected BattleManager  Battle;

        float _bodyHeight = 1f;
        float _bodyHalfWidth = 0.35f;
        float _flash;
        float _bobPhase;
        float _lungeAmount;
        Color _baseColor = Color.white;

        // Animasi frame dari aset asli. Selama unit memakai gambar placeholder,
        // _idle bernilai null dan tubuhnya hanya diayun-ayunkan.
        Sprite   _idle;
        Sprite[] _walk   = new Sprite[0];
        Sprite[] _attack = new Sprite[0];
        Sprite   _pose;
        float    _poseTimer;
        float    _walkClock;

        /// <summary>Jumlah frame jalan per detik.</summary>
        const float WalkFps = 8f;

        // Tubuh naik 2 piksel (40 piksel per satuan) pada frame kaki terangkat.
        const float WalkBob = 0.05f;
        int _walkFrame;

        /// <summary>Diisi turunan: true selama unit sedang bergerak (untuk animasi jalan).</summary>
        protected bool Walking;

        public float HpRatio { get { return Stats.MaxHp <= 0f ? 0f : Mathf.Clamp01(Hp / Stats.MaxHp); } }

        /// <summary>Titik tengah badan unit, dipakai untuk membidik dan tumbukan.</summary>
        public Vector2 BodyCenter
        {
            get { return (Vector2)transform.position + new Vector2(0f, _bodyHeight * 0.5f); }
        }

        /// <summary>Setengah ukuran kotak badan unit.</summary>
        public Vector2 BodyHalfSize
        {
            get { return new Vector2(_bodyHalfWidth, _bodyHeight * 0.5f); }
        }

        /// <summary>
        /// Setengah lebar kotak badan untuk gambar dan tinggi tertentu. Kotak
        /// badan sedikit lebih ramping dari gambarnya agar tembakan terasa adil,
        /// tetapi cukup lebar sehingga tidak pernah tertembus.
        /// </summary>
        public static float BodyHalfWidthFor(Sprite sprite, float targetHeight)
        {
            float h = sprite != null && sprite.bounds.size.y > 0.0001f ? sprite.bounds.size.y : 1f;
            float spriteW = sprite != null ? sprite.bounds.size.x * targetHeight / h : targetHeight * 0.6f;
            return Mathf.Clamp(spriteW * 0.34f, 0.22f, targetHeight * 0.45f);
        }

        /// <summary>
        /// Jarak tambahan saat pahlawan mengukur jangkauannya ke unit ini.
        /// Bernilai 0 untuk musuh biasa; bos yang bertubuh lebar diukur dari
        /// tepi badannya, sehingga pahlawan jarak dekat tidak berdiri di dalam
        /// gambar bos.
        /// </summary>
        public virtual float ReachAllowance { get { return 0f; } }

        /// <summary>Unit yang terakhir memberi damage, dipakai untuk membagi Experience.</summary>
        public Unit LastAttacker { get; private set; }

        // ============================================================
        //  Penyusunan tampilan
        // ============================================================

        /// <summary>
        /// Menyiapkan sprite unit dan menskalakannya agar tingginya persis
        /// sesuai tinggi yang diinginkan dalam unit permainan. Dengan cara ini
        /// aset dengan resolusi apa pun dapat langsung dipakai tanpa mengubah
        /// kode, termasuk aset final dari tim DKV.
        /// </summary>
        protected void BuildVisual(BattleManager battle, Sprite sprite, int sortingOrder,
                                   float targetHeight, float barWidth, Color barColor,
                                   bool flipX, bool showBar = true)
        {
            Battle = battle;

            GameObject pivot = new GameObject("Pivot");
            pivot.transform.SetParent(transform, false);
            BodyPivot = pivot.transform;

            GameObject bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(pivot.transform, false);
            Body = bodyGo.AddComponent<SpriteRenderer>();
            Body.sprite = sprite;
            Body.sortingOrder = sortingOrder;
            Body.flipX = flipX;
            _baseColor = Body.color;
            _idle = null;

            float h = sprite != null && sprite.bounds.size.y > 0.0001f ? sprite.bounds.size.y : 1f;
            float scale = targetHeight / h;
            bodyGo.transform.localScale = new Vector3(scale, scale, 1f);

            _bodyHeight = targetHeight;
            _bodyHalfWidth = BodyHalfWidthFor(sprite, targetHeight);

            // Seluruh sprite karakter memakai pivot bawah-tengah, sehingga
            // setelah diskalakan karakter otomatis berdiri tepat di y = 0.
            bodyGo.transform.localPosition = Vector3.zero;

            GameObject shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
            SpriteRenderer shr = shadowGo.AddComponent<SpriteRenderer>();
            shr.sprite = SpriteFactory.Shadow();
            shr.sortingOrder = sortingOrder - 1;
            shr.color = new Color(0f, 0f, 0f, 0.30f);
            shadowGo.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            shadowGo.transform.localScale = Vector3.one * Mathf.Clamp(targetHeight * 0.85f, 0.6f, 2.4f);
            Shadow = shadowGo.transform;

            if (showBar)
                Bar = new WorldBar(transform, barWidth, 0.09f, targetHeight + 0.16f, barColor,
                                   sortingOrder + 5);
        }

        /// <summary>
        /// Memasang frame animasi aset asli: gambar diam (sprite saat
        /// BuildVisual), frame jalan, dan frame serang. Seluruh frame satu
        /// karakter sudah diperkecil dengan skala yang sama dan berpivot di
        /// tengah kakinya, sehingga ukuran dan pijakannya tidak berubah saat
        /// frame berganti.
        /// </summary>
        protected void SetFrames(Sprite[] walk, Sprite[] attack)
        {
            _idle   = Body != null ? Body.sprite : null;
            _walk   = walk   ?? new Sprite[0];
            _attack = attack ?? new Sprite[0];
        }

        /// <summary>True bila unit ini memakai frame animasi aset asli.</summary>
        protected bool HasFrames { get { return _idle != null; } }

        /// <summary>Warna dasar tubuh, misalnya rona varian musuh.</summary>
        protected void SetBodyColor(Color c)
        {
            _baseColor = c;
            if (Body != null) Body.color = c;
        }

        /// <summary>Menahan satu frame selama durasi tertentu, lalu kembali diam/jalan.</summary>
        protected void HoldPose(Sprite s, float duration)
        {
            if (s == null || _idle == null) return;
            _pose = s;
            _poseTimer = Mathf.Max(0.02f, duration);
            Body.sprite = s;
        }

        /// <summary>Frame ancang-ancang (frame serang pertama) sebelum pukulan.</summary>
        protected void PoseWindup(float duration)
        {
            if (_attack.Length > 0) HoldPose(_attack[0], duration + 0.15f);
        }

        /// <summary>Frame pukulan (frame serang terakhir) saat serangan mengenai.</summary>
        protected void PoseStrike(float duration)
        {
            if (_attack.Length > 0) HoldPose(_attack[_attack.Length - 1], duration);
        }

        /// <summary>Lama ancang-ancang serangan untuk selang serang tertentu.</summary>
        protected static float WindupFor(float interval)
        {
            return Mathf.Clamp(interval * 0.35f, 0.06f, 0.2f);
        }

        /// <summary>Lama frame pukulan ditahan untuk selang serang tertentu.</summary>
        protected static float StrikeFor(float interval)
        {
            return Mathf.Clamp(interval * 0.6f, 0.1f, 0.3f);
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;

            if (_flash > 0f)
            {
                _flash -= dt * 6f;
                if (Body != null)
                    Body.color = Color.Lerp(_baseColor, new Color(1f, 0.72f, 0.72f, 1f),
                                            Mathf.Clamp01(_flash));
            }

            AnimateFrames(dt);
            AnimateBody(dt);
            if (Bar != null && !IsDead) Bar.SetRatio(HpRatio);
        }

        /// <summary>Memilih frame: pose serang bila sedang ditahan, lalu jalan, lalu diam.</summary>
        void AnimateFrames(float dt)
        {
            if (_idle == null || Body == null) return;

            Sprite s;
            if (_poseTimer > 0f)
            {
                _poseTimer -= dt;
                s = _pose;
            }
            else if (Walking && _walk.Length > 0)
            {
                _walkClock += dt;
                _walkFrame = (int)(_walkClock * WalkFps) % _walk.Length;
                s = _walk[_walkFrame];
            }
            else
            {
                _walkClock = 0f;
                s = _idle;
            }

            if (Body.sprite != s) Body.sprite = s;
        }

        /// <summary>Ayunan halus saat berjalan dan sentakan kecil saat menyerang.</summary>
        void AnimateBody(float dt)
        {
            if (BodyPivot == null) return;

            if (Walking) _bobPhase += dt * 7.5f;
            else         _bobPhase = Mathf.MoveTowards(_bobPhase, Mathf.Round(_bobPhase / Mathf.PI) * Mathf.PI, dt * 6f);

            // Frame jalan aset asli sudah menggambarkan langkah, jadi tubuhnya
            // cukup naik sedikit pada frame ganjil (kaki terangkat), tanpa
            // dimiringkan. Unit tanpa frame jalan (bos) tetap diayun dan dimiringkan.
            bool langkah = _walk.Length > 0;
            float bob  = !Walking ? 0f
                       : langkah  ? (_walkFrame % 2 == 1 ? WalkBob : 0f)
                                  : Mathf.Abs(Mathf.Sin(_bobPhase)) * 0.045f;
            float tilt = Walking && !langkah ? Mathf.Sin(_bobPhase) * 1.6f : 0f;

            if (_lungeAmount > 0f) _lungeAmount = Mathf.MoveTowards(_lungeAmount, 0f, dt * 5f);
            float dir = IsHero ? 1f : -1f;

            BodyPivot.localPosition = new Vector3(dir * _lungeAmount * 0.22f, bob, 0f);
            BodyPivot.localRotation = Quaternion.Euler(0f, 0f, tilt - dir * _lungeAmount * 6f);
        }

        /// <summary>Sentakan kecil ke arah lawan ketika unit menyerang.</summary>
        protected void PlayAttackLunge() { _lungeAmount = 1f; }

        // ============================================================
        //  Kerusakan
        // ============================================================

        /// <summary>
        /// Atribut yang dipakai saat unit ini diserang. Turunan dapat menaikkan
        /// sementara nilainya, misalnya Pertahanan Kapitan Jonker yang berlipat
        /// dua selama Peningkatan Hebat.
        /// </summary>
        protected virtual StatBlock DefenseStats { get { return Stats; } }

        public DamageResult ReceiveAttack(float rawAttack, StatBlock attacker, bool canCrit, Unit source = null)
        {
            if (IsDead) return new DamageResult();
            if (source != null) LastAttacker = source;

            DamageResult res = DamageMath.Compute(rawAttack, attacker, DefenseStats, canCrit);
            if (res.Dodged)
            {
                if (Battle != null)
                    Battle.ShowFloatingText(transform.position, "MELESET",
                                            new Color(0.82f, 0.86f, 0.92f), false);
                return res;
            }

            ApplyDamage(res.Amount);

            if (Battle != null)
                Battle.ShowDamage(transform.position, Mathf.RoundToInt(res.Amount), res.Crit, IsHero);

            return res;
        }

        /// <summary>Kerusakan langsung tanpa mitigasi tambahan (misalnya efek area).</summary>
        public void ApplyDamage(float amount)
        {
            if (IsDead) return;

            Hp -= Mathf.Max(0f, amount);
            _flash = 1f;

            if (Hp <= 0f)
            {
                Hp = 0f;
                Die();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Hp = Mathf.Min(Stats.MaxHp, Hp + amount);
        }

        /// <summary>Menyembunyikan seluruh tampilan unit dari arena.</summary>
        protected void HideVisual()
        {
            if (Bar != null) Bar.SetVisible(false);
            if (BodyPivot != null) BodyPivot.gameObject.SetActive(false);
            if (Shadow != null) Shadow.gameObject.SetActive(false);
        }

        protected abstract void Die();
    }
}
