using UnityEngine;

/// <summary>
/// HeroController — Karakter hero yang berdiri di kiri layar.
///
/// Hero menerima damage saat disentuh oleh musuh (EnemyController).
/// Hero mati ketika HP habis, dan memberitahu GameManager untuk trigger Game Over.
///
/// Cara penggunaan:
/// 1. Tambahkan script ini ke GameObject hero.
/// 2. Pastikan hero punya Collider2D (non-trigger) agar sentuhan musuh terdeteksi.
/// 3. Assign HeroHealthBar ke field healthBar (opsional tapi disarankan).
/// 4. Buat child senjata dengan WeaponController untuk tembakan otomatis.
/// </summary>
public class HeroController : MonoBehaviour
{
    [Header("Stats")]
    [Tooltip("HP maksimum hero")]
    public float maxHp = 100f;

    [Header("References")]
    [Tooltip("HeroHealthBar milik hero ini")]
    public HeroHealthBar healthBar;

    // HP saat ini
    private float _currentHp;

    // Status hero — diakses oleh EnemyController & WeaponController
    public bool IsDead { get; private set; } = false;

    // ══════════════════════════════════════════════════════════════
    //  Unity Lifecycle
    // ══════════════════════════════════════════════════════════════

    private void Start()
    {
        _currentHp = maxHp;
        IsDead     = false;

        if (healthBar != null)
            healthBar.UpdateBar(_currentHp, maxHp);
    }

    // ══════════════════════════════════════════════════════════════
    //  Public Methods
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Terima damage dari musuh. Dipanggil oleh EnemyController saat menyentuh hero.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (IsDead) return;

        _currentHp -= damage;
        _currentHp  = Mathf.Max(_currentHp, 0f);

        Debug.Log($"[HeroController] Terkena damage {damage}! Sisa HP: {_currentHp}");

        if (healthBar != null)
            healthBar.UpdateBar(_currentHp, maxHp);

        if (_currentHp <= 0f)
            Die();
    }

    // ══════════════════════════════════════════════════════════════
    //  Private Helpers
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Hero mati — nonaktifkan dan beritahu GameManager.
    /// </summary>
    private void Die()
    {
        IsDead = true;

        Debug.Log("[HeroController] Hero mati! Game Over.");

        // Nonaktifkan hero dari scene
        gameObject.SetActive(false);

        // Beritahu GameManager untuk tampilkan Game Over
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null)
            gm.OnHeroDied();
        else
            Debug.LogWarning("[HeroController] GameManager tidak ditemukan di scene!");
    }
}
