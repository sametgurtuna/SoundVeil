using UnityEngine;
using TMPro;
using DG.Tweening;

public class CarHood : MonoBehaviour
{
    [Header("Ayarlar")]
    public string requiredItem = "Battery"; 
    public GameObject batteryModelOnCar;    
    
    [Header("Rotasyon Ayarı (DOTween)")]
    public Transform rotationTarget; 
    public Vector3 targetRotation = new Vector3(-90, 0, 90);
    public float rotateDuration = 0.5f;
    public Ease rotateEase = Ease.OutBack;

    [Header("Ses ve UI")]
    public AudioClip installSound;
    public TextMeshProUGUI infoText; 

    private bool isBatteryInstalled = false;
    private bool isBeingLookedAt = false;
    
    private PlayerPickup playerPickup;
    private AudioSource audioSource;

    void Start()
    {
        playerPickup = FindObjectOfType<PlayerPickup>();
        audioSource = gameObject.AddComponent<AudioSource>();
        
        if(batteryModelOnCar) batteryModelOnCar.SetActive(false);

        if (rotationTarget == null && batteryModelOnCar != null)
        {
            rotationTarget = batteryModelOnCar.transform;
        }
    }

    void Update()
    {
        if (isBatteryInstalled) return;

        // Raycast kontrolü - PlayerPickup'tan alıyoruz
        isBeingLookedAt = CheckIfPlayerLookingAtMe();

        if (!isBeingLookedAt)
        {
            // Bakılmıyorsa UI'ı temizle
            if (playerPickup != null && playerPickup.isUIOverride)
            {
                playerPickup.isUIOverride = false;
                if (infoText) infoText.text = "";
            }
            return;
        }

        string heldItem = playerPickup.GetHeldItemName();

        if (heldItem == requiredItem)
        {
            playerPickup.isUIOverride = true;
            if (infoText) infoText.text = "[Sol Tık] Aküyü Tak";

            if (Input.GetMouseButtonDown(0))
            {
                InstallBattery();
            }
        }
        else
        {
            playerPickup.isUIOverride = true;
            if (infoText) infoText.text = "Akü Gerekli";
        }
    }

    bool CheckIfPlayerLookingAtMe()
    {
        if (Camera.main == null) return false;
        
        RaycastHit hit;
        float range = 3f;
        
        if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out hit, range))
        {
            // Bu objenin collider'ına veya child collider'larına bakıyor mu?
            if (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform))
            {
                return true;
            }
        }
        return false;
    }

    void InstallBattery()
    {
        isBatteryInstalled = true;
        
        // 1. ARABADAKİ AKÜYÜ GÖRÜNÜR YAP
        if (batteryModelOnCar)
        {
            batteryModelOnCar.SetActive(true); 
        }

        // 2. DOTWEEN İLE YAVAŞÇA DÖNDÜR (BURASI DEĞİŞTİ)
        if (rotationTarget != null)
        {
            // Direkt eşitlemek yerine animasyonla döndürüyoruz
            rotationTarget.DOLocalRotate(targetRotation, rotateDuration).SetEase(rotateEase);
        }

        // 3. ELİNDEKİ AKÜYÜ YOK ET
        playerPickup.ConsumeHeldItem(); 
        
        // 4. DİĞER İŞLEMLER
        if (GameManager.instance != null) 
            GameManager.instance.CompleteTask("Battery");

        playerPickup.isUIOverride = false; 

        if(installSound) audioSource.PlayOneShot(installSound);
        if (infoText) infoText.text = "";
        
        // Scripti kapatıyoruz ama obje aktif kaldığı için DOTween çalışmaya devam eder
        this.enabled = false; 
    }
    
}