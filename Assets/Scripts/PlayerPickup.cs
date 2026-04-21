using UnityEngine;
using TMPro;

public class PlayerPickup : MonoBehaviour
{
    [Header("Ayarlar")]
    public float interactionRange = 3f;
    public Transform holdPosition; 
    public LayerMask interactionLayer;
    
    [Header("UI")]
    public TextMeshProUGUI interactionText; 

    [Header("Referanslar")]
    public PlayerController playerController;

    private CarriableItem currentHeldItem = null;
    private GlowObject lastHighlightedObject = null; 

    // --- YENİ: DİĞER SCRİPTLERİN UI'I DEVRALMASI İÇİN ---
    [HideInInspector] public bool isUIOverride = false; 

    void Update()
    {
        // 1. EĞER ELİMİZ DOLUYSA
        if (currentHeldItem != null)
        {
            // Glow söndürme
            if (lastHighlightedObject != null)
            {
                lastHighlightedObject.SetGlow(false);
                lastHighlightedObject = null;
            }

            // --- DEĞİŞİKLİK BURADA ---
            // Eğer araba scripti "Ben yazı yazıyorum" demiyorsa, varsayılan yazıyı yaz.
            if (!isUIOverride)
            {
                if (interactionText) interactionText.text = "";
            }
            // -------------------------

            // Yere Atma (Sağ Tık)
            if (Input.GetMouseButtonDown(1))
            {
                DropItem();
            }
            return; 
        }

        // 2. ELİMİZ BOŞSA ETRAFA BAK
        CheckForInteractions();
    }

    void CheckForInteractions()
    {
        // (Burası aynı, dokunmana gerek yok)
        RaycastHit hit;
        Debug.DrawRay(Camera.main.transform.position, Camera.main.transform.forward * interactionRange, Color.red);

        bool hitSomething = Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out hit, interactionRange, interactionLayer);

        if (hitSomething)
        {
            GlowObject glowObj = hit.collider.GetComponent<GlowObject>();
            if (lastHighlightedObject != glowObj)
            {
                if (lastHighlightedObject != null) lastHighlightedObject.SetGlow(false);
                if (glowObj != null) glowObj.SetGlow(true);
                lastHighlightedObject = glowObj;
            }

            CarriableItem item = hit.collider.GetComponent<CarriableItem>();
            if (item != null)
            {
                if (interactionText) interactionText.text = "[F]";
                if (Input.GetKeyDown(KeyCode.F)) PickUpItem(item);
                return;
            }

            Interactable interactable = hit.collider.GetComponent<Interactable>();
            if (interactable != null)
            {
                string actionText = string.IsNullOrEmpty(interactable.description) ? "Etkileşime Geç" : interactable.description;
                if (interactionText) interactionText.text = "[F]";
                if (Input.GetKeyDown(KeyCode.F)) interactable.Interact();
                return;
            }

            if (interactionText) interactionText.text = "";
        }
        else
        {
            if (lastHighlightedObject != null)
            {
                lastHighlightedObject.SetGlow(false);
                lastHighlightedObject = null;
            }
            
            if (interactionText) interactionText.text = "";
        }
    }

    // --- FONKSİYONLAR (Aynı) ---
    void PickUpItem(CarriableItem item)
    {
        if (lastHighlightedObject != null)
        {
            lastHighlightedObject.SetGlow(false);
            lastHighlightedObject = null;
        }

        currentHeldItem = item;
        item.OnPickUp();
        item.transform.SetParent(holdPosition);
        item.transform.localPosition = item.positionOffset;
        item.transform.localRotation = Quaternion.Euler(item.rotationOffset);

        if (item.isHeavy && playerController != null)
            playerController.canRun = false;
            
        // Elimize alınca override'ı sıfırla ki bug kalmasın
        isUIOverride = false;
    }

    void DropItem()
    {
        if (currentHeldItem == null) return;

        currentHeldItem.OnDrop();
        currentHeldItem.transform.SetParent(null);

        if (playerController != null)
            playerController.canRun = true;

        currentHeldItem = null;
        if (interactionText) interactionText.text = "";
        
        isUIOverride = false;
    }

    public string GetHeldItemName()
    {
        return currentHeldItem != null ? currentHeldItem.itemName : "";
    }

    public void ConsumeHeldItem()
    {
        if (currentHeldItem != null)
        {
            if (playerController != null) playerController.canRun = true;
            Destroy(currentHeldItem.gameObject);
            currentHeldItem = null;
            // Eşya gidince override'ı kapat
            isUIOverride = false; 
        }
    }
    
    public void UpgradeHeldItem(string newName)
    {
        if (currentHeldItem != null)
        {
            currentHeldItem.itemName = newName;
            Renderer itemRenderer = currentHeldItem.GetComponent<Renderer>();
            if (itemRenderer != null)
            {
                itemRenderer.material.color = Color.red; 
                itemRenderer.material.EnableKeyword("_EMISSION");
                itemRenderer.material.SetColor("_EmissionColor", Color.red * 1.5f);
            }
            Debug.Log($"Eşya Yükseltildi! Yeni Adı: {newName}");
        }
    }
}