using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public enum AIState { Patrol, Idle, Investigate, Chase, Searching }

public class SlasherAI : MonoBehaviour
{
    public static SlasherAI instance;

    [Header("Genel Ayarlar")]
    public float patrolRadius = 25f;
    public float patrolWaitTime = 1.5f;

    [Header("Görüş Ayarları")]
    public float viewDistance = 15f;
    public float viewAngle = 110f;
    public float closeRangeDistance = 4f;    
    public float midRangeDistance = 8f;      

    [Header("Duyma Ayarları")]
    public float maxHearingRange = 35f;
    public float hearingThreshold = 0.03f;   

    [Header("Hız Ayarları")]
    public float patrolSpeed = 2.5f;
    public float investigateSpeed = 4f;
    public float chaseSpeed = 6.5f;
    public float searchSpeed = 3.5f;

    [Header("Kovalama Ayarları")]
    public float stopDistanceToPlayer = 1.2f;
    public float chaseMemoryTime = 3f;       // Oyuncu kaybolunca kaç saniye kovalamaya devam et

    [Header("Rage Mode (Taş Atma)")]
    public float rageModeDuration = 15f;
    public float rageSpeedMultiplier = 1.4f;
    public float rageRadiusMultiplier = 1.3f;

    // Durum değişkenleri
    [Header("Debug - Mevcut Durum")]
    [SerializeField] private AIState currentState = AIState.Patrol;
    [SerializeField] private bool isInRageMode = false;
    
    // Private değişkenler
    private NavMeshAgent agent;
    private Transform player;
    private Vector3 currentTargetPos;
    private Vector3 lastKnownPlayerPosition;
    private float lastPlayerSeenTime = -999f;
    
    // Coroutine kontrolleri
    private Coroutine searchCoroutine;
    private Coroutine rageCoroutine;
    private Coroutine stoneCoroutine;
    private bool isProcessingState = false;
    
    // Rage mode orijinal değerler
    private float originalPatrolSpeed;
    private float originalChaseSpeed;
    private float originalViewDistance;
    private float originalHearingRange;
    
    // Taş investigation
    private Vector3 stoneInvestigationTarget;
    private bool investigatingStone = false;

    // Patrol sistemi
    private List<Vector3> patrolHistory = new List<Vector3>();
    private int maxPatrolHistory = 6;
    private float minPatrolDistance = 10f;

    void Awake()
    {
        if (instance == null) instance = this;
    }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        
        // Rigidbody ayarları
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // NavMeshAgent optimizasyonları
        agent.autoBraking = false;  // Daha akıcı hareket
        agent.stoppingDistance = 0.5f;
        agent.angularSpeed = 360f;  // Hızlı dönüş
        agent.acceleration = 15f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

        // Player referansı
        GameObject pObj = GameObject.FindGameObjectWithTag("Player");
        if (pObj != null) player = pObj.transform;

