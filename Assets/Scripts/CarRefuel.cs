using UnityEngine;
using TMPro;

public class CarRefuel : MonoBehaviour
{
    [Header("Ayarlar")]
    public string requiredItem = "FullGasCan"; 
    public AudioClip pourSound; 
    
    [Header("UI")]
    public TextMeshProUGUI infoText; 

    private bool isBeingLookedAt = false;
    private bool isRefueled = false;
    private PlayerPickup playerPickup;
    private AudioSource audioSource;

    void Start()
    {
        playerPickup = FindObjectOfType<PlayerPickup>();
        audioSource = gameObject.AddComponent<AudioSource>();
    }

    void Update()
    {
        if (isRefueled) return;

        // Raycast kontrolü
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
            if (infoText) infoText.text = "[Sol Tık] Benzin Dök";

            if (Input.GetMouseButtonDown(0))
            {
                RefuelCar();
            }
        }
        else if (heldItem == "GasCan") 
        {
            playerPickup.isUIOverride = true;
            if (infoText) infoText.text = "Bidon Boş! Jeneratörden doldur.";
        }
        else 
        {
            playerPickup.isUIOverride = true;
            if (infoText) infoText.text = "Benzin Lazım (Bidon Bul)";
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

    void RefuelCar()
    {
        isRefueled = true;
        
        if (GameManager.instance != null)
        {
            GameManager.instance.CompleteTask("Gas"); 
        }

        if (pourSound) audioSource.PlayOneShot(pourSound);

        playerPickup.isUIOverride = false;
        playerPickup.ConsumeHeldItem();

        if (infoText) infoText.text = "Depo Doldu!";
        
        this.enabled = false;
    }
}