using UnityEngine;

public class PlayerLean : MonoBehaviour
{
    [Header("Peek Ayarları (Daha Agresif)")]
    public float leanAngle = 30f;    // Kafayı ne kadar bükecek? (Eskiden 15'ti, artırdık)
    public float leanOffset = 0.7f;  // Yana ne kadar kayacak? (Eskiden 0.5'ti)
    public float leanSpeed = 10f;    // Ne kadar hızlı eğilecek? (Snappy olsun)
    
    [Header("Duvar Kontrolü")]
    public float wallCheckDist = 0.6f; 
    public LayerMask obstacleLayer;    

    private float currentAngle = 0f;
    private float currentOffset = 0f;

    void Update()
    {
        float targetAngle = 0f;
        float targetOffset = 0f;

        // --- GİRDİLER (DÜZELTİLDİ) ---
        // Q: Sola Eğil -> Pozisyon Sola (-X), Kafa Sağa Yatar (+Z)
        // E: Sağa Eğil -> Pozisyon Sağa (+X), Kafa Sola Yatar (-Z)

        if (Input.GetKey(KeyCode.Q)) // SOLA EĞİLME
        {
            // Duvar kontrolü: Solumda duvar var mı?
            if (!Physics.Raycast(transform.parent.position, -transform.parent.right, wallCheckDist, obstacleLayer))
            {
                targetOffset = -leanOffset; // Sola git (Negatif X)
                targetAngle = leanAngle;    // Kafayı sola yatır (Pozitif Z)
            }
        }
        else if (Input.GetKey(KeyCode.E)) // SAĞA EĞİLME
        {
            // Duvar kontrolü: Sağımda duvar var mı?
            if (!Physics.Raycast(transform.parent.position, transform.parent.right, wallCheckDist, obstacleLayer))
            {
                targetOffset = leanOffset;  // Sağa git (Pozitif X)
                targetAngle = -leanAngle;   // Kafayı sağa yatır (Negatif Z)
            }
        }

        // --- YUMUŞATMA (LERP) ---
        // Sadece X ekseninde hareket ve Z ekseninde rotasyon
        currentOffset = Mathf.Lerp(currentOffset, targetOffset, Time.deltaTime * leanSpeed);
        currentAngle = Mathf.Lerp(currentAngle, targetAngle, Time.deltaTime * leanSpeed);

        // --- UYGULA ---
        ApplyLean();
    }

    void ApplyLean()
    {
        // 1. POZİSYON (Sadece X değişir)
        Vector3 newPos = transform.localPosition;
        newPos.x = currentOffset; 
        transform.localPosition = newPos;

        // 2. ROTASYON (Sadece Z değişir - Boyun bükme)
        Vector3 newRot = transform.localRotation.eulerAngles;
        newRot.z = currentAngle;
        transform.localRotation = Quaternion.Euler(newRot);
    }
}