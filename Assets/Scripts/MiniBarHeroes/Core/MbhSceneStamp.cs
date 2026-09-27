using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Penanda susunan kerangka yang tersimpan di dalam scene.
    ///
    /// Nomor di sini dibandingkan dengan <see cref="SceneTree.Version"/> saat
    /// permainan dijalankan. Bila tidak cocok, berarti susunan objek pada kode
    /// sudah berubah sejak scene terakhir ditulis, sehingga kerangkanya disusun
    /// ulang supaya tidak ada sisa tombol lama yang ikut tergambar.
    /// </summary>
    [DisallowMultipleComponent]
    public class MbhSceneStamp : MonoBehaviour
    {
        [Tooltip("Diisi otomatis oleh menu Mini Bar Heroes. Tidak perlu diubah sendiri.")]
        public int version;
    }
}
