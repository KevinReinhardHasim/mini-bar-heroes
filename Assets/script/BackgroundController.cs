using UnityEngine;

/// <summary>
/// Parallax Looping Background - Smooth Version
///
/// Cara penggunaan:
/// 1. Buat dua GameObject dengan sprite background yang sama (misalnya bg1 dan bg2).
/// 2. Susun bg2 tepat di sebelah kanan bg1 (posisi X = lebar background).
/// 3. Tambahkan script ini ke GameObject kosong atau ke salah satu parent.
/// 4. Assign kedua background di Inspector pada field background1 dan background2.
/// 5. Atur scrollSpeed sesuai kecepatan yang diinginkan.
/// </summary>
public class ParallaxLoopingBackground : MonoBehaviour
{
    [Header("Background Objects")]
    [Tooltip("Sprite background pertama")]
    public Transform background1;

    [Tooltip("Sprite background kedua (duplikat dari background1, posisi di sebelah kanan)")]
    public Transform background2;

    [Header("Scroll Settings")]
    [Tooltip("Kecepatan scroll background (unit per detik, nilai positif = gerak ke kiri)")]
    public float scrollSpeed = 5f;

    [Tooltip("Lebar satu background dalam world units (biasanya sama dengan lebar sprite)")]
    public float backgroundWidth = 10f;

    // Posisi X awal masing-masing background (disimpan saat Start)
    private float _startX1;
    private float _startX2;

    // Total jarak yang sudah di-scroll sejak game mulai
    private float _totalOffset = 0f;

    private void Start()
    {
        // Simpan posisi awal agar posisi selalu dihitung secara matematis,
        // bukan diakumulasi frame-per-frame (menghindari floating point drift)
        _startX1 = background1.position.x;
        _startX2 = background2.position.x;
    }

    private void Update()
    {
        // Tambah offset total berdasarkan waktu
        _totalOffset += scrollSpeed * Time.deltaTime;

        // Gunakan modulo agar tidak ada floating point drift jangka panjang.
        // Ketika loopOffset reset ke 0, kedua tile berpindah secara matematis sempurna
        // tanpa gap atau overlap — transisi selalu mulus.
        float loopOffset = _totalOffset % backgroundWidth;

        // Set posisi baru secara langsung (lebih presisi daripada += tiap frame)
        background1.position = new Vector3(
            _startX1 - loopOffset,
            background1.position.y,
            background1.position.z
        );

        background2.position = new Vector3(
            _startX2 - loopOffset,
            background2.position.y,
            background2.position.z
        );
    }
}

