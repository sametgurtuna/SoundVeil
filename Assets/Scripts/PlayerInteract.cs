using UnityEngine;
using TMPro;

public class PlayerInteract : MonoBehaviour
{
    public float interactDistance = 3f;
    public LayerMask interactLayer;
    public TextMeshProUGUI interactText; // Ekranda "E - Al" yazısı çıksın

    void Update()
    {
        RaycastHit hit;
        // Kameranın tam ortasından ileri ışın at
        if (Physics.Raycast(transform.position, transform.forward, out hit, interactDistance, interactLayer))
        {
            // Baktığımız şeyin bir "Interactable" scripti var mı?
            Interactable item = hit.collider.GetComponent<Interactable>();
            
            if (item != null)
            {
                interactText.text = "[F] " + item.description;
                interactText.gameObject.SetActive(true);

                if (Input.GetKeyDown(KeyCode.F))
                {
                    item.Interact(); // Etkileşime gir
                }
            }
        }
        else
        {
            interactText.gameObject.SetActive(false);
        }
    }
}