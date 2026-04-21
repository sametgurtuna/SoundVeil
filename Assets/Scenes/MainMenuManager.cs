using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button quitButton;

    [Header("How To Play Panel")]
    [SerializeField] private GameObject howToPlayPanel;

    void Start()
    {
        // How to play panelini başta kapat
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);

        // Butonlara listener ekle
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayClicked);

        if (howToPlayButton != null)
            howToPlayButton.onClick.AddListener(OnHowToPlayClicked);

        if (quitButton != null)
            quitButton.onClick.AddListener(OnQuitClicked);
    }

    void Update()
    {
        // How to play açıkken ESC'ye basınca kapat
        if (howToPlayPanel != null && howToPlayPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseHowToPlay();
            }
        }
    }

    public void OnPlayClicked()
    {
        StartCoroutine(LoadGameSceneAsync());
    }

    public void OnHowToPlayClicked()
    {
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(true);
    }

    public void OnQuitClicked()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    // How to play panelini kapat - bu fonksiyonu panelin üstüne koyacağın
    // transparent bir butona veya background'a bağlayabilirsin
    public void CloseHowToPlay()
    {
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);
    }

    private IEnumerator LoadGameSceneAsync()
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync("GameScene");

        while (!asyncLoad.isDone)
        {
            yield return null;
        }
    }
}
