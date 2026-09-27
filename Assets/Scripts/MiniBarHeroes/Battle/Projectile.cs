using System.Collections.Generic;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Proyektil (anak panah, bola api, bola es, dan tembakan musuh jarak jauh).
    ///
    /// Deteksi tumbukan memakai kotak badan setiap unit, bukan satu titik,
    /// sehingga proyektil selalu mengenai karakter pertama yang dilewatinya dan
    /// tidak pernah menembus begitu saja. Jalur antar-frame ikut diperiksa
    /// (swept test) agar proyektil cepat tidak melompati sasaran.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        BattleManager _battle;
        StatBlock     _attacker;
        float         _rawAttack;
        bool          _hitsHeroes;
        Unit          _owner;
        bool          _canCrit = true;
        float         _speed;
        Vector2       _dir;
        float         _life;
        int           _pierceLeft;
        readonly List<Unit> _alreadyHit = new List<Unit>();

        /// <summary>Setengah lebar proyektil, dipakai saat memeriksa tumbukan.</summary>
        float _radius = 0.22f;

        public static Projectile Spawn(BattleManager battle, Sprite sprite, Vector2 from, Vector2 dir,
                                       float speed, float rawAttack, StatBlock attacker,
                                       bool hitsHeroes, int pierce, float scale, int sortingOrder,
                                       Unit owner = null)
        {
            GameObject go = new GameObject("Projectile");
            go.transform.SetParent(battle.ProjectileRoot, false);
            go.transform.position = from;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = Vector3.one * scale;

            Projectile p = go.AddComponent<Projectile>();
            p._battle     = battle;
            p._attacker   = attacker;
            p._rawAttack  = rawAttack;
            p._hitsHeroes = hitsHeroes;
            p._owner      = owner;
            p._speed      = speed;
            p._dir        = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            p._pierceLeft = Mathf.Max(0, pierce);
            p._life       = 6f;
            p._radius     = Mathf.Max(0.18f, 0.22f * scale);

            float ang = Mathf.Atan2(p._dir.y, p._dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            return p;
        }

        public Projectile NoCrit() { _canCrit = false; return this; }

        void Update()
        {
            if (_battle == null) { Destroy(gameObject); return; }

            _life -= Time.deltaTime;
            if (_life <= 0f) { Destroy(gameObject); return; }

            Vector2 from = transform.position;
            Vector2 to   = from + _dir * (_speed * Time.deltaTime);

            if (SweepAndHit(from, to)) return;      // proyektil sudah hancur

            transform.position = to;

            if (Mathf.Abs(to.x) > _battle.HalfWidth + 4f) Destroy(gameObject);
        }

        /// <summary>
        /// Memeriksa seluruh sasaran di sepanjang jalur perpindahan frame ini.
        /// Sasaran terdekat dari titik asal diproses lebih dulu agar proyektil
        /// mengenai karakter terdepan, bukan yang di belakangnya.
        /// </summary>
        bool SweepAndHit(Vector2 from, Vector2 to)
        {
            List<Unit> targets = _hitsHeroes ? _battle.LivingHeroUnits() : _battle.LivingEnemyUnits();

            Unit  bestUnit = null;
            float bestT    = float.MaxValue;

            for (int i = 0; i < targets.Count; i++)
            {
                Unit u = targets[i];
                if (u == null || u.IsDead || _alreadyHit.Contains(u)) continue;

                float t;
                if (!SegmentHitsBody(from, to, u, out t)) continue;
                if (t < bestT) { bestT = t; bestUnit = u; }
            }

            if (bestUnit == null) return false;

            // Proyektil menembus: seluruh sasaran pada jalur ini ikut terkena.
            if (_pierceLeft > 0)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    Unit u = targets[i];
                    if (u == null || u.IsDead || _alreadyHit.Contains(u)) continue;

                    float t;
                    if (!SegmentHitsBody(from, to, u, out t)) continue;

                    _alreadyHit.Add(u);
                    u.ReceiveAttack(_rawAttack, _attacker, _canCrit, _owner);
                    _pierceLeft--;
                    if (_pierceLeft <= 0) break;
                }
                return false;
            }

            // Tanpa tembus: berhenti pada sasaran pertama.
            _alreadyHit.Add(bestUnit);
            bestUnit.ReceiveAttack(_rawAttack, _attacker, _canCrit, _owner);
            transform.position = Vector2.Lerp(from, to, Mathf.Clamp01(bestT));
            Destroy(gameObject);
            return true;
        }

        /// <summary>
        /// Uji potong antara ruas gerak proyektil dan kotak badan sebuah unit.
        /// Mengembalikan posisi relatif tumbukan pada ruas tersebut (0..1).
        /// </summary>
        bool SegmentHitsBody(Vector2 from, Vector2 to, Unit u, out float t)
        {
            t = 0f;

            Vector2 c = u.BodyCenter;
            Vector2 half = u.BodyHalfSize + new Vector2(_radius, _radius);

            Vector2 d = to - from;
            float tMin = 0f, tMax = 1f;

            for (int axis = 0; axis < 2; axis++)
            {
                float o  = axis == 0 ? from.x - c.x : from.y - c.y;
                float dd = axis == 0 ? d.x : d.y;
                float h  = axis == 0 ? half.x : half.y;

                if (Mathf.Abs(dd) < 0.00001f)
                {
                    if (Mathf.Abs(o) > h) return false;     // sejajar dan di luar kotak
                    continue;
                }

                float t1 = (-h - o) / dd;
                float t2 = ( h - o) / dd;
                if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }

                tMin = Mathf.Max(tMin, t1);
                tMax = Mathf.Min(tMax, t2);
                if (tMin > tMax) return false;
            }

            t = tMin;
            return true;
        }
    }
}
