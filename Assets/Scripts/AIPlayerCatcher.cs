using UnityEngine;

public class AIPlayerCatcher : MonoBehaviour
{
    [Header("Yakalama Ayarları")]
    public string playerTag = "Player";
    public float catchRadius = 1.5f; // Yakalama mesafesi

    private bool hasCaught = false;
    private Transform player;

    void Start()
    {
        // Trigger collider ekle (yoksa)
        SphereCollider triggerCollider = gameObject.AddComponent<SphereCollider>();
        triggerCollider.isTrigger = true;
        triggerCollider.radius = catchRadius;
        triggerCollider.center = new Vector3(0, 1f, 0); // Göğüs hizası
        
        // Player'ı bul
        GameObject pObj = GameObject.FindGameObjectWithTag(playerTag);
        if (pObj != null) player = pObj.transform;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!hasCaught && other.CompareTag(playerTag))
        {
            CatchPlayer();
        }
    }
    
    // Alternatif: Her frame mesafe kontrolü (en güvenilir)
    void Update()
    {
        if (!hasCaught && player != null)
        {
            float distance = Vector3.Distance(transform.position, player.position);
            if (distance < catchRadius)
            {
                CatchPlayer();
            }
        }
    }

    void CatchPlayer()
    {
        hasCaught = true;
        Debug.Log("Player yakalandı!");

        if (DeathVideoPlayer.instance != null)
        {
            DeathVideoPlayer.instance.PlayDeathVideo();
        }
        else
        {
            Debug.LogError("DeathVideoPlayer instance bulunamadı!");
        }
    }
    
    // Yeniden yakalanabilir yapmak için (respawn sonrası)
    public void ResetCatch()
    {
        hasCaught = false;
    }
}
