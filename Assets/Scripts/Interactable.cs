using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    public string description; // "Al: Direksiyon" veya "Kullan: Jeneratör"
    
    public abstract void Interact(); // Her eşya kendi işini yapacak
}