using UnityEngine;

/// <summary>
/// BulletController — Proyektil yang ditembakkan oleh Hero.
///
/// PENTING: Script ini membutuhkan Rigidbody2D agar OnTriggerEnter2D bisa bekerja.
/// Rigidbody2D akan dikonfigurasi otomatis oleh script (gravityScale=0, kinematic=false).
/// Pastikan Collider2D bullet memiliki Is Trigger = TRUE.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class BulletController : MonoBehaviour
{
    [Header("Bullet Settings")]
    [Tooltip("Kecepatan terbang bullet (unit per detik)")]
    public float bulletSpeed = 10f;

    [Tooltip("Damage yang diberikan ke musuh saat terkena")]
    public float damage = 10f;

    [Tooltip("Jarak maksimum bullet sebelum dihancurkan (mencegah memory leak)")]
    public float maxTravelDistance = 20f;

    // Posisi awal untuk menghitung jarak tempuh
    private Vector3 _startPosition;

    // Rigidbody2D diperlukan agar OnTriggerEnter2D aktif
    private Rigidbody2D _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        if (_rb == null)
        {
            _rb = gameObject.AddComponent<Rigidbody2D>();
            Debug.LogWarning($"[BulletController] Rigidbody2D ditambahkan otomatis ke {gameObject.name}.");
        }

        // Konfigurasi otomatis — tidak perlu atur manual di Inspector
        _rb.gravityScale = 0f;                          // tidak jatuh
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // deteksi akurat
        _rb.constraints = RigidbodyConstraints2D.FreezeRotation;          // tidak berputar

        // FOOLPROOF: Pastikan punya Collider2D yang isTrigger = true
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            col = gameObject.AddComponent<CircleCollider2D>();
            Debug.LogWarning($"[BulletController] CircleCollider2D ditambahkan otomatis ke {gameObject.name}.");
        }
        col.isTrigger = true;
    }

    /// <summary>
    /// Inisialisasi bullet. Dipanggil oleh HeroController setelah Instantiate.
    /// </summary>
    public void Init(Vector2 direction, float dmg)
    {
        damage = dmg;
        _startPosition = transform.position;

        // Gerak menggunakan velocity (bukan transform.Translate)
        // agar OnTriggerEnter2D bisa terpanggil dengan benar
        _rb.linearVelocity = direction.normalized * bulletSpeed;
    }

    private void Update()
    {
        // Hancurkan bullet jika sudah terlalu jauh dari titik tembak
        if (Vector3.Distance(transform.position, _startPosition) >= maxTravelDistance)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"[BulletController] OnTriggerEnter2D dipanggil! Nabrak: {other.gameObject.name}");

        // Coba ambil EnemyController dari objek langsung ATAU dari parent-nya.
        // Fallback ke parent diperlukan jika bullet mengenai child collider enemy
        // (misalnya HealthBar atau child sprite yang punya collider tersendiri).
        EnemyController enemy = other.GetComponent<EnemyController>();
        if (enemy == null)
            enemy = other.GetComponentInParent<EnemyController>();

        if (enemy != null)
        {
            Debug.Log($"[BulletController] Berhasil kena musuh! Menghancurkan bullet.");
            enemy.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
