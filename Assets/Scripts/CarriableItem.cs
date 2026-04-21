using UnityEngine;

public class CarriableItem : MonoBehaviour
{
    [Header("Eşya Özellikleri")]
    public string itemName; // Örn: "GasCan", "Battery"
    public bool isHeavy = false; // True ise oyuncu koşamaz

    [Header("El Pozisyonu Ayarı")]
    // Eşyayı eline aldığında yamuk duruyorsa bu değerlerle oyna
    public Vector3 positionOffset; 
    public Vector3 rotationOffset;

    private Rigidbody rb;
    private Collider col;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
    }

    // Eline aldığında fiziği kapat
    public void OnPickUp()
    {
        if(rb) rb.isKinematic = true; // Yerçekimini kapat
        if(col) col.enabled = false;   // İçinden geçilsin (Karakteri itmesin)
    }

    // Yere attığında fiziği aç
    public void OnDrop()
    {
        if(rb) 
        {
            rb.isKinematic = false;
            rb.WakeUp();
        }
        if(col) col.enabled = true;
    }
}