using UnityEngine;

/// <summary>
/// EnemyController — Musuh yang berjalan ke arah hero dan memberikan damage saat menyentuh.
///
/// Tipe musuh dan statsnya:
///   Tipe A : HP 50, Damage 10 (lemah)
///   Tipe B : HP 50, Damage 15 (sedang)
///   Tipe C : HP 60, Damage 20 (kuat)
///
/// Cara penggunaan:
/// 1. Buat 3 prefab enemy (EnemyA, EnemyB, EnemyC).
/// 2. Tambahkan script ini ke masing-masing prefab.
/// 3. Set EnemyType di Inspector sesuai tipe (A / B / C).
/// 4. Stats (HP dan Damage) akan dikonfigurasi otomatis sesuai tipe.
/// 5. Pastikan Hero punya Collider2D agar trigger sentuhan terdeteksi.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    // ─── Tipe Musuh ───────────────────────────────────────────────
    public enum EnemyType { A, B, C }

    [Header("Tipe Musuh")]
    [Tooltip("Pilih tipe — HP dan Damage akan diatur otomatis sesuai tipe ini")]
    public EnemyType enemyType = EnemyType.A;

    // ─── Stats ────────────────────────────────────────────────────
    [Header("Stats (diisi otomatis berdasarkan Tipe)")]
    [Tooltip("HP maksimum. A=50, B=50, C=60")]
    public float maxHp = 50f;

    [Tooltip("Damage per sentuhan ke hero. A=10, B=15, C=20")]
    public float meleeDamage = 10f;

    // ─── Pergerakan ───────────────────────────────────────────────
    [Header("Pergerakan")]
    [Tooltip("Kecepatan berjalan menuju hero (unit per detik)")]
    public float moveSpeed = 2f;

    // ─── Touch Damage ─────────────────────────────────────────────
    [Header("Touch Damage")]
    [Tooltip("Jeda minimum antar damage saat menyentuh hero (detik). Default 1 detik.")]
    public float damageCooldown = 1f;

    // ─── Reward ───────────────────────────────────────────────────
    [Header("Reward")]
    [Tooltip("Score yang ditambahkan ke GameManager saat musuh ini mati")]
    public int scoreReward = 10;

    // ─── References ───────────────────────────────────────────────
    [Header("References")]
    [Tooltip("EnemyHealthBar child dari enemy ini (opsional)")]
    public EnemyHealthBar healthBar;

    // ─── Private ──────────────────────────────────────────────────
    private float _currentHp;
    private float _damageTimer = 0f;   // cooldown sentuhan
    private HeroController _targetHero;
    private Rigidbody2D _rb;

    // ══════════════════════════════════════════════════════════════
    //  Unity Lifecycle
    // ══════════════════════════════════════════════════════════════

    private void Awake()
    {
        // Setup Rigidbody2D
        _rb = GetComponent<Rigidbody2D>();
        if (_rb == null)
        {
            _rb = gameObject.AddComponent<Rigidbody2D>();
            Debug.LogWarning($"[EnemyController] Rigidbody2D ditambahkan otomatis ke {gameObject.name}.");
        }

        _rb.isKinematic  = true;
        _rb.gravityScale = 0f;
        _rb.constraints  = RigidbodyConstraints2D.FreezeRotation;

        // Setup Collider2D sebagai Trigger untuk deteksi sentuhan
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            col = gameObject.AddComponent<BoxCollider2D>();
            Debug.LogWarning($"[EnemyController] BoxCollider2D ditambahkan otomatis ke {gameObject.name}.");
        }
        // isTrigger = true → enemy bisa overlap dengan hero dan mendeteksi sentuhan
        col.isTrigger = true;
    }

    private void Start()
    {
        // Auto-configure stats berdasarkan tipe yang dipilih
        ApplyTypeStats();

        _currentHp = maxHp;

        if (healthBar != null)
            healthBar.UpdateBar(_currentHp, maxHp);

        FindNearestHero();
    }

    private void Update()
    {
        // Tambah timer cooldown damage setiap frame
        _damageTimer += Time.deltaTime;

        // Refresh target hero jika null atau sudah mati
        if (_targetHero == null || _targetHero.IsDead)
        {
            FindNearestHero();

            // Jika tidak ada hero sama sekali, jalan terus ke kiri lalu keluar layar
            if (_targetHero == null)
            {
                _rb.MovePosition(_rb.position + Vector2.left * moveSpeed * Time.deltaTime);
                return;
            }
        }

        // Bergerak terus menuju hero (enemy akan overlap saat menyentuh)
        Vector2 direction = ((Vector2)_targetHero.transform.position - _rb.position).normalized;
        _rb.MovePosition(_rb.position + direction * moveSpeed * Time.deltaTime);
    }

    // ══════════════════════════════════════════════════════════════
    //  Touch Damage — OnTriggerStay2D
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Dipanggil setiap frame selama trigger ini overlap dengan collider lain.
    /// Jika menyentuh hero → berikan damage sesuai damageCooldown.
    /// </summary>
    private void OnTriggerStay2D(Collider2D other)
    {
        if (_damageTimer < damageCooldown) return;

        // Cari HeroController di objek yang disentuh (atau parent-nya)
        HeroController hero = other.GetComponent<HeroController>();
        if (hero == null)
            hero = other.GetComponentInParent<HeroController>();

        if (hero != null && !hero.IsDead)
        {
            _damageTimer = 0f;
            hero.TakeDamage(meleeDamage);
            Debug.Log($"[EnemyController] Tipe {enemyType} menyentuh hero — Damage: {meleeDamage}");
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  Public Methods
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Terima damage dari peluru atau sumber lain.
    /// </summary>
    public void TakeDamage(float damage)
    {
        _currentHp -= damage;
        _currentHp  = Mathf.Max(_currentHp, 0f);

        Debug.Log($"[EnemyController] Tipe {enemyType} terkena damage {damage}! Sisa HP: {_currentHp}");

        if (healthBar != null)
            healthBar.UpdateBar(_currentHp, maxHp);

        if (_currentHp <= 0f)
            Die();
    }

    // ══════════════════════════════════════════════════════════════
    //  Private Helpers
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Set HP dan Damage otomatis berdasarkan EnemyType yang dipilih.
    /// Tipe A: HP 50 / Dmg 10 | Tipe B: HP 50 / Dmg 15 | Tipe C: HP 60 / Dmg 20
    /// </summary>
    private void ApplyTypeStats()
    {
        switch (enemyType)
        {
            case EnemyType.A:
                maxHp       = 50f;
                meleeDamage = 10f;
                break;
            case EnemyType.B:
                maxHp       = 50f;
                meleeDamage = 15f;
                break;
            case EnemyType.C:
                maxHp       = 60f;
                meleeDamage = 20f;
                break;
        }
    }

    /// <summary>
    /// Cari HeroController terdekat yang masih hidup di scene.
    /// </summary>
    private void FindNearestHero()
    {
        HeroController[] heroes  = FindObjectsOfType<HeroController>();
        float            closest = float.MaxValue;
        _targetHero              = null;

        foreach (HeroController hero in heroes)
        {
            if (hero.IsDead) continue;
            float dist = Vector2.Distance(transform.position, hero.transform.position);
            if (dist < closest)
            {
                closest     = dist;
                _targetHero = hero;
            }
        }
    }

    /// <summary>
    /// Dipanggil saat HP musuh habis.
    /// </summary>
    private void Die()
    {
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null)
            gm.AddScore(scoreReward);

        Destroy(gameObject);
    }
}
