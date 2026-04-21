using UnityEngine;

public class SimpleFlashlight : MonoBehaviour
{
    private Light myLight;
    public AudioSource audioSource; // Ses istersen diye (Opsiyonel)
    public AudioClip clickSound;

    void Start()
    {
        // Scripti ışığın kendisine attığını varsayıyorum
        myLight = GetComponent<Light>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.V))
        {
            // Açıksa kapat, kapalıysa aç
            myLight.enabled = !myLight.enabled;

            // Ses varsa çal
            if (audioSource && clickSound) audioSource.PlayOneShot(clickSound);
        }
    }
}