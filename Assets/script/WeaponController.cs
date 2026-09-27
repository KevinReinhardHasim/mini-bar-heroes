using UnityEngine;

/// <summary>
/// WeaponController — Script yang ditaruh di GameObject Senjata (child dari Hero).
///
/// Cara penggunaan:
/// 1. Buat child GameObject di dalam Hero, beri nama sesuai senjata (misal "Bow", "Gun", "Staff").
/// 2. Tambahkan script ini ke GameObject senjata tersebut.
/// 3. Buat child lagi bernama "MuzzlePoint" (titik tembak, di ujung laras senjata).
/// 4. Assign bulletPrefab dan muzzlePoint di Inspector.
/// 5. Script ini otomatis cari musuh dan tembak bullet.
/// </summary>
public class WeaponController : MonoBehaviour
{
    [Header("Bullet")]
    [Tooltip("Prefab bullet yang akan ditembakkan")]
    public GameObject bulletPrefab;

    [Tooltip("Titik spawn bullet — buat child GameObject di ujung senjata, assign di sini")]
    public Transform muzzlePoint;

    [Header("Weapon Stats")]
    [Tooltip("Jarak maksimum senjata bisa menembak musuh (world units)")]
    public float attackRange = 8f;

    [Tooltip("Jeda antar tembakan (detik). Makin kecil = makin cepat menembak")]
    public float fireRate = 1f;

    [Tooltip("Damage per bullet")]
    public float damage = 15f;

    // Timer tembak
    private float _fireTimer = 0f;

    // Target musuh saat ini
    private EnemyController _target;

    // Timer refresh target (agar tidak FindObjectsOfType setiap frame)
    private float _targetRefreshTimer = 0f;
    private const float TARGET_REFRESH_INTERVAL = 0.2f;

    private void Update()
    {
        // Refresh target musuh secara berkala (bukan tiap frame, lebih efisien)
        _targetRefreshTimer += Time.deltaTime;
        if (_targetRefreshTimer >= TARGET_REFRESH_INTERVAL)
        {
            _targetRefreshTimer = 0f;
            _target = FindNearestEnemy();
        }

        // Jika tidak ada target, diam dan reset timer tembak
        // agar senjata tidak langsung tembak saat musuh baru muncul
        if (_target == null)
        {
            _fireTimer = 0f;
            return;
        }

        float distance = Vector2.Distance(transform.position, _target.transform.position);

        // Hanya tembak jika musuh dalam jangkauan
        if (distance > attackRange) return;

        // Hitung timer tembak
        _fireTimer += Time.deltaTime;
        if (_fireTimer >= fireRate)
        {
            _fireTimer = 0f;
            Fire();
        }
    }

    /// <summary>
    /// Tembakkan bullet ke arah target.
    /// </summary>
    private void Fire()
    {
        if (bulletPrefab == null)
        {
            Debug.LogWarning("[WeaponController] bulletPrefab belum di-assign di Inspector!", this);
            return;
        }

        // Gunakan MuzzlePoint jika ada, fallback ke posisi senjata sendiri
        Transform spawnPoint = muzzlePoint != null ? muzzlePoint : transform;

        // Spawn bullet di posisi ujung senjata
        GameObject bulletObj = Instantiate(bulletPrefab, spawnPoint.position, Quaternion.identity);
        BulletController bullet = bulletObj.GetComponent<BulletController>();

        if (bullet != null)
        {
            // Arah tembak dari ujung senjata ke posisi musuh
            Vector2 direction = ((Vector2)_target.transform.position - (Vector2)spawnPoint.position).normalized;
            bullet.Init(direction, damage);
        }
        else
        {
            Debug.LogWarning("[WeaponController] Prefab bullet tidak punya komponen BulletController!", this);
        }
    }

    /// <summary>
    /// Cari EnemyController paling dekat di scene.
    /// </summary>
    private EnemyController FindNearestEnemy()
    {
        EnemyController[] enemies = FindObjectsOfType<EnemyController>();
        EnemyController nearest = null;
        float closestDist = float.MaxValue;

        foreach (EnemyController enemy in enemies)
        {
            float dist = Vector2.Distance(transform.position, enemy.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                nearest = enemy;
            }
        }

        return nearest;
    }

    /// <summary>
    /// Visualisasi jangkauan tembak di Scene View (hanya Editor, tidak tampil di Game).
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
