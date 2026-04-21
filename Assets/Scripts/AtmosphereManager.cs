using UnityEngine;
using System.Collections;

public class AtmosphereManager : MonoBehaviour
{
    public static AtmosphereManager instance;

    [Header("Arkaplan Rüzgarı (Base Layer)")]
    public AudioSource windLoopSource;
    public float baseWindVolume = 0.3f;
    public float windFluctuationSpeed = 0.5f; 

    [Header("Şimşek Ayarları (Event)")]
    public AudioSource thunderSource; 
    public Light worldLight; // Directional Light
    public AudioClip[] thunderClips; 
    public float minEventInterval = 20f; // Aralıkları biraz açtım
    public float maxEventInterval = 50f;

    [Header("Şimşek Görsel Detayları (YENİ)")]
    public Color lightningColor = new Color(0.8f, 0.9f, 1f); // Soğuk mavi/beyaz ton
    private Color originalLightColor; // Işığın orijinal rengini saklamak için
    private float originalIntensity;  // Orijinal parlaklığı saklamak için

    [Header("Anlık Durum (SoundManager Okur)")]
    [Range(0, 1)] public float currentAmbientNoise = 0f;

    private float timer;
    private float nextEventTime;
    private bool isEventActive = false;

    void Awake() 
    { 
        if (instance == null) instance = this; 
    }

    void Start()
    {
        timer = 0;
        nextEventTime = Random.Range(minEventInterval, maxEventInterval);
        
        if (windLoopSource)
        {
            windLoopSource.loop = true;
            windLoopSource.Play();
        }

        // Işığın orijinal ayarlarını kaydet
        if (worldLight)
        {
            originalLightColor = worldLight.color;
            originalIntensity = worldLight.intensity;
        }
    }

    void Update()
    {
        if (!isEventActive)
        {
            float noise = Mathf.PerlinNoise(Time.time * windFluctuationSpeed, 0);
            float targetLevel = Mathf.Lerp(0.1f, 0.4f, noise);
            currentAmbientNoise = targetLevel;
            if (windLoopSource) windLoopSource.volume = targetLevel;

            timer += Time.deltaTime;
            if (timer >= nextEventTime)
            {
                StartCoroutine(TriggerThunderStorm());
                timer = 0;
                nextEventTime = Random.Range(minEventInterval, maxEventInterval);
            }
        }
    }

    // --- GERÇEKÇİ ŞİMŞEK EFEKTİ (TAMAMEN YENİLENDİ) ---
    IEnumerator TriggerThunderStorm()
    {
        isEventActive = true;
        Debug.Log("⚡ FIRTINA HAZIRLIĞI...");

        // 1. Rüzgar Uğultusu Artışı (Gerilim)
        float buildupDuration = 2.5f;
        float t = 0;
        while (t < buildupDuration)
        {
            t += Time.deltaTime;
            currentAmbientNoise = Mathf.Lerp(0.3f, 0.8f, t / buildupDuration);
            if (windLoopSource) windLoopSource.volume = currentAmbientNoise;
            yield return null;
        }

        // 2. ŞİMŞEK GÖRSELİ (Light Flicker)
        if (worldLight)
        {
            worldLight.color = lightningColor; // Rengi soğuklaştır

            // Kaç kere ana çakma olacak? (1 ile 3 arası)
            int strikeCount = Random.Range(1, 4); 

            for (int i = 0; i < strikeCount; i++)
            {
                // Ana Patlama (Çok parlak)
                worldLight.intensity = Random.Range(6f, 10f); 
                yield return new WaitForSeconds(Random.Range(0.05f, 0.1f));

                // Titreme Efekti (Ardıl sönümlenme)
                // Işığı tamamen kapatmadan, parlak ve orta parlaklık arasında hızlıca gidip gel
                int flickerCount = Random.Range(3, 6);
                for (int j = 0; j < flickerCount; j++)
                {
                    worldLight.intensity = Random.Range(2f, 5f);
                    yield return new WaitForSeconds(Random.Range(0.02f, 0.05f));
                }
                
                // Eğer birden fazla çakacaksa, arada çok kısa bir es ver (Karanlık anı)
                if (i < strikeCount - 1)
                {
                    worldLight.intensity = originalIntensity;
                    yield return new WaitForSeconds(Random.Range(0.1f, 0.3f));
                }
            }
            
            // Işığı normale döndür
            worldLight.intensity = originalIntensity;
            worldLight.color = originalLightColor;
        }

        // 3. GÖK GÜRÜLTÜSÜ SESİ
        // Işık çaktıktan hemen sonra ses girer (Gerçekçilik için minik bir gecikme bile eklenebilir ama şimdilik anlık olsun)
        if (thunderSource && thunderClips.Length > 0)
        {
            thunderSource.pitch = Random.Range(0.9f, 1.1f); // Sesi hafifçe değiştir ki hep aynı gelmesin
            thunderSource.PlayOneShot(thunderClips[Random.Range(0, thunderClips.Length)]);
        }

        // 4. MASKELEME ZİRVESİ (Koşma Zamanı!)
        currentAmbientNoise = 1.0f; 

        // Gürültünün sönümlenmesi için bekle
        yield return new WaitForSeconds(4.0f);

        isEventActive = false;
    }
}