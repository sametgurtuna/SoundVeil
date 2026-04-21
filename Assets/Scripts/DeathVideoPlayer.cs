using UnityEngine;
using UnityEngine.Video;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class DeathVideoPlayer : MonoBehaviour
{
    public static DeathVideoPlayer instance;

    [Header("Video Ayarları")]
    public VideoClip deathVideo;
    public string gameOverSceneName = "GameOverScene";
    
    [Header("UI Referansları")]
    public Canvas videoCanvas;
    public RawImage videoImage;
    public AudioSource videoAudioSource;
    
    [Header("Restart UI")]
    public TextMeshProUGUI restartText;  // Inspector'dan ata veya otomatik oluşur

    private VideoPlayer videoPlayer;
    private bool isPlaying = false;
    private bool canRestart = false;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // VideoPlayer bileşenini oluştur
        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; // TimeScale'den bağımsız çalışsın
        
        if (videoAudioSource != null)
        {
            videoPlayer.SetTargetAudioSource(0, videoAudioSource);
        }

        // Başlangıçta canvas'ı gizle
        if (videoCanvas != null)
        {
            videoCanvas.gameObject.SetActive(false);
        }
    }

    public void PlayDeathVideo()
    {
        if (isPlaying || deathVideo == null) 
        {
            return;
        }

        StartCoroutine(PlayVideoRoutine());
    }

    IEnumerator PlayVideoRoutine()
    {
        isPlaying = true;

        // Canvas'ı aktif et (TimeScale'den önce)
        if (videoCanvas != null)
        {
            videoCanvas.gameObject.SetActive(true);
        }

        // RenderTexture oluştur - 9:16 oranında (dikey video)
        RenderTexture renderTexture = new RenderTexture(1080, 1920, 0);
        renderTexture.Create();
        videoPlayer.targetTexture = renderTexture;
        
        if (videoImage != null)
        {
            videoImage.texture = renderTexture;
            videoImage.color = Color.white;
            
            // Aspect Ratio'yu koru - video ortada, siyah bantlarla
            AspectRatioFitter fitter = videoImage.GetComponent<AspectRatioFitter>();
            if (fitter == null)
            {
                fitter = videoImage.gameObject.AddComponent<AspectRatioFitter>();
            }
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 9f / 16f; // Dikey video oranı
        }

        // Video'yu ayarla ve başlat
        videoPlayer.clip = deathVideo;
        videoPlayer.Prepare();

        // Video hazırlanana kadar bekle (realtime)
        while (!videoPlayer.isPrepared)
        {
            yield return new WaitForSecondsRealtime(0.01f);
        }

        // Oyunu durdur (video hazırlandıktan sonra)
        Time.timeScale = 0f;
        
        // Mouse'u göster
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Videoyu oynat
        videoPlayer.Play();

        // Restart yazısını HEMEN göster ve R'yi aktif et
        ShowRestartText();
        canRestart = true;

        // Video bitene kadar bekle (realtime)
        while (videoPlayer.isPlaying || videoPlayer.frame < (long)videoPlayer.frameCount - 1)
        {
            yield return new WaitForSecondsRealtime(0.1f);
        }

        // Video bitti
        isPlaying = false;
    }

    void ShowRestartText()
    {
        // Eğer restartText atanmamışsa otomatik oluştur
        if (restartText == null && videoCanvas != null)
        {
            GameObject textObj = new GameObject("RestartText");
            textObj.transform.SetParent(videoCanvas.transform, false);
            
            restartText = textObj.AddComponent<TextMeshProUGUI>();
            restartText.text = "PRESS R TO RESTART";
            restartText.fontSize = 72;
            restartText.color = Color.white;
            restartText.alignment = TextAlignmentOptions.Left;
            restartText.fontStyle = FontStyles.Bold;
            
            // Outline efekti
            restartText.outlineWidth = 0.3f;
            restartText.outlineColor = Color.black;
            
            // Sol tarafa yerleştir
            RectTransform rectTransform = textObj.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0f, 0.5f);
            rectTransform.anchorMax = new Vector2(0f, 0.5f);
            rectTransform.pivot = new Vector2(0f, 0.5f);
            rectTransform.anchoredPosition = new Vector2(50f, 0f);
            rectTransform.sizeDelta = new Vector2(800, 150);
        }
        
        if (restartText != null)
        {
            restartText.gameObject.SetActive(true);
            StartCoroutine(BlinkRestartText());
        }
    }

    IEnumerator BlinkRestartText()
    {
        while (canRestart && restartText != null)
        {
            restartText.alpha = 1f;
            yield return new WaitForSecondsRealtime(0.5f);
            restartText.alpha = 0.3f;
            yield return new WaitForSecondsRealtime(0.5f);
        }
    }

    // ESC ile videoyu atla - artık sadece videoyu durdurur
    void Update()
    {
        // R tuşu ile restart
        if (canRestart && Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
        }
        
        if (isPlaying && Input.GetKeyDown(KeyCode.Escape))
        {
            StopAllCoroutines();
            videoPlayer.Stop();
            isPlaying = false;
            
            // Video atlandı - restart yazısını göster
            ShowRestartText();
            canRestart = true;
        }
    }

    void RestartGame()
    {
        // Temizlik
        canRestart = false;
        StopAllCoroutines();
        
        // TimeScale'i sıfırla
        Time.timeScale = 1f;
        
        // Mevcut sahneyi yeniden yükle
        string currentScene = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentScene);
    }
}
