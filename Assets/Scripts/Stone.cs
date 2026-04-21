using UnityEngine;
using System.Collections;

public class Stone : MonoBehaviour
{
    [Header("Ses Ayarları")]
    public AudioClip impactSound;            // Yere düşme sesi
    public float soundIntensity = 1f;        // Sesin şiddeti (AI için)
    public float soundRadius = 50f;          // Sesin duyulma yarıçapı (AI için BÜYÜK)

    [Header("Fizik Ayarları")]
    public float destroyDelay = 15f;         // Taşın yok olma süresi
    public float minImpactVelocity = 3f;     // Ses çıkarması için minimum hız

    [Header("Efektler")]
    public GameObject impactEffect;          // Çarpma efekti (opsiyonel)
    public bool showImpactMarker = true;     // Düşüş noktası işareti

    // Private
    private Rigidbody rb;
    private AudioSource audioSource;
    private bool hasLanded = false;
    private Vector3 landPosition;
    private Vector3 throwVelocity;
    private TrailRenderer trail;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }

        // Fizik ayarları
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        // AudioSource ekle
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.maxDistance = soundRadius;
        audioSource.minDistance = 1f;
        audioSource.volume = 1f;

        // Trail Renderer ekle (uçuş izi)
        SetupTrail();

        // Belirli süre sonra yok et
        Destroy(gameObject, destroyDelay);
    }

    void SetupTrail()
    {
        trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.5f;
        trail.startWidth = 0.15f;
        trail.endWidth = 0.02f;
        trail.material = new Material(Shader.Find("Sprites/Default"));
        
        // Gradient renk
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { 
                new GradientColorKey(Color.white, 0.0f), 
                new GradientColorKey(new Color(0.8f, 0.8f, 0.8f), 1.0f) 
            },
            new GradientAlphaKey[] { 
                new GradientAlphaKey(0.8f, 0.0f), 
                new GradientAlphaKey(0.0f, 1.0f) 
            }
        );
        trail.colorGradient = gradient;
    }

    public void SetThrowVelocity(Vector3 velocity)
    {
        throwVelocity = velocity;
    }

    void OnCollisionEnter(Collision collision)
    {
        // Zaten düştüyse tekrar işlem yapma
        if (hasLanded) return;

        // Hız kontrolü
        float impactSpeed = rb.velocity.magnitude;
        if (impactSpeed < minImpactVelocity) return;

        // İlk büyük çarpma
        hasLanded = true;
        landPosition = collision.contacts[0].point;

        Debug.Log("[Stone] TAŞ DÜŞTÜ! Konum: " + landPosition + " | Hız: " + impactSpeed.ToString("F1"));

        // Ses çal
        PlayImpactSound(impactSpeed);

        // Efekt
        if (impactEffect != null)
        {
            Instantiate(impactEffect, landPosition, Quaternion.identity);
        }

        // Görsel işaret
        if (showImpactMarker)
        {
            StartCoroutine(ShowImpactMarker());
        }

        // Trail'i durdur
        if (trail != null)
        {
            trail.emitting = false;
        }

        // *** EN ÖNEMLİ KISIM - AI'A BİLDİR ***
        NotifySlasherAI(impactSpeed);

        // Taşı yok et (kısa gecikme ile ses çalabilsin)
        Destroy(gameObject, 0.5f);
    }

    void PlayImpactSound(float impactSpeed)
    {
        if (impactSound != null)
        {
            // Hıza göre ses şiddeti
            float volumeMultiplier = Mathf.Clamp(impactSpeed / 15f, 0.5f, 1.5f);
            audioSource.volume = volumeMultiplier;
            audioSource.PlayOneShot(impactSound);
        }
        else
        {
            Debug.Log("[Stone] Ses efekti atanmadı - sadece AI bildirimi gönderiliyor");
        }
    }

    void NotifySlasherAI(float impactSpeed)
    {
        // SlasherAI'ı bul
        SlasherAI slasher = SlasherAI.instance;
        
        if (slasher == null)
        {
            slasher = FindAnyObjectByType<SlasherAI>();
        }

        if (slasher == null)
        {
            Debug.LogWarning("[Stone] SlasherAI bulunamadı!");
            return;
        }

        // Hıza göre ses yarıçapı - daha hızlı = daha gürültülü
        float effectiveRadius = soundRadius * Mathf.Clamp(impactSpeed / 10f, 0.8f, 1.5f);
        
        // AI'ın taşa olan mesafesi
        float distanceToSlasher = Vector3.Distance(landPosition, slasher.transform.position);

        Debug.Log("[Stone] AI'a bildirim gönderiliyor... Mesafe: " + distanceToSlasher.ToString("F1") + "m | Ses yarıçapı: " + effectiveRadius.ToString("F1") + "m");

        // Her zaman bildir - AI kendi mesafe kontrolünü yapacak ama taş sesi çok yüksek
        // Bu özel bir ses - normal oyuncu sesinden farklı
        slasher.InvestigateStoneSound(landPosition);
        
        Debug.Log("[Stone] >>> SLASHER'A TAŞ BİLDİRİMİ GÖNDERİLDİ!");
    }

    IEnumerator ShowImpactMarker()
    {
        // Basit bir görsel marker - düşüş noktasında
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.transform.position = landPosition + Vector3.up * 0.1f;
        marker.transform.localScale = Vector3.one * 0.3f;
        
        // Collider'ı kaldır
        Destroy(marker.GetComponent<Collider>());
        
        // Material
        Renderer rend = marker.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material = new Material(Shader.Find("Sprites/Default"));
            rend.material.color = new Color(1f, 0.5f, 0f, 0.8f); // Turuncu
        }

        // 3 saniye sonra yok et
        yield return new WaitForSeconds(3f);
        
        // Fade out
        float fadeTime = 1f;
        float elapsed = 0f;
        Color startColor = rend.material.color;
        
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startColor.a, 0f, elapsed / fadeTime);
            rend.material.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            yield return null;
        }
        
        Destroy(marker);
    }

    // Gizmos
    void OnDrawGizmos()
    {
        if (hasLanded)
        {
            // Düşüş noktası
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
            Gizmos.DrawWireSphere(landPosition, 1f);
            
            // Ses yarıçapı
            Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
            Gizmos.DrawWireSphere(landPosition, soundRadius);
        }
    }
}
