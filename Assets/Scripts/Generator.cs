using UnityEngine;
using UnityEngine.UI;
using TMPro; 

public class Generator : Interactable
{
    [Header("Minigame UI")]
    public GameObject minigamePanel;
    public Slider timingSlider;      
    public RectTransform sweetSpot;  
    public Image sweetSpotImage;     
    public TextMeshProUGUI stageText; 

    [Header("Zorluk Ayarları (YENİ)")]
    [Tooltip("Çubuğun başlangıç hızı (Daha düşük = Daha kolay)")]
    public float baseSliderSpeed = 1.2f; 

    [Tooltip("Her başarılı tıklamada hız ne kadar artsın?")]
    public float speedIncrement = 0.2f;  

    [Tooltip("Yeşil alanın genişliği (0.1 = %10, 0.3 = %30)")]
    [Range(0.1f, 0.5f)] 
    public float baseSweetSpotSize = 0.25f; 

    [Tooltip("Kaç aşamada tamamlanacak? (Standart: 3)")]
    public int totalStages = 3; // <-- SİLİNEN DEĞİŞKEN BUYDU, GERİ GELDİ!

    [Header("Ses Efektleri")]
    public AudioSource audioSource;
    public AudioClip successClip; 
    public AudioClip failClip;    
    public AudioClip completeClip; 

    private bool isPlaying = false;
    private int currentStage = 0;
    private float currentSpeed;
    private float sweetSpotMin;
    private float sweetSpotMax;

    public override void Interact()
    {
        if (!this.enabled) return;

        PlayerPickup playerPickup = FindObjectOfType<PlayerPickup>(); 

        if (playerPickup != null)
        {
            string heldItem = playerPickup.GetHeldItemName();

            // "GasCan" veya "EmptyGasCan" kontrolü (Projenize göre isimlendirme değişebilir)
            if (heldItem == "GasCan" || heldItem == "EmptyGasCan") 
            {
                StartMinigame();
            }
            else
            {
                Debug.Log("Jeneratör için boş benzin bidonu lazım!");
            }
        }
    }

    void StartMinigame()
    {
        isPlaying = true;
        currentStage = 0;
        currentSpeed = baseSliderSpeed;
        
        minigamePanel.SetActive(true);
        RandomizeSweetSpot();
        UpdateUI();
    }

    void Update()
    {
        if (!isPlaying) return;

        timingSlider.value = Mathf.PingPong(Time.time * currentSpeed, 1f);

        if (Input.GetMouseButtonDown(0))
        {
            CheckHit();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            StopMinigame(false);
        }
    }

    void CheckHit()
    {
        float hitVal = timingSlider.value;

        if (hitVal >= sweetSpotMin && hitVal <= sweetSpotMax)
        {
            OnSuccess();
        }
        else
        {
            OnFail();
        }
    }

    void RandomizeSweetSpot()
    {
        float center = Random.Range(0.2f, 0.8f);
        
        // Zorluk ayarındaki genişliği kullanıyoruz
        float width = baseSweetSpotSize; 

        // İlerledikçe alanı ÇOK AZ daralt
        if (currentStage > 0) width -= 0.03f; 

        sweetSpotMin = center - (width / 2);
        sweetSpotMax = center + (width / 2);

        sweetSpot.anchorMin = new Vector2(sweetSpotMin, 0);
        sweetSpot.anchorMax = new Vector2(sweetSpotMax, 1);
        sweetSpot.offsetMin = Vector2.zero;
        sweetSpot.offsetMax = Vector2.zero;
    }

    void OnSuccess()
    {
        currentStage++;
        if(audioSource) audioSource.PlayOneShot(successClip);

        if (currentStage >= totalStages) // Artık hata vermeyecek
        {
            // --- KAZANDIN ---
            Debug.Log("Jeneratör Doldu! Bidon Fullendi!");
            if(audioSource) audioSource.PlayOneShot(completeClip);
            
            PlayerPickup pickup = FindObjectOfType<PlayerPickup>();
            if(pickup != null)
            {
                pickup.UpgradeHeldItem("FullGasCan");
            }

            description = "Kullanıldı"; 
            this.enabled = false; 
            StopMinigame(true);
        }
        else
        {
            // --- DEVAM ---
            currentSpeed += speedIncrement; 
            RandomizeSweetSpot(); 
            UpdateUI();
        }
    }

    void OnFail()
    {
        Debug.Log("HATA! GÜRÜLTÜ ÇIKARDIN!");
        
        if(audioSource) audioSource.PlayOneShot(failClip);

        if (SoundManager.instance != null)
        {
            SoundManager.instance.TriggerArtificialNoise(1.0f);
        }
        
        StopMinigame(false);
    }

    void StopMinigame(bool success)
    {
        isPlaying = false;
        minigamePanel.SetActive(false);
        
        if (!success)
        {
            currentStage = 0; 
        }
    }
    
    void UpdateUI()
    {
        if (stageText == null) return;

        string actionText = "";
        
        // 3 aşamadan fazlası için genel bir switch
        if(currentStage == 0) actionText = "Kapağı Aç";
        else if(currentStage == totalStages - 1) actionText = "Kapağı Kapat";
        else actionText = "Benzini Dök";

        stageText.text = $"{actionText} ({currentStage + 1}/{totalStages})";
    }
}