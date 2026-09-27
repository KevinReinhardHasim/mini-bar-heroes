using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HeroHealthBar — Health bar khusus untuk Hero.
/// </summary>
public class HeroHealthBar : MonoBehaviour
{
    [Header("UI Image References")]
    [Tooltip("Image dengan Image Type=Filled, Fill Method=Horizontal, Fill Origin=Left")]
    public Image fillImage;

    [Tooltip("Image background di belakang fill")]
    public Image backgroundImage;

    [Header("Warna Background")]
    public Color backgroundColor = new Color(0f, 0.1f, 0.3f, 0.8f); // Biru gelap

    [Header("Warna Fill (berubah sesuai % HP)")]
    public Color colorHighHp = new Color(0.0f, 0.8f, 1.0f);  // biru cyan
    public Color colorMidHp = new Color(0.2f, 0.9f, 0.2f);   // hijau
    public Color colorLowHp = new Color(1.0f, 0.3f, 0.0f);   // oranye merah

    private void Awake()
    {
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
            Debug.LogError("[HeroHealthBar] GAGAL: Tidak ada komponen UI Image ditemukan!", this);
            return;
        }

        if (backgroundImage != null)
            backgroundImage.color = backgroundColor;

        fillImage.color = colorHighHp;
        fillImage.fillAmount = 1f;
    }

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
}
