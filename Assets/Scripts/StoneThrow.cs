using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class StoneThrow : MonoBehaviour
{
    public static StoneThrow instance;

    [Header("Taş Ayarları")]
    public GameObject stonePrefab;           // Taş prefab'ı
    public float minThrowForce = 10f;        // Minimum fırlatma gücü
    public float maxThrowForce = 25f;        // Maximum fırlatma gücü
    public float chargeSpeed = 15f;          // Güç şarj hızı

    [Header("Envanter")]
    public int maxStones = 5;                // Maksimum taş sayısı
    public int currentStones = 5;            // Mevcut taş sayısı
    public float refillTime = 50f;           // Taşların dolma süresi (saniye)

    [Header("Trajectory (Yörünge) Ayarları")]
    public LineRenderer trajectoryLine;      // Çizgi renderer (Inspector'dan ata veya otomatik oluşur)
    public int trajectoryPoints = 50;        // Yörünge noktası sayısı
    public float trajectoryTimeStep = 0.05f; // Her nokta arası zaman
    public Color trajectoryColor = new Color(1f, 1f, 1f, 0.5f);
    public float trajectoryWidth = 0.05f;

    [Header("UI")]
    public TextMeshProUGUI stoneCountText;   // "5/5" yazısı için
    public Image stoneIcon;                  // Taş ikonu
    public Image chargeBar;                  // Şarj göstergesi (opsiyonel)
    public Image refillProgressBar;          // Dolum progress bar'ı

    [Header("Ses")]
    public AudioClip chargeSound;            // Şarj sesi (opsiyonel)
    public AudioClip throwSound;             // Atış sesi
    public AudioSource audioSource;

    [Header("Kontroller")]
    public KeyCode throwKey = KeyCode.G;     // Taş atma tuşu
    public bool canThrow = true;

    // Private değişkenler
    private Camera playerCamera;
    private bool isCharging = false;
    private float currentCharge = 0f;
    private bool isRefilling = false;
    private float refillTimer = 0f;
    private Vector3 currentAimDirection;

    void Awake()
    {
        if (instance == null) instance = this;
    }

    void Start()
    {
        // Kamera referansı
        playerCamera = Camera.main;
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        // AudioSource kontrolü
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        // LineRenderer yoksa oluştur
        SetupTrajectoryLine();

        // Başlangıç değerleri
        currentStones = maxStones;
        UpdateUI();
        HideTrajectory();
    }

    void SetupTrajectoryLine()
    {
        if (trajectoryLine == null)
        {
            // Yeni GameObject oluştur
            GameObject lineObj = new GameObject("TrajectoryLine");
            lineObj.transform.SetParent(transform);
            trajectoryLine = lineObj.AddComponent<LineRenderer>();
        }

        // LineRenderer ayarları
        trajectoryLine.startWidth = trajectoryWidth;
        trajectoryLine.endWidth = trajectoryWidth * 0.5f;
        trajectoryLine.positionCount = 0;
        trajectoryLine.useWorldSpace = true;
        
        // Material - basit unlit
        trajectoryLine.material = new Material(Shader.Find("Sprites/Default"));
        trajectoryLine.startColor = trajectoryColor;
        trajectoryLine.endColor = new Color(trajectoryColor.r, trajectoryColor.g, trajectoryColor.b, 0.1f);
    }

    void Update()
    {
        // Kontrol kilidi kontrolü
        PlayerController pc = GetComponent<PlayerController>();
        if (pc != null && !pc.canControl)
        {
            if (isCharging)
            {
                CancelThrow();
            }
            return;
        }

        // Dolum progress'i güncelle
        if (isRefilling && refillProgressBar != null)
        {
            refillProgressBar.fillAmount = refillTimer / refillTime;
        }

        // Taş atma mekaniği
        HandleThrowInput();
    }

    void HandleThrowInput()
    {
        // Taş yoksa işlem yapma
        if (currentStones <= 0 || !canThrow)
        {
            if (isCharging)
            {
                CancelThrow();
            }
            return;
        }

        // G'ye basılı tutulursa şarj et
        if (Input.GetKey(throwKey))
        {
            if (!isCharging)
            {
                StartCharging();
            }
            
            // Şarj et
            currentCharge += chargeSpeed * Time.deltaTime;
            currentCharge = Mathf.Clamp(currentCharge, 0f, maxThrowForce);
            
            // Nişan yönünü güncelle
            UpdateAimDirection();
            
            // Yörüngeyi göster
            ShowTrajectory();
            
            // UI güncelle
            UpdateChargeUI();
        }
        
        // G bırakılınca fırlat
        if (Input.GetKeyUp(throwKey) && isCharging)
        {
            ThrowStone();
        }
    }

    void StartCharging()
    {
        isCharging = true;
        currentCharge = minThrowForce;
        
        // Şarj sesi
        if (chargeSound != null && audioSource != null)
        {
            audioSource.clip = chargeSound;
            audioSource.loop = true;
            audioSource.Play();
        }
    }

    void CancelThrow()
    {
        isCharging = false;
        currentCharge = 0f;
        HideTrajectory();
        UpdateChargeUI();
        
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.loop = false;
        }
    }

    void UpdateAimDirection()
    {
        if (playerCamera != null)
        {
            currentAimDirection = playerCamera.transform.forward;
        }
        else
        {
            currentAimDirection = transform.forward;
        }
    }

    void ShowTrajectory()
    {
        if (trajectoryLine == null) return;

        Vector3 startPos = GetThrowOrigin();
        Vector3 velocity = currentAimDirection * currentCharge;
        
        // Yörünge noktalarını hesapla
        List<Vector3> points = CalculateTrajectory(startPos, velocity);
        
        trajectoryLine.positionCount = points.Count;
        trajectoryLine.SetPositions(points.ToArray());
        trajectoryLine.enabled = true;
    }

    List<Vector3> CalculateTrajectory(Vector3 startPos, Vector3 startVelocity)
    {
        List<Vector3> points = new List<Vector3>();
        Vector3 currentPos = startPos;
        Vector3 currentVel = startVelocity;
        
        points.Add(currentPos);
        
        for (int i = 0; i < trajectoryPoints; i++)
        {
            // Fizik simülasyonu
            currentVel += Physics.gravity * trajectoryTimeStep;
            Vector3 nextPos = currentPos + currentVel * trajectoryTimeStep;
            
            // Çarpışma kontrolü
            RaycastHit hit;
            if (Physics.Raycast(currentPos, (nextPos - currentPos).normalized, out hit, Vector3.Distance(currentPos, nextPos)))
            {
                points.Add(hit.point);
                break; // Bir şeye çarptı, yörüngeyi kes
            }
            
            points.Add(nextPos);
            currentPos = nextPos;
            
            // Çok aşağı düştüyse kes
            if (currentPos.y < startPos.y - 50f)
            {
                break;
            }
        }
        
        return points;
    }

    void HideTrajectory()
    {
        if (trajectoryLine != null)
        {
            trajectoryLine.enabled = false;
            trajectoryLine.positionCount = 0;
        }
    }

    Vector3 GetThrowOrigin()
    {
        if (playerCamera != null)
        {
            return playerCamera.transform.position + playerCamera.transform.forward * 0.5f;
        }
        return transform.position + Vector3.up * 1.5f;
    }

    void ThrowStone()
    {
        // Prefab kontrol
        if (stonePrefab == null)
        {
            Debug.LogError("Stone Prefab atanmadı!");
            CancelThrow();
            return;
        }

        // Taşı oluştur
        Vector3 spawnPos = GetThrowOrigin();
        GameObject stone = Instantiate(stonePrefab, spawnPos, Quaternion.identity);

        // Rigidbody ayarla
        Rigidbody rb = stone.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = stone.AddComponent<Rigidbody>();
        }

        // Fırlat!
        Vector3 throwVelocity = currentAimDirection * currentCharge;
        rb.velocity = throwVelocity;

        // Stone component'ine bilgi ver
        Stone stoneScript = stone.GetComponent<Stone>();
        if (stoneScript != null)
        {
            stoneScript.SetThrowVelocity(throwVelocity);
        }

        // Taş sayısını azalt
        currentStones--;
        UpdateUI();

        // Atış sesi
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.loop = false;
            if (throwSound != null)
            {
                audioSource.PlayOneShot(throwSound);
            }
        }

        Debug.Log("[StoneThrow] Taş fırlatıldı! Güç: " + currentCharge.ToString("F1") + " | Kalan: " + currentStones + "/" + maxStones);

        // Reset
        isCharging = false;
        currentCharge = 0f;
        HideTrajectory();
        UpdateChargeUI();

        // Taşlar bittiyse dolumu başlat
        if (currentStones <= 0 && !isRefilling)
        {
            StartCoroutine(RefillStones());
        }
    }

    void UpdateChargeUI()
    {
        if (chargeBar != null)
        {
            float chargePercent = (currentCharge - minThrowForce) / (maxThrowForce - minThrowForce);
            chargeBar.fillAmount = Mathf.Clamp01(chargePercent);
            
            // Renk değişimi
            chargeBar.color = Color.Lerp(Color.yellow, Color.red, chargePercent);
            
            // Şarj sırasında göster, yoksa gizle
            chargeBar.gameObject.SetActive(isCharging);
        }
    }

    IEnumerator RefillStones()
    {
        isRefilling = true;
        refillTimer = 0f;

        Debug.Log("[StoneThrow] Taşlar " + refillTime + " saniye sonra dolacak...");

        if (refillProgressBar != null)
        {
            refillProgressBar.gameObject.SetActive(true);
            refillProgressBar.fillAmount = 0f;
        }

        while (refillTimer < refillTime)
        {
            refillTimer += Time.deltaTime;
            yield return null;
        }

        currentStones = maxStones;
        isRefilling = false;
        refillTimer = 0f;

        if (refillProgressBar != null)
        {
            refillProgressBar.gameObject.SetActive(false);
        }

        UpdateUI();
        Debug.Log("[StoneThrow] Taşlar doldu! " + currentStones + "/" + maxStones);
    }

    void UpdateUI()
    {
        if (stoneCountText != null)
        {
            stoneCountText.text = currentStones + "/" + maxStones;
            
            if (currentStones == 0)
                stoneCountText.color = Color.red;
            else if (currentStones <= 2)
                stoneCountText.color = Color.yellow;
            else
                stoneCountText.color = Color.white;
        }

        if (stoneIcon != null)
        {
            Color c = stoneIcon.color;
            c.a = currentStones > 0 ? 1f : 0.4f;
            stoneIcon.color = c;
        }
    }

    public void AddStones(int amount)
    {
        currentStones = Mathf.Min(currentStones + amount, maxStones);
        UpdateUI();
    }

    public void InstantRefill()
    {
        StopAllCoroutines();
        currentStones = maxStones;
        isRefilling = false;
        UpdateUI();

        if (refillProgressBar != null)
            refillProgressBar.gameObject.SetActive(false);
    }
}
