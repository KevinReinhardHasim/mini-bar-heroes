using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Satu-satunya komponen yang perlu ada di dalam scene Mini Bar Heroes.
    ///
    /// Seluruh objek permainan (kamera, arena, unit, antarmuka, audio, dan
    /// overlay taskbar) dibangun dari kode pada saat permainan dijalankan,
    /// sehingga scene tetap ringan dan seluruh rancangan pada BAB III dapat
    /// ditelusuri langsung dari berkas skrip.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameBootstrap : MonoBehaviour
    {
        void Awake()
        {
            if (GetComponent<GameApp>() == null)
                gameObject.AddComponent<GameApp>();
        }
    }
}
