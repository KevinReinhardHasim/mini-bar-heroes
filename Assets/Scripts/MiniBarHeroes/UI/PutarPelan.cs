using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>Memutar gambar antarmuka pelan-pelan, misalnya sinar di belakang Batu Segel GameDev.</summary>
    public class PutarPelan : MonoBehaviour
    {
        public float DerajatPerDetik = 24f;

        void Update()
        {
            transform.Rotate(0f, 0f, -DerajatPerDetik * Time.unscaledDeltaTime);
        }
    }
}
