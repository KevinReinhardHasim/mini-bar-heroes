using UnityEngine;

/// <summary>
/// Looping Floor Controller - Multi-Tile Smooth Version
///
/// Cara penggunaan:
/// 1. Buat beberapa GameObject lantai dengan sprite yang sama (misalnya 6 tile).
/// 2. Susun tile-tile tersebut berurutan ke kanan, masing-masing berjarak = lebar tile.
/// 3. Tambahkan script ini ke GameObject kosong (misalnya "FloorController").
/// 4. Di Inspector, isi array "Floor Tiles" dengan semua tile lantai (drag & drop).
/// 5. Atur scrollSpeed dan pengaturan lain dari Inspector — tidak perlu edit script.
/// </summary>
public class FloorController : MonoBehaviour
{
    [Header("Floor Tile Objects")]
    [Tooltip("Drag semua tile lantai ke sini (bisa 2, 5, atau berapa saja). " +
             "Pastikan tile-tile sudah tersusun berurutan dari kiri ke kanan di Scene.")]
    public Transform[] floorTiles;

    [Header("Scroll Settings")]
    [Tooltip("Kecepatan scroll lantai (unit per detik). " +
             "Samakan dengan scrollSpeed Background agar konsisten.")]
    public float scrollSpeed = 5f;

    [Header("Tile Size")]
    [Tooltip("Aktifkan agar lebar tile diambil otomatis dari SpriteRenderer. " +
             "Matikan jika ingin mengatur lebar secara manual.")]
    public bool autoDetectWidth = true;

    [Tooltip("Lebar satu tile lantai dalam world units. " +
             "Hanya berlaku jika Auto Detect Width dimatikan.")]
    public float floorTileWidth = 10f;

    // Panjang total semua tile yang membentuk satu loop penuh
    private float _totalLoopWidth;

    // Cache posisi X awal masing-masing tile
    private float[] _startX;

    // Cache posisi Y dan Z (tidak berubah)
    private float _tileY;
    private float _tileZ;

    // Total jarak yang sudah di-scroll
    private float _totalOffset = 0f;

    private void Start()
    {
        if (floorTiles == null || floorTiles.Length == 0)
        {
            Debug.LogError("[FloorController] Floor Tiles belum diisi di Inspector!");
            enabled = false;
            return;
        }

        // Auto-detect lebar tile dari SpriteRenderer tile pertama
        if (autoDetectWidth)
        {
            SpriteRenderer sr = floorTiles[0].GetComponent<SpriteRenderer>();
            if (sr != null)
                floorTileWidth = sr.bounds.size.x;
            else
                Debug.LogWarning("[FloorController] SpriteRenderer tidak ditemukan pada tile pertama. " +
                                 "Menggunakan nilai floorTileWidth manual.");
        }

        // Total lebar loop = lebar satu tile x jumlah tile
        _totalLoopWidth = floorTileWidth * floorTiles.Length;

        // Cache posisi awal semua tile
        _startX = new float[floorTiles.Length];
        for (int i = 0; i < floorTiles.Length; i++)
            _startX[i] = floorTiles[i].position.x;

        // Cache Y dan Z dari tile pertama (semua tile harus sejajar)
        _tileY = floorTiles[0].position.y;
        _tileZ = floorTiles[0].position.z;
    }

    private void LateUpdate()
    {
        // Tambah offset berdasarkan waktu
        _totalOffset += scrollSpeed * Time.deltaTime;

        // Reset offset setelah satu loop penuh (cegah float drift jangka panjang)
        if (_totalOffset >= _totalLoopWidth)
            _totalOffset -= _totalLoopWidth;

        float loopOffset = _totalOffset % _totalLoopWidth;

        // Update posisi semua tile
        for (int i = 0; i < floorTiles.Length; i++)
        {
            float newX = _startX[i] - loopOffset;

            // Jika tile sudah keluar ke kiri melewati batas,
            // pindahkan ke ujung kanan loop (wrapping)
            float leftBound = _startX[0] - floorTileWidth;
            if (newX < leftBound)
                newX += _totalLoopWidth;

            floorTiles[i].position = new Vector3(newX, _tileY, _tileZ);
        }
    }

#if UNITY_EDITOR
    // Visualisasi di Scene View agar mudah debugging dari Inspector
    private void OnDrawGizmosSelected()
    {
        if (floorTiles == null || floorTiles.Length == 0) return;

        Gizmos.color = new Color(0f, 1f, 0.5f, 0.4f);
        foreach (Transform tile in floorTiles)
        {
            if (tile == null) continue;
            Gizmos.DrawWireCube(tile.position, new Vector3(floorTileWidth, 1f, 0f));
        }
    }
#endif
}
