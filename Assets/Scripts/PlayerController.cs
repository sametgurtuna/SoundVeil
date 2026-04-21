using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Hareket Ayarları")]
    public float walkSpeed = 4f;
    public float runSpeed = 8f;
    public float crouchSpeed = 2f;
    public float gravity = -19.62f;
    public float jumpHeight = 1.2f;

    [Header("Eğilme Ayarları")]
    public float standHeight = 2f;
    public float crouchHeight = 1f;
    public Transform cameraTransform;

    [Header("Durum Kontrolleri (YENİ)")]
    public bool canRun = true;

    [Header("INTRO / CUTSCENE KONTROLÜ (YENİ)")]
    public bool canControl = true;

    [Header("Ses Çıktısı")]
    public float currentNoise = 0f;

    [Header("Hareket Ses Seviyeleri")]
    [Tooltip("Çömelirken çıkan ses (neredeyse sıfır)")]
    public float crouchNoiseLevel = 0.02f;
    [Tooltip("Yürürken çıkan ses")]
    public float walkNoiseLevel = 0.15f;
    [Tooltip("Koşarken çıkan ses (en yüksek)")]
    public float runNoiseLevel = 0.5f;
    [Tooltip("Zıplarken çıkan ses")]
    public float jumpNoiseLevel = 0.7f;
    [Tooltip("Ses geçiş yumuşaklığı")]
    public float noiseSmoothSpeed = 8f;

    // Hareket durumu
    private float movementNoise = 0f;    // Hareket kaynaklı ses
    private float targetMovementNoise = 0f;

    private CharacterController controller;
    private Vector3 velocity;
    private float targetHeight;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        targetHeight = standHeight;

        if (cameraTransform == null)
            cameraTransform = GetComponentInChildren<Camera>().transform;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // ---------------------------------------------------------
        // 🔒 INTRO / CUTSCENE KİLİDİ
        // ---------------------------------------------------------
        if (!canControl)
        {
            // Yerçekimi çalışsın (havada asılı kalmasın)
            if (controller.isGrounded && velocity.y < 0)
                velocity.y = -2f;

            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
            return;
        }

        // ---------------------------------------------------------
        // NORMAL OYUN AKIŞI
        // ---------------------------------------------------------

        // 1. ZEMİN KONTROLÜ
        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        // 2. HAREKET GİRDİSİ
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 move = transform.right * x + transform.forward * z;

        // 3. HIZ AYARLAMA
        float speed = walkSpeed;

        if (move.magnitude > 0)
        {
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C))
            {
                targetHeight = crouchHeight;
                speed = crouchSpeed;
            }
            else
            {
                targetHeight = standHeight;

                if (Input.GetKey(KeyCode.LeftShift) && canRun)
                {
                    speed = runSpeed;
                }
            }
        }
        else
        {
            if (Input.GetKey(KeyCode.LeftControl))
                targetHeight = crouchHeight;
            else
                targetHeight = standHeight;
        }

        // ---------------------------------------------------------
        // SES SİSTEMİ (HAREKET + MİKROFON)
        // ---------------------------------------------------------
        UpdateMovementNoise(move.magnitude > 0.1f, speed);

        // Mikrofon sesi
        float micNoise = 0f;
        if (MicInput.instance != null)
        {
            micNoise = MicInput.instance.MicLoudness;
        }

        // Toplam ses = Hareket sesi + Mikrofon sesi (en yükseği al)
        currentNoise = Mathf.Max(movementNoise, micNoise);

        // ---------------------------------------------------------
        // ZIPLAMA
        // ---------------------------------------------------------
        if (Input.GetButtonDown("Jump") &&
            controller.isGrounded &&
            targetHeight == standHeight)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            
            // Zıplama sesi spike
            movementNoise = jumpNoiseLevel;
        }

        // ---------------------------------------------------------
        // FİZİK UYGULAMA
        // ---------------------------------------------------------

        // Boy geçişi
        controller.height = Mathf.Lerp(
            controller.height,
            targetHeight,
            Time.deltaTime * 10f
        );

        // Kamera yüksekliği
        Vector3 camPos = cameraTransform.localPosition;
        camPos.y = Mathf.Lerp(
            camPos.y,
            targetHeight * 0.4f,
            Time.deltaTime * 10f
        );
        cameraTransform.localPosition = camPos;

        // Hareket
        controller.Move(move * speed * Time.deltaTime);

        // Yerçekimi
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    void UpdateMovementNoise(bool isMoving, float currentSpeed)
    {
        if (!isMoving || !controller.isGrounded)
        {
            // Hareket etmiyorsa veya havadaysa ses yok
            targetMovementNoise = 0f;
        }
        else if (targetHeight == crouchHeight)
        {
            // Çömeliyorsa - neredeyse sessiz
            targetMovementNoise = crouchNoiseLevel;
        }
        else if (currentSpeed >= runSpeed - 0.1f)
        {
            // Koşuyorsa - yüksek ses
            targetMovementNoise = runNoiseLevel;
        }
        else
        {
            // Yürüyorsa - orta ses
            targetMovementNoise = walkNoiseLevel;
        }

        // Yumuşak geçiş
        movementNoise = Mathf.Lerp(movementNoise, targetMovementNoise, Time.deltaTime * noiseSmoothSpeed);
    }
}
