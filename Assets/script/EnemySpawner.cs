using UnityEngine;

/// <summary>
/// EnemySpawner — Spawn musuh dari sisi kanan layar secara berkala.
///
/// Sistem Fase:
///   Fase A → spawn Tipe A selama phaseADuration detik, lalu lanjut ke Fase B
///   Fase B → spawn Tipe B selama phaseBDuration detik, lalu lanjut ke Fase C
///   Fase C → spawn Tipe C selama phaseCDuration detik (0 = selamanya)
///   Setelah semua fase selesai → spawning berhenti otomatis
///
/// Cara penggunaan:
/// 1. Buat GameObject kosong bernama "EnemySpawner" di root scene.
/// 2. Tambahkan script ini.
/// 3. Assign prefab EnemyA, EnemyB, EnemyC ke field yang sesuai.
/// 4. Atur spawnInterval dan durasi tiap fase di Inspector.
/// 5. Posisikan GameObject ini di luar layar sebelah kanan (jadi titik spawn).
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    // ─── Enemy Prefabs ─────────────────────────────────────────────
    [Header("Enemy Prefabs")]
    [Tooltip("Prefab musuh Tipe A (HP 50, Damage 10)")]
    public GameObject enemyPrefabA;

    [Tooltip("Prefab musuh Tipe B (HP 50, Damage 15)")]
    public GameObject enemyPrefabB;

    [Tooltip("Prefab musuh Tipe C (HP 60, Damage 20)")]
    public GameObject enemyPrefabC;

    // ─── Spawn Settings ────────────────────────────────────────────
    [Header("Spawn Settings")]
    [Tooltip("Jeda antar spawn musuh (detik) — berlaku untuk semua fase")]
    public float spawnInterval = 3f;

    [Tooltip("Variasi acak posisi Y saat spawn")]
    public float spawnYVariance = 0.5f;

    // ─── Durasi Tiap Fase ──────────────────────────────────────────
    [Header("Durasi Tiap Fase (detik)")]
    [Tooltip("Berapa lama Tipe A di-spawn (detik). Setelah habis, lanjut ke Fase B.")]
    public float phaseADuration = 30f;

    [Tooltip("Berapa lama Tipe B di-spawn (detik). Setelah habis, lanjut ke Fase C.")]
    public float phaseBDuration = 30f;

    [Tooltip("Berapa lama Tipe C di-spawn (detik). Set 0 agar Tipe C muncul selamanya.")]
    public float phaseCDuration = 0f;

    // ─── Spawn Point ───────────────────────────────────────────────
    [Header("Spawn Point")]
    [Tooltip("Override posisi spawn. Jika kosong, gunakan posisi GameObject ini.")]
    public Transform spawnPoint;

    // ─── Private State ─────────────────────────────────────────────
    private enum Phase { A, B, C, Done }
    private Phase _currentPhase = Phase.A;

    private float _spawnTimer  = 0f;   // hitung mundur antar spawn
    private float _phaseTimer  = 0f;   // hitung durasi fase saat ini

    // ══════════════════════════════════════════════════════════════
    //  Unity Lifecycle
    // ══════════════════════════════════════════════════════════════

    private void Update()
    {
        if (_currentPhase == Phase.Done) return;

        // ── Hitung durasi fase ─────────────────────────────────────
        _phaseTimer += Time.deltaTime;
        CheckPhaseTransition();

        if (_currentPhase == Phase.Done) return;

        // ── Hitung timer spawn ────────────────────────────────────
        _spawnTimer += Time.deltaTime;
        if (_spawnTimer >= spawnInterval)
        {
            _spawnTimer = 0f;
            SpawnEnemy();
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  Phase Transition
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Cek apakah fase saat ini sudah selesai dan harus pindah ke fase berikutnya.
    /// </summary>
    private void CheckPhaseTransition()
    {
        switch (_currentPhase)
        {
            case Phase.A:
                if (_phaseTimer >= phaseADuration)
                {
                    _phaseTimer   = 0f;
                    _currentPhase = Phase.B;
                    Debug.Log("[EnemySpawner] Masuk Fase B — Tipe B mulai spawn.");
                }
                break;

            case Phase.B:
                if (_phaseTimer >= phaseBDuration)
                {
                    _phaseTimer   = 0f;
                    _currentPhase = Phase.C;
                    Debug.Log("[EnemySpawner] Masuk Fase C — Tipe C mulai spawn.");
                }
                break;

            case Phase.C:
                // phaseCDuration == 0 berarti Tipe C muncul selamanya
                if (phaseCDuration > 0f && _phaseTimer >= phaseCDuration)
                {
                    _currentPhase = Phase.Done;
                    Debug.Log("[EnemySpawner] Semua fase selesai — spawning berhenti.");
                }
                break;
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  Spawn
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Spawn satu musuh sesuai fase saat ini.
    /// </summary>
    private void SpawnEnemy()
    {
        GameObject prefabToSpawn = GetCurrentPhasePrefab();
        if (prefabToSpawn == null)
        {
            Debug.LogWarning($"[EnemySpawner] Prefab untuk Fase {_currentPhase} belum di-assign di Inspector!");
            return;
        }

        Vector3 basePosition  = spawnPoint != null ? spawnPoint.position : transform.position;
        float   randomY       = UnityEngine.Random.Range(-spawnYVariance, spawnYVariance);
        Vector3 spawnPosition = new Vector3(basePosition.x, basePosition.y + randomY, basePosition.z);

        Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity);
    }

    /// <summary>
    /// Kembalikan prefab yang sesuai dengan fase saat ini.
    /// </summary>
    private GameObject GetCurrentPhasePrefab()
    {
        switch (_currentPhase)
        {
            case Phase.A: return enemyPrefabA;
            case Phase.B: return enemyPrefabB;
            case Phase.C: return enemyPrefabC;
            default:      return null;
        }
    }

    // ══════════════════════════════════════════════════════════════
    //  Public Utilities
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// Aktifkan / nonaktifkan spawning (dipanggil oleh GameManager saat Game Over).
    /// </summary>
    public void SetSpawning(bool active)
    {
        this.enabled = active;
    }

    /// <summary>
    /// Reset spawner ke kondisi awal Fase A (gunakan saat restart level).
    /// </summary>
    public void ResetSpawner()
    {
        _currentPhase = Phase.A;
        _spawnTimer   = 0f;
        _phaseTimer   = 0f;
        this.enabled  = true;
    }
}
