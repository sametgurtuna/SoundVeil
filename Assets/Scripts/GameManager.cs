using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Arabanın Tamir Durumu")]
    public bool hasKey = false;       // <-- İsim hasKey olmalı
    public bool hasBattery = false;
    public bool hasFullCan = false; 

    [Header("UI Checklist")]
    public TextMeshProUGUI keyText;   // <-- İsim keyText olmalı (Eskiden wheelText idi)
    public TextMeshProUGUI batteryText;
    public TextMeshProUGUI gasText;
    
    public Color completedColor = Color.green;

    void Awake() 
    { 
        if (instance == null) instance = this; 
    }

    public void CompleteTask(string taskName)
    {
        // Debug atıp kodun buraya girip girmediğine bakabilirsin
        Debug.Log("Gelen Görev İsmi: " + taskName);

        switch (taskName)
        {
            case "Key": // <-- KeyPickup.cs burayı tetikliyor
                hasKey = true;
                UpdateUI(keyText); // <-- Burası UI'ı çiziyor
                Debug.Log("GÖREV TAMAM: Anahtar bulundu!");
                break;

            case "Battery":
                hasBattery = true;
                UpdateUI(batteryText);
                break;

            case "Gas":
                hasFullCan = true;
                UpdateUI(gasText);
                break;
        }
        
        CheckWinCondition();
    }

    void UpdateUI(TextMeshProUGUI textItem)
    {
        if (textItem != null)
        {
            textItem.color = completedColor;
            textItem.fontStyle = FontStyles.Strikethrough; 
        }
        else
        {
            Debug.LogError("HATA: UI Text nesnesi GameManager'a atanmamış!");
        }
    }

    void CheckWinCondition()
    {
        if (hasKey && hasBattery && hasFullCan)
        {
            Debug.Log("KAÇABİLİRSİN!");
        }
    }
}