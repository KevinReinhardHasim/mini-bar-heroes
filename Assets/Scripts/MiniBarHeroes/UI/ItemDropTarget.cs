using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Tempat melepas barang yang diseret (<see cref="ItemDrag"/>): petak Tas,
    /// bidang Tas, slot perlengkapan, dan kotak bahan Kubus. Jendela yang
    /// memasangnya mengisi <see cref="Terima"/> setiap kali disusun.
    ///
    /// Komponen ini ikut tersimpan di scene, jadi berkasnya dipisah dan
    /// isiannya tidak diserialisasi.
    /// </summary>
    public class ItemDropTarget : MonoBehaviour
    {
        /// <summary>Dipanggil saat barang dilepas di sini; true bila barangnya diterima.</summary>
        [System.NonSerialized] public System.Func<ItemDrag, bool> Terima;
    }
}
