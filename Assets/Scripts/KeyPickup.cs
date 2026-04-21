using UnityEngine;

public class KeyPickup : Interactable
{
    [Header("Ses")]
    public AudioSource audioSource;
    public AudioClip keySound; // Şıngırtı sesi

    void Start()
    {
        // Oyuncuya görünecek yazı
        description = "";
    }

    public override void Interact()
    {
        // 1. Sesi Çal (Eğer varsa)
        // Obje yok olacağı için sesi olduğu yerde çaldırıyoruz (PlayClipAtPoint)
        if (keySound) AudioSource.PlayClipAtPoint(keySound, transform.position);

        // 2. GameManager'a Haber Ver
        if (GameManager.instance != null)
        {
            GameManager.instance.CompleteTask("Key");
        }

        // 3. Anahtarı Yok Et (Cebimize girdi)
        Destroy(gameObject);
    }
}