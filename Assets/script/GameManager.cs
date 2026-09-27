using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// GameManager — Mengelola state game: score, game over, dan restart.
///
/// Cara penggunaan:
/// 1. Buat GameObject kosong bernama "GameManager".
/// 2. Tambahkan script ini.
/// 3. Buat Canvas UI dengan:
///    - Text/TextMeshPro untuk score (assign ke scoreText)
///    - Panel Game Over dengan tombol restart (assign ke gameOverPanel)
/// 4. Assign EnemySpawner ke field spawner.
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Text untuk menampilkan score")]
    public Text scoreText;

    [Tooltip("Panel Game Over (aktifkan saat hero mati)")]
    public GameObject gameOverPanel;

    [Header("Game Over Settings")]
    [Tooltip("Berapa detik sebelum level di-restart otomatis setelah Game Over")]
    public float restartDelay = 3f;

    [Header("References")]
    [Tooltip("EnemySpawner di scene")]
    public EnemySpawner spawner;

    // Score saat ini
    private int _score = 0;

    // Status game
    private bool _isGameOver = false;

    private void Start()
    {
        _score = 0;
        _isGameOver = false;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        UpdateScoreUI();
    }

    /// <summary>
    /// Tambahkan score. Dipanggil saat musuh mati.
    /// </summary>
    public void AddScore(int amount)
    {
        if (_isGameOver) return;

        _score += amount;
        UpdateScoreUI();
    }

    /// <summary>
    /// Dipanggil saat salah satu hero mati.
    /// Cek apakah semua hero sudah mati (Game Over).
    /// </summary>
    public void OnHeroDied()
    {
        // Cek apakah masih ada hero yang hidup
        HeroController[] heroes = FindObjectsOfType<HeroController>();
        bool allDead = true;

        foreach (HeroController hero in heroes)
        {
            if (!hero.IsDead)
            {
                allDead = false;
                break;
            }
        }

        if (allDead && !_isGameOver)
        {
            TriggerGameOver();
        }
    }

    /// <summary>
    /// Tampilkan layar Game Over dan jadwalkan restart otomatis.
    /// </summary>
    private void TriggerGameOver()
    {
        _isGameOver = true;

        // Hentikan spawning musuh
        if (spawner != null)
            spawner.SetSpawning(false);

        // Tampilkan panel Game Over
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        // Restart otomatis setelah beberapa detik
        StartCoroutine(AutoRestartCoroutine());
    }

    private IEnumerator AutoRestartCoroutine()
    {
        yield return new WaitForSeconds(restartDelay);
        RestartLevel();
    }

    /// <summary>
    /// Restart scene saat ini (dipanggil oleh tombol atau auto-restart).
    /// </summary>
    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>
    /// Update tampilan score di UI.
    /// </summary>
    private void UpdateScoreUI()
    {
        if (scoreText != null)
            scoreText.text = "Score: " + _score.ToString();
    }
}
