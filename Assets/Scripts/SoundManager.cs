using UnityEngine;
using UnityEngine.UI;

public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;

    [Header("Canlı Veriler (SlasherAI Burayı Okur)")]
    [Tooltip("Dışarıdaki rüzgar/fırtına sesi.")]
    public float ambientNoise = 0f; 

    [Tooltip("Oyuncunun çıkardığı toplam ses (Mikrofon + Hatalar).")]
    public float playerNoise = 0f;  

    [Header("Yapay Gürültü (Minigame Cezaları)")]
    // Jeneratörü patlatırsan bu değer 1.0 olur ve zamanla düşer.
    public float artificialNoise = 0f; 

    [Header("HUD Sliderları (Görsel Analiz)")]
    public Slider ambientSlider; // Mavi Bar (Rüzgar)
    public Slider playerSlider;  // Yeşil Bar (Sen)
    public Image playerFillImage; // Oyuncu barının iç rengi (Kırmızı/Yeşil olması için)

    [Header("Maske UI (Klasik İkon)")]
    public Image maskIcon; 
    public Color safeColor = new Color(0, 1, 0, 0.5f); // Şeffaf Yeşil
    public Color dangerColor = new Color(1, 0, 0, 1f); // Net Kırmızı

    [Header("Referanslar")]
    public PlayerController player;

    void Awake() 
    { 
        if (instance == null) instance = this; 
    }

    void Update()
    {
        // -----------------------------------------------------------
        // 1. VERİ HESAPLAMA (MATH)
        // -----------------------------------------------------------

        // A. Ortam Sesini Al (AtmosphereManager varsa)
        if (AtmosphereManager.instance != null)
        {
            ambientNoise = AtmosphereManager.instance.currentAmbientNoise;
        }

        // B. Oyuncu Sesini Hesapla
        float micNoise = 0f;
        if (player != null) 
        {
            micNoise = player.currentNoise; // Sadece mikrofon verisi
        }

        // C. Toplam Gürültü Kararı:
        // Eğer minigame'de hata yaptıysan (artificialNoise), mikrofonu ezer geçer.
        // Hata yapmadıysan mikrofon geçerlidir.
        playerNoise = Mathf.Max(micNoise, artificialNoise);

        // D. Yapay Gürültüyü Sönümle (Zamanla azalsın)
        if (artificialNoise > 0)
        {
            artificialNoise -= Time.deltaTime * 0.3f; // 3 saniyede sıfırlanır
            if (artificialNoise < 0) artificialNoise = 0;
        }

        // -----------------------------------------------------------
        // 2. GÖRSELLEŞTİRME (UI)
        // -----------------------------------------------------------

        UpdateSliders();
        UpdateMaskVisuals();
    }

    // Minigame scriptleri (Generator.cs) buradan ceza yazar
    public void TriggerArtificialNoise(float level)
    {
        artificialNoise = level; // Örn: 1.0f (Maksimum ses)
        Debug.Log("⚠️ GÜRÜLTÜ CEZASI ALINDI!");
    }

    void UpdateSliders()
    {
        // 1. Ortam Barını (Mavi) Yumuşakça Doldur
        if (ambientSlider != null) 
        {
            ambientSlider.value = Mathf.Lerp(ambientSlider.value, ambientNoise, Time.deltaTime * 5f);
        }

        // 2. Oyuncu Barını (Yeşil) Yumuşakça Doldur
        if (playerSlider != null) 
        {
            playerSlider.value = Mathf.Lerp(playerSlider.value, playerNoise, Time.deltaTime * 10f);
        }

        // 3. Renk Değişimi (Feedback)
        // Eğer oyuncu sesi, ortam sesini geçerse BAR KIRMIZI OLSUN
        if (playerFillImage != null)
        {
            // +0.05f tolerans payıdır. Rüzgarla aynı seviyedeyken hemen yanma diye.
            if (playerNoise > ambientNoise + 0.05f) 
            {
                playerFillImage.color = Color.red; // YAKALANDIN / TEHLİKE
            }
            else
            {
                playerFillImage.color = Color.green; // GÜVENDE / MASKELENDİN
            }
        }
    }

    void UpdateMaskVisuals()
    {
        if (maskIcon == null) return;

        // Maskeleme Kuralı: Sesin rüzgardan azsa güvendesin
        bool isMasked = playerNoise <= ambientNoise + 0.05f;

        if (isMasked)
        {
            // Güvende (Yeşil)
            maskIcon.color = Color.Lerp(maskIcon.color, safeColor, Time.deltaTime * 10f);
            
            // Maske ne kadar güçlüyse (Rüzgar ne kadar çoksa) o kadar parlak/görünür olsun
            float alpha = Mathf.Clamp(ambientNoise + 0.3f, 0.4f, 1f);
            SetIconAlpha(alpha);
        }
        else
        {
            // Tehlike (Kırmızı)
            maskIcon.color = Color.Lerp(maskIcon.color, dangerColor, Time.deltaTime * 20f);
            SetIconAlpha(1f); // Tam görünür
        }
    }

    void SetIconAlpha(float alpha)
    {
        Color c = maskIcon.color;
        c.a = alpha;
        maskIcon.color = c;
    }
}