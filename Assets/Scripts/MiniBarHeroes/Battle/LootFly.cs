using System;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jatuhan hadiah saat musuh kalah: bola Pengalaman atau koin Emas
    /// terlempar ke atas, memantul sekali di lantai, diam sebentar, lalu
    /// terbang ke tujuannya (bola ke pahlawan, koin ke kotak Emas di HUD).
    ///
    /// Hanya tampilan. Emas dan Pengalamannya sendiri sudah diberikan
    /// <see cref="BattleManager.GrantReward"/> pada saat musuh kalah.
    /// </summary>
    public class LootFly : MonoBehaviour
    {
        const float Gravity   = 16f;
        const float Bounce    = 0.35f;
        const float RestTime  = 0.25f;
        const float FlyTime   = 0.5f;
        const float ArcHeight = 0.6f;

        enum Phase { Air, Rest, Fly }

        public SpriteRenderer Renderer;
        public BattleManager  Battle;

        /// <summary>Titik tujuan terbang, dibaca ulang tiap frame karena pahlawan bergerak.</summary>
        public Func<Vector3> Goal;

        /// <summary>Dipanggil sekali ketika jatuhan tiba di tujuannya.</summary>
        public Action OnArrive;

        Phase   _phase;
        Vector3 _vel, _from, _baseScale;
        float   _floor, _t;
        int     _bounces;

        public void Launch(Vector3 velocity, float floorY)
        {
            _vel       = velocity;
            _floor     = floorY;
            _baseScale = transform.localScale;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            // Selama masih di lantai, jatuhan ikut terbawa gulir arena.
            if (_phase != Phase.Fly && Battle != null && Battle.WorldScrollSpeed > 0.001f)
                transform.position += Vector3.left * (Battle.WorldScrollSpeed * dt);

            switch (_phase)
            {
                case Phase.Air:
                    _vel.y -= Gravity * dt;
                    Vector3 p = transform.position + _vel * dt;
                    if (p.y <= _floor && _vel.y < 0f)
                    {
                        p.y = _floor;
                        _bounces++;
                        if (_bounces == 1) { _vel.y = -_vel.y * Bounce; _vel.x *= 0.5f; }
                        else               { _phase = Phase.Rest; _t = 0f; }
                    }
                    transform.position = p;
                    break;

                case Phase.Rest:
                    _t += dt;
                    if (_t >= RestTime) { _phase = Phase.Fly; _t = 0f; _from = transform.position; }
                    break;

                case Phase.Fly:
                    _t += dt;
                    float k = Mathf.Clamp01(_t / FlyTime);
                    float e = k * k;                         // makin cepat mendekati tujuan
                    Vector3 to = Goal != null ? Goal() : _from;
                    Vector3 q = Vector3.Lerp(_from, to, e);
                    q.y += ArcHeight * Mathf.Sin(Mathf.PI * k);
                    q.z = _from.z;
                    transform.position = q;
                    transform.localScale = _baseScale * Mathf.Lerp(1f, 0.75f, e);
                    if (k >= 1f) Arrive();
                    break;
            }
        }

        void Arrive()
        {
            if (OnArrive != null) OnArrive();

            // Kilau kecil di titik tiba.
            if (Renderer != null && transform.parent != null)
            {
                GameObject go = new GameObject("LootKilau");
                go.transform.SetParent(transform.parent, false);
                go.transform.position = transform.position;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Renderer.sprite;
                sr.sortingOrder = Renderer.sortingOrder;
                FadeAway f = go.AddComponent<FadeAway>();
                f.Renderer   = sr;
                f.StartScale = transform.localScale.x;
                f.EndScale   = transform.localScale.x * 1.8f;
                f.Duration   = 0.25f;
            }
            Destroy(gameObject);
        }
    }
}