        // NavMesh kontrolü
        if (!agent.isOnNavMesh)
        {
            Debug.LogError("[SlasherAI] NavMesh üzerinde değil! Düzeltiliyor...");
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 15f, NavMesh.AllAreas))
            {
                transform.position = hit.position;
            }
        }

        // Orijinal değerleri kaydet
        originalPatrolSpeed = patrolSpeed;
        originalChaseSpeed = chaseSpeed;
        originalViewDistance = viewDistance;
        originalHearingRange = maxHearingRange;

        // Başlat
        currentState = AIState.Patrol;
        lastKnownPlayerPosition = transform.position;
        
        SetNewPatrolDestination();
    }

    void Update()
    {
        if (!agent.isOnNavMesh) return;
        
        // Rage mode timer
        UpdateRageMode();
        
        // Ana algılama sistemi
        DetectPlayer();
        
        // Durum makinesi
        switch (currentState)
        {
            case AIState.Patrol:
                HandlePatrol();
                break;
            case AIState.Investigate:
                HandleInvestigate();
                break;
            case AIState.Chase:
                HandleChase();
                break;
            case AIState.Searching:
                // Coroutine tarafından yönetiliyor
                break;
            case AIState.Idle:
                break;
        }
    }

    // ===============================================================
    // ALGILAMA SİSTEMİ
    // ===============================================================

    void DetectPlayer()
    {
        if (player == null) return;

        float distToPlayer = Vector3.Distance(transform.position, player.position);
        bool sawPlayer = false;
        bool heardPlayer = false;

        // === GÖRÜŞ KONTROLÜ ===
        float effectiveViewDist = viewDistance;
        float effectiveViewAngle = viewAngle;
        
        // Yakın mesafede daha geniş görüş
        if (distToPlayer < closeRangeDistance)
        {
            effectiveViewAngle = 180f;
            effectiveViewDist = viewDistance * 1.2f;
        }
        else if (distToPlayer < midRangeDistance)
        {
            effectiveViewAngle = viewAngle * 1.4f;
        }

        // Rage modunda artırılmış algılama
        if (isInRageMode)
        {
            effectiveViewDist *= rageRadiusMultiplier;
        }

        if (distToPlayer < effectiveViewDist)
        {
            Vector3 dirToPlayer = (player.position - transform.position).normalized;
            float angleToPlayer = Vector3.Angle(transform.forward, dirToPlayer);
            
            if (angleToPlayer < effectiveViewAngle / 2f)
            {
                // Raycast ile engel kontrolü
                RaycastHit hit;
                Vector3 eyePos = transform.position + Vector3.up * 1.6f;
                Vector3 playerCenter = player.position + Vector3.up * 1f;
                
                if (Physics.Raycast(eyePos, (playerCenter - eyePos).normalized, out hit, effectiveViewDist))
                {
                    if (hit.collider.CompareTag("Player"))
                    {
                        sawPlayer = true;
                    }
                }
            }
        }

        // === SES KONTROLÜ ===
        if (!sawPlayer && SoundManager.instance != null)
        {
            float effectiveHearingRange = isInRageMode ? maxHearingRange * rageRadiusMultiplier : maxHearingRange;
            
            if (distToPlayer < effectiveHearingRange)
            {
                float noiseLevel = SoundManager.instance.playerNoise;
                float ambientLevel = SoundManager.instance.ambientNoise;
                
                // Mesafeye göre ses azalması
                float distanceFactor = 1f - (distToPlayer / effectiveHearingRange);
                float effectiveNoise = noiseLevel * distanceFactor;
                
                if (effectiveNoise > ambientLevel + hearingThreshold)
                {
                    heardPlayer = true;
                }
            }
        }

        // === DURUM GEÇİŞLERİ ===
        if (sawPlayer)
        {
            lastPlayerSeenTime = Time.time;
            lastKnownPlayerPosition = player.position;
            
            if (currentState != AIState.Chase)
            {
                EnterChaseState();
            }
        }
        else if (heardPlayer)
        {
            lastKnownPlayerPosition = player.position;
            
            if (currentState == AIState.Patrol)
            {
                EnterInvestigateState(player.position);
            }
            else if (currentState == AIState.Searching)
            {
                // Arama yaparken ses duyarsa oraya git
                EnterInvestigateState(player.position);
            }
        }
        
        // Oyuncu algılanmadı - Chase modundan çıkış kontrolü
        if (currentState == AIState.Chase && !sawPlayer)
        {
            // Belirli süre geçtiyse kovalamayı bırak
            if (Time.time - lastPlayerSeenTime > chaseMemoryTime)
            {
                Debug.Log("[SlasherAI] Oyuncu kaybedildi! Son görülen: " + lastKnownPlayerPosition);
                EnterSearchState();
            }
        }
    }

    // ===============================================================
    // DURUM YÖNETİMİ
    // ===============================================================

    void EnterChaseState()
    {
        StopAllStateCoroutines();
        
        currentState = AIState.Chase;
        agent.speed = isInRageMode ? chaseSpeed * rageSpeedMultiplier : chaseSpeed;
        agent.stoppingDistance = stopDistanceToPlayer;
        agent.isStopped = false;
        
        Debug.Log("[SlasherAI] >>> CHASE BAŞLADI!");
    }

    void EnterInvestigateState(Vector3 target)
    {
        StopAllStateCoroutines();
        
        currentState = AIState.Investigate;
        currentTargetPos = target;
        agent.speed = isInRageMode ? investigateSpeed * rageSpeedMultiplier : investigateSpeed;
        agent.stoppingDistance = 1.5f;
        agent.isStopped = false;
        agent.SetDestination(target);
        
        Debug.Log("[SlasherAI] >>> INVESTIGATE: " + target);
    }

    void EnterSearchState()
    {
        StopAllStateCoroutines();
        
        currentState = AIState.Searching;
        searchCoroutine = StartCoroutine(SearchRoutine());
        
        Debug.Log("[SlasherAI] >>> SEARCHING BAŞLADI");
    }

    void EnterPatrolState()
    {
        StopAllStateCoroutines();
        
        currentState = AIState.Patrol;
        agent.speed = isInRageMode ? patrolSpeed * rageSpeedMultiplier : patrolSpeed;
        agent.stoppingDistance = 0.5f;
        agent.isStopped = false;
        
        SetNewPatrolDestination();
        
        Debug.Log("[SlasherAI] >>> PATROL'E DÖNÜLDÜ");
    }

    void StopAllStateCoroutines()
    {
        if (searchCoroutine != null)
        {
            StopCoroutine(searchCoroutine);
            searchCoroutine = null;
        }
        if (stoneCoroutine != null)
        {
            StopCoroutine(stoneCoroutine);
            stoneCoroutine = null;
        }
        investigatingStone = false;
    }

    // ===============================================================
    // PATROL DAVRANIŞI
    // ===============================================================

    void HandlePatrol()
    {
        if (isProcessingState) return;
        
        agent.speed = isInRageMode ? patrolSpeed * rageSpeedMultiplier : patrolSpeed;
        
        // Hedefe ulaştık mı?
        if (!agent.pathPending && agent.remainingDistance < 1.5f)
        {
            StartCoroutine(PatrolWaitAndMove());
        }
    }

    IEnumerator PatrolWaitAndMove()
    {
        isProcessingState = true;
        
        // Rage modunda daha az bekle
        float waitTime = isInRageMode ? patrolWaitTime * 0.3f : patrolWaitTime;
        yield return new WaitForSeconds(waitTime);
        
        if (currentState == AIState.Patrol)
        {
            SetNewPatrolDestination();
        }
        
        isProcessingState = false;
    }

    void SetNewPatrolDestination()
    {
        Vector3 newDest = GetSmartPatrolPoint();
        
        if (newDest != Vector3.zero)
        {
            agent.SetDestination(newDest);
            
            // Geçmişe ekle
            patrolHistory.Add(newDest);
            if (patrolHistory.Count > maxPatrolHistory)
                patrolHistory.RemoveAt(0);
        }
    }

    Vector3 GetSmartPatrolPoint()
    {
        // 10 deneme yap
        for (int i = 0; i < 10; i++)
        {
            Vector3 randomDir = Random.insideUnitSphere * patrolRadius;
            randomDir.y = 0;
            Vector3 targetPos = transform.position + randomDir;
            
            NavMeshHit hit;
            if (NavMesh.SamplePosition(targetPos, out hit, patrolRadius, NavMesh.AllAreas))
            {
                // Son gidilen noktalara yakın mı kontrol et
                bool tooClose = false;
                foreach (Vector3 oldPos in patrolHistory)
                {
                    if (Vector3.Distance(hit.position, oldPos) < minPatrolDistance)
                    {
                        tooClose = true;
                        break;
                    }
                }
                
                if (!tooClose)
                {
                    // Yol var mı kontrol et
                    NavMeshPath path = new NavMeshPath();
                    if (agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
                    {
                        return hit.position;
                    }
                }
            }
        }
        
        // Bulunamazsa basit random
        Vector3 fallbackDir = Random.insideUnitSphere * patrolRadius * 0.5f;
        fallbackDir.y = 0;
        NavMeshHit fallbackHit;
        if (NavMesh.SamplePosition(transform.position + fallbackDir, out fallbackHit, patrolRadius, NavMesh.AllAreas))
        {
            return fallbackHit.position;
        }
        
        return transform.position;
    }

    // ===============================================================
    // INVESTIGATE DAVRANIŞI
    // ===============================================================

    void HandleInvestigate()
    {
        agent.speed = isInRageMode ? investigateSpeed * rageSpeedMultiplier : investigateSpeed;
        
        // Hedefe git
        if (!agent.pathPending && agent.remainingDistance < 2f)
        {
            // Hedefe ulaştık - etrafı ara
            EnterSearchState();
        }
    }

    // ===============================================================
    // CHASE DAVRANIŞI
    // ===============================================================

    void HandleChase()
    {
        if (player == null) return;
        
        agent.speed = isInRageMode ? chaseSpeed * rageSpeedMultiplier : chaseSpeed;
        agent.stoppingDistance = stopDistanceToPlayer;
        
        // SADECE oyuncuyu görüyorsak gerçek pozisyonuna git
        // Görmüyorsak son bilinen konuma git
        bool canSeePlayer = CanCurrentlySeePlayer();
        
        if (canSeePlayer)
        {
            // Oyuncuyu görüyoruz - gerçek pozisyona git
            agent.SetDestination(player.position);
            lastKnownPlayerPosition = player.position;
            lastPlayerSeenTime = Time.time;
        }
        else
        {
            // Oyuncuyu görmüyoruz - son bilinen konuma git
            agent.SetDestination(lastKnownPlayerPosition);
        }
    }

    // Oyuncuyu şu an görüyor muyuz? (Engel var mı, görüş açısında mı?)
    bool CanCurrentlySeePlayer()
    {
        if (player == null) return false;
        
        float distToPlayer = Vector3.Distance(transform.position, player.position);
        float effectiveViewDist = isInRageMode ? viewDistance * rageRadiusMultiplier : viewDistance;
        
        // Mesafe kontrolü
        if (distToPlayer > effectiveViewDist) return false;
        
        // Görüş açısı kontrolü - Chase modunda biraz daha geniş açı
        Vector3 dirToPlayer = (player.position - transform.position).normalized;
        float angleToPlayer = Vector3.Angle(transform.forward, dirToPlayer);
        float effectiveAngle = viewAngle * 1.2f; // Chase'de biraz daha geniş
        
        // Çok yakınsa açıyı önemseme
        if (distToPlayer < closeRangeDistance)
        {
            effectiveAngle = 180f;
        }
        
        if (angleToPlayer > effectiveAngle / 2f) return false;
        
        // Raycast - engel var mı?
        RaycastHit hit;
        Vector3 eyePos = transform.position + Vector3.up * 1.6f;
        Vector3 playerCenter = player.position + Vector3.up * 1f;
        
        if (Physics.Raycast(eyePos, (playerCenter - eyePos).normalized, out hit, effectiveViewDist))
        {
            if (hit.collider.CompareTag("Player"))
            {
                return true;
            }
        }
        
        return false;
    }

    // ===============================================================
    // SEARCH DAVRANIŞI
    // ===============================================================

    IEnumerator SearchRoutine()
    {
        agent.speed = isInRageMode ? searchSpeed * rageSpeedMultiplier : searchSpeed;
        agent.stoppingDistance = 1f;
        
        int searchPoints = isInRageMode ? 5 : 3;
        float searchRadius = isInRageMode ? 15f : 10f;
        
        for (int i = 0; i < searchPoints; i++)
        {
            // Oyuncu görüldüyse çık
            if (currentState == AIState.Chase)
            {
                yield break;
            }
            
            // Arama noktası belirle
            Vector3 searchDir = Random.insideUnitSphere * searchRadius;
            searchDir.y = 0;
            Vector3 searchTarget = lastKnownPlayerPosition + searchDir;
            
            NavMeshHit hit;
            if (NavMesh.SamplePosition(searchTarget, out hit, searchRadius, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                
                // Hedefe ulaşana kadar bekle (max 4 saniye)
                float timeout = 4f;
                float elapsed = 0f;
                
                while (elapsed < timeout && currentState == AIState.Searching)
                {
                    if (!agent.pathPending && agent.remainingDistance < 1.5f)
                    {
                        break;
                    }
                    
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                
                // Kısa bekleme
                yield return new WaitForSeconds(0.5f);
            }
        }
        
        // Arama bitti, patrol'e dön
        if (currentState == AIState.Searching)
        {
            EnterPatrolState();
        }
    }

    // ===============================================================
    // TAŞ SESİ SİSTEMİ
    // ===============================================================

    public void InvestigateStoneSound(Vector3 stonePosition)
    {
        Debug.Log("[SlasherAI] >>> TAŞ SESİ DUYULDU: " + stonePosition);
        
        // Chase modundaysak taşı umursama
        if (currentState == AIState.Chase) return;
        
        stoneInvestigationTarget = stonePosition;
        investigatingStone = true;
        
        // Mevcut coroutine'leri durdur
        StopAllStateCoroutines();
        
        // Investigate moduna geç
        currentState = AIState.Investigate;
        currentTargetPos = stonePosition;
        agent.speed = investigateSpeed;
        agent.SetDestination(stonePosition);
        
        // Taş araştırma coroutine'i başlat
        stoneCoroutine = StartCoroutine(StoneInvestigationRoutine());
    }

    IEnumerator StoneInvestigationRoutine()
    {
        float timeout = 12f;
        float elapsed = 0f;
        
        while (elapsed < timeout && investigatingStone)
        {
            // Oyuncu görüldüyse çık
            if (currentState == AIState.Chase)
            {
                investigatingStone = false;
                yield break;
            }
            
            // Hedefe ulaştık mı?
            if (!agent.pathPending && agent.remainingDistance < 2f)
            {
                Debug.Log("[SlasherAI] Taş konumuna ulaşıldı - etraf kontrol ediliyor");
                
                // Kısa bekleme ve etrafı kontrol
                yield return new WaitForSeconds(1f);
                
                // Oyuncu yakında mı?
                if (player != null)
                {
                    float distToPlayer = Vector3.Distance(transform.position, player.position);
                    if (distToPlayer < 10f)
                    {
                        // Görüş kontrolü
                        Vector3 dirToPlayer = (player.position - transform.position).normalized;
                        RaycastHit hit;
                        if (Physics.Raycast(transform.position + Vector3.up * 1.6f, dirToPlayer, out hit, 15f))
                        {
                            if (hit.collider.CompareTag("Player"))
                            {
                                Debug.Log("[SlasherAI] >>> OYUNCU YAKALANDI!");
                                investigatingStone = false;
                                EnterChaseState();
                                yield break;
                            }
                        }
                    }
                }
                
                // Kimse yok - RAGE MODE!
                Debug.Log("[SlasherAI] >>> KİMSE YOK - RAGE MODE!");
                investigatingStone = false;
                ActivateRageMode();
                EnterPatrolState();
                yield break;
            }
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        // Timeout - rage mode
        if (investigatingStone)
        {
            Debug.Log("[SlasherAI] Taş araştırması timeout - RAGE MODE");
            investigatingStone = false;
            ActivateRageMode();
            EnterPatrolState();
        }
    }

    // ===============================================================
    // RAGE MODE
    // ===============================================================

    private float rageModeTimer = 0f;

    void ActivateRageMode()
    {
        if (isInRageMode) return;
        
        isInRageMode = true;
        rageModeTimer = rageModeDuration;
        
        // Hızları artır
        patrolSpeed = originalPatrolSpeed * rageSpeedMultiplier;
        chaseSpeed = originalChaseSpeed * rageSpeedMultiplier;
        viewDistance = originalViewDistance * rageRadiusMultiplier;
        maxHearingRange = originalHearingRange * rageRadiusMultiplier;
        
        Debug.Log("[SlasherAI] 🔥 RAGE MODE AKTİF! Süre: " + rageModeDuration + "s");
        
        // Rage patrol başlat
        if (rageCoroutine != null) StopCoroutine(rageCoroutine);
        rageCoroutine = StartCoroutine(RagePatrolRoutine());
    }

    void DeactivateRageMode()
    {
        isInRageMode = false;
        
        // Orijinal değerlere dön
        patrolSpeed = originalPatrolSpeed;
        chaseSpeed = originalChaseSpeed;
        viewDistance = originalViewDistance;
        maxHearingRange = originalHearingRange;
        
        if (rageCoroutine != null)
        {
            StopCoroutine(rageCoroutine);
            rageCoroutine = null;
        }
        
        Debug.Log("[SlasherAI] ❄️ RAGE MODE BİTTİ");
    }

    void UpdateRageMode()
    {
        if (!isInRageMode) return;
        
        rageModeTimer -= Time.deltaTime;
        if (rageModeTimer <= 0f)
        {
            DeactivateRageMode();
        }
    }

    IEnumerator RagePatrolRoutine()
    {
        while (isInRageMode)
        {
            // Rage modunda çok sık hedef değiştir
            if (currentState == AIState.Patrol && !agent.pathPending && agent.remainingDistance < 3f)
            {
                SetNewPatrolDestination();
            }
            
            yield return new WaitForSeconds(0.8f);
        }
    }

    public void TriggerRageMode()
    {
        ActivateRageMode();
    }

    // ===============================================================
    // ÇARPIŞMA
    // ===============================================================

    void OnCollisionEnter(Collision col)
    {
        if (col.gameObject.CompareTag("Player"))
        {
            agent.isStopped = true;
            currentState = AIState.Idle;
            
            if (DeathVideoPlayer.instance != null)
            {
                DeathVideoPlayer.instance.PlayDeathVideo();
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                SceneManager.LoadScene("GameOverScene");
            }
        }
    }

    // ===============================================================
    // DEBUG / GIZMOS
    // ===============================================================

    void OnDrawGizmos()
    {
        // Duyma mesafesi
        Gizmos.color = isInRageMode ? new Color(1f, 0f, 0f, 0.2f) : new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, maxHearingRange);

        // Görüş konisi
        Gizmos.color = isInRageMode ? new Color(1f, 0.3f, 0f, 0.8f) : new Color(1f, 0f, 0f, 0.8f);
        Vector3 leftView = Quaternion.Euler(0, -viewAngle / 2, 0) * transform.forward * viewDistance;
        Vector3 rightView = Quaternion.Euler(0, viewAngle / 2, 0) * transform.forward * viewDistance;
        Gizmos.DrawRay(transform.position + Vector3.up * 1.6f, leftView);
        Gizmos.DrawRay(transform.position + Vector3.up * 1.6f, rightView);

        // Taş investigation
        if (investigatingStone)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(stoneInvestigationTarget, 2f);
            Gizmos.DrawLine(transform.position, stoneInvestigationTarget);
        }
        
        // Son bilinen oyuncu konumu
        if (lastKnownPlayerPosition != Vector3.zero)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(lastKnownPlayerPosition, 1f);
        }

        // Patrol geçmişi
        Gizmos.color = Color.green;
        foreach (Vector3 point in patrolHistory)
        {
            Gizmos.DrawWireCube(point, Vector3.one * 0.5f);
        }
    }

    // Debug bilgisi için
    void OnGUI()
    {
        #if UNITY_EDITOR
        if (!Application.isPlaying) return;
        
        GUIStyle style = new GUIStyle();
        style.fontSize = 14;
        style.normal.textColor = Color.white;
        
        string info = "AI State: " + currentState.ToString();
        if (isInRageMode) info += " [RAGE: " + rageModeTimer.ToString("F1") + "s]";
        info += "\nSpeed: " + agent.speed.ToString("F1");
        
        GUI.Label(new Rect(10, 10, 300, 60), info, style);
        #endif
    }
}
