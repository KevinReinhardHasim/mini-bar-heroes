using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// WorldHealthBar — Health bar dengan UI Image Fill Amount.
/// Semua warna bisa diatur langsung dari Inspector Unity.
/// </summary>
public class WorldHealthBar : MonoBehaviour
{
    [Header("UI Image References")]
    [Tooltip("Image dengan Image Type=Filled, Fill Method=Horizontal, Fill Origin=Left")]
    public Image fillImage;

    [Tooltip("Image background di belakang fill")]
    public Image backgroundImage;

    [Header("Warna Background")]
    [Tooltip("Warna background bar")]
    public Color backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.8f);

    [Header("Warna Fill (berubah sesuai % HP)")]
    [Tooltip("Warna fill saat HP masih tinggi (> 60%)")]
    public Color colorHighHp = Color.green;

    [Tooltip("Warna fill saat HP sedang (30% - 60%)")]
    public Color colorMidHp = new Color(1f, 0.65f, 0f); // orange

    [Tooltip("Warna fill saat HP kritis (< 30%)")]
    public Color colorLowHp = Color.red;

    private void Awake()
    {
        // Otomatis cari Image jika lupa di-assign di Inspector
        if (fillImage == null)
        {
            Image[] images = GetComponentsInChildren<Image>();
            foreach (Image img in images)
            {
                if (img != backgroundImage) 
                    fillImage = img;
            }
        }
    }

    private void Start()
    {
        if (fillImage == null)
        {
            Debug.LogError("[WorldHealthBar] GAGAL: Tidak ada komponen UI Image ditemukan di " + gameObject.name + ". Pastikan kamu menggunakan UI -> Image, bukan SpriteRenderer!", this);
            return;
        }

        // Otomatis ubah warna jika tag parent adalah Enemy
        if (transform.parent != null && transform.parent.CompareTag("Enemy"))
        {
            colorHighHp = Color.red;
            colorMidHp = new Color(0.7f, 0f, 0f); // Merah tua
            colorLowHp = new Color(0.4f, 0f, 0f); // Merah sangat gelap
        }

        if (backgroundImage != null)
            backgroundImage.color = backgroundColor;

        fillImage.color = colorHighHp;
        fillImage.fillAmount = 1f;
    }

    /// <summary>
    /// Update tampilan health bar. Dipanggil setiap kali HP berubah.
    /// </summary>
    public void UpdateBar(float currentHp, float maxHp)
    {
        if (fillImage == null) return;

        float ratio = Mathf.Clamp01(currentHp / maxHp);
        fillImage.fillAmount = ratio;
        
        if (ratio > 0.6f)
            fillImage.color = colorHighHp;
        else if (ratio > 0.3f)
            fillImage.color = colorMidHp;
        else
            fillImage.color = colorLowHp;
    }

    /// <summary>Tampilkan atau sembunyikan health bar.</summary>
    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }
}
