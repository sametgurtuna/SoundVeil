using UnityEngine;
using UnityEngine.SceneManagement; 
using TMPro; 
using System.Collections;
using UnityEngine.UI;

public class CarEscape : Interactable
{
    [Header("Ayarlar")]
    public string mainMenuSceneName = "MainMenu"; 
    public TextMeshProUGUI warningText; 

    [Header("Kaçış Efektleri")]
    [SerializeField] private Image fadeImage; // Siyah Image (Canvas'ta full screen)
    [SerializeField] private AudioSource carEngineSound; // Araba motoru sesi
    [SerializeField] private float fadeDuration = 1f;

    void Start()
    {
        description = "";
        
        // Fade image başta görünmez olsun
        if (fadeImage != null)
        {
            Color c = fadeImage.color;
            c.a = 0f;
            fadeImage.color = c;
            fadeImage.gameObject.SetActive(false);
        }
    }

    public override void Interact()
    {
        if (GameManager.instance == null) return;

        // Şartları kontrol et
        bool key = GameManager.instance.hasKey;
        bool battery = GameManager.instance.hasBattery;
        bool gas = GameManager.instance.hasFullCan;

        // 1. HEPSİ TAMAM MI?
        if (key && battery && gas)
        {
            Debug.Log("KAÇIŞ BAŞARILI!");
            StartCoroutine(EscapeSequence());
        }
        // 2. EKSİK VARSA UYARI VER
        else 
        {
            string missingItems = "Eksikler Var:\n";
            
            if (!key) missingItems += "- Anahtar Yok\n";
            if (!battery) missingItems += "- Akü Takılı Değil\n";
            if (!gas) missingItems += "- Benzin Yok\n";

            ShowWarning(missingItems);
        }
    }

    IEnumerator EscapeSequence()
    {
        // Ekranı karart
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            float elapsed = 0f;
            Color c = fadeImage.color;
            
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                c.a = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
                fadeImage.color = c;
                yield return null;
            }
            
            c.a = 1f;
            fadeImage.color = c;
        }

        // 1 saniye bekle
        yield return new WaitForSeconds(1f);

        // Araba motoru sesini çal
        if (carEngineSound != null)
        {
            carEngineSound.Play();
        }

        // 4 saniye bekle
        yield return new WaitForSeconds(4f);

        // Main Menu'ye dön
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    void ShowWarning(string message)
    {
        if (warningText != null)
        {
            warningText.text = message;
            warningText.gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(HideWarning());
        }
        Debug.Log(message);
    }

    IEnumerator HideWarning()
    {
        yield return new WaitForSeconds(3f);
        if(warningText != null) warningText.gameObject.SetActive(false);
    }
}