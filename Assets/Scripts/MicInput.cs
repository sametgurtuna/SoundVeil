using UnityEngine;

public class MicInput : MonoBehaviour
{
    public static MicInput instance;

    [Header("Mikrofon Ayarları")]
    [Tooltip("Mikrofonun hassasiyeti. Bar dolmuyorsa artır (100-500 arası).")]
    public float sensitivity = 100f; 
    
    [Tooltip("Dip sesleri engellemek için eşik değeri.")]
    public float threshold = 0.01f;

    [Header("Debug")]
    public bool isMuted = false; // Inspector'dan da görebilirsin

    [Header("Canlı Veri (İzle)")]
    [Range(0, 1)] public float MicLoudness = 0f;

    private AudioClip _clipRecord;
    private string _device;
    private bool _isInitialized = false;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        InitMic();
    }

    void InitMic()
    {
        if (Microphone.devices.Length > 0)
        {
            _device = Microphone.devices[0]; 
            _clipRecord = Microphone.Start(_device, true, 999, 44100);
            _isInitialized = true;
            Debug.Log($"Mikrofon Başlatıldı: {_device}");
        }
        else
        {
            Debug.LogError("HATA: Mikrofon bulunamadı!");
        }
    }

    void Update()
    {
        // --- DEBUG MUTE KONTROLÜ (M TUŞU) ---
        if (Input.GetKeyDown(KeyCode.M))
        {
            isMuted = !isMuted;
            Debug.Log($"🎤 Mikrofon Mute Durumu: {(isMuted ? "SUSTURULDU (Ses Yok)" : "AKTİF")}");
        }

        if (!_isInitialized) return;

        // Eğer mute açıksa sesi direkt 0 yap ve hesaplama yapma
        if (isMuted)
        {
            MicLoudness = 0f;
            return;
        }

        // --- NORMAL SES HESAPLAMA ---
        float level = GetAveragedVolume() * sensitivity;

        // Eşik kontrolü (Gürültü engelleme)
        if (level < threshold) level = 0;

        // Değeri yumuşat (Jitter önleme)
        MicLoudness = Mathf.Lerp(MicLoudness, level, Time.deltaTime * 15f);
        
        // 0 ile 1 arasına sıkıştır
        MicLoudness = Mathf.Clamp01(MicLoudness);
    }

    // RMS (Root Mean Square) yöntemiyle daha doğru ses analizi
    float GetAveragedVolume()
    {
        float[] data = new float[256];
        int micPosition = Microphone.GetPosition(_device) - (256 + 1);
        
        if (micPosition < 0) return 0;

        _clipRecord.GetData(data, micPosition);
        
        float sum = 0;
        for (int i = 0; i < 256; i++)
        {
            sum += data[i] * data[i];
        }
        
        return Mathf.Sqrt(sum / 256f);
    }

    void OnDisable()
    {
        if(_isInitialized) Microphone.End(_device);
    }
}