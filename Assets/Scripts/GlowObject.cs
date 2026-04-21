using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class GlowObject : MonoBehaviour
{
    [Tooltip("Oluşturduğun 'Mat_ESP' materyalini buraya sürükle")]
    public Material xrayMaterial; 
    
    private Renderer rend;
    private Material[] originalMaterials; // Orijinal listeyi dizi olarak sakla
    private bool isGlowing = false;

    void Start()
    {
        rend = GetComponent<Renderer>();
        // Orijinalleri sakla
        originalMaterials = rend.sharedMaterials;
    }

    public void SetGlow(bool active)
    {
        if (rend == null || xrayMaterial == null) return;
        if (isGlowing == active) return;

        isGlowing = active;

        if (active)
        {
            // --- EFEKTİ EKLE ---
            // Mevcut materyal listesini al, sonuna bizim XRay'i ekle
            // Böylece obje hem kendi renginde görünür hem de üstünde XRay parlar.
            Material[] newMats = new Material[originalMaterials.Length + 1];
            
            for (int i = 0; i < originalMaterials.Length; i++)
            {
                newMats[i] = originalMaterials[i];
            }
            newMats[newMats.Length - 1] = xrayMaterial; // Sona ekle
            
            rend.materials = newMats;
        }
        else
        {
            // --- EFEKTİ KALDIR ---
            // Orijinal listeye geri dön
            rend.materials = originalMaterials;
        }
    }
}