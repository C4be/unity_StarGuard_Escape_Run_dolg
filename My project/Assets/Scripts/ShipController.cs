using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ShipController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float mainThrust = 30000f;
    public float maxSpeed = 100000f;
    public float boostMultiplier = 3f;

    [Header("Rotation Settings")]
    public float mouseSensitivity = 100f;
    public float rotationSmoothness = 5f;
    public float levelingSpeed = 2f;
    public float minVerticalAngle = -90f;
    public float maxVerticalAngle = 90f;

    [Header("Damping Overrides")]
    public float linearDamping = 0.2f;
    public float angularDamping = 0.5f;

    [Header("Health Settings")]
    public float maxHealth = 20000000f;
    public float healthRegenRate = 1000f;
    private float currentHealth;

    [Header("Attack Settings")]
    public KeyCode shootKey = KeyCode.Space;
    public GameObject bulletPrefab;
    public float bulletSpeed = 20f;
    public float shootInterval = 0.5f;
    private float nextShootTime;

    [Header("Camera Settings")]
    public Transform shipCameraPivot;
    public Camera shipCamera;

    [Header("Shake Settings")]
    public float shakeDuration = 0.5f;
    public float shakeMagnitude = 0.1f;
    private float shakeTimer = 0f;
    private Vector3 originalCameraLocalPosition;
    private bool isShaking = false;

    [Header("Victory Settings")]
    public Transform targetPoint;
    public float victoryDistance = 5f;
    public GameObject victoryText;

    private Rigidbody rb;
    private float currentThrust = 0f;
    private float targetYaw = 0f;
    private float targetPitch = 0f;
    private Quaternion targetRotation;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearDamping = linearDamping;
            rb.angularDamping = angularDamping;
            rb.useGravity = false;
            rb.maxAngularVelocity = 3f;
            Debug.Log($"Ship Rigidbody initialized: Use Gravity = {rb.useGravity}, Is Kinematic = {rb.isKinematic}");
        }
        else
        {
            Debug.LogError("Rigidbody component not found on Ship!");
        }
        currentHealth = maxHealth;
        targetYaw = transform.eulerAngles.y;
        targetRotation = transform.rotation;

        if (victoryText != null)
        {
            victoryText.SetActive(false);
            Debug.Log("Victory text initialized: " + victoryText.name);
        }
        else
        {
            Debug.LogError("Victory text is not assigned in the inspector!");
        }

        if (shipCamera != null && shipCameraPivot != null)
        {
            originalCameraLocalPosition = shipCamera.transform.localPosition;
        }
        else
        {
            Debug.LogError("shipCamera or shipCameraPivot is not assigned!");
        }

        enabled = false;
    }

    void Update()
    {
        if (!enabled) return;

        // Обработка ввода для движения
        if (Input.GetKey(KeyCode.W))
        {
            currentThrust = mainThrust;
            if (Input.GetKey(KeyCode.LeftShift))
            {
                currentThrust *= boostMultiplier;
            }
            Debug.Log($"W pressed, currentThrust: {currentThrust}");
        }
        else
        {
            currentThrust = 0f;
        }

        // Обработка ввода для поворотов
        float yawInput = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float pitchInput = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        // Обновление целевых углов
        targetYaw += yawInput;
        targetPitch -= pitchInput;
        targetPitch = Mathf.Clamp(targetPitch, minVerticalAngle, maxVerticalAngle);

        // Плавное выравнивание pitch к нулю
        if (Mathf.Abs(pitchInput) < 0.01f)
        {
            targetPitch = Mathf.Lerp(targetPitch, 0f, levelingSpeed * Time.deltaTime);
        }

        // Поворот камеры
        if (shipCameraPivot != null)
        {
            shipCameraPivot.localRotation = Quaternion.Euler(targetPitch, 0f, 0f);
        }
        else
        {
            Debug.LogError("shipCameraPivot is not assigned!");
        }

        // Эффект тряски
        if (isShaking)
        {
            if (shakeTimer > 0)
            {
                shakeTimer -= Time.deltaTime;
                if (shipCamera != null)
                {
                    Vector3 randomOffset = Random.insideUnitSphere * shakeMagnitude;
                    shipCamera.transform.localPosition = originalCameraLocalPosition + randomOffset;
                }
            }
            else
            {
                if (shipCamera != null)
                {
                    shipCamera.transform.localPosition = originalCameraLocalPosition;
                }
                isShaking = false;
            }
        }

        // Стрельба
        if (Input.GetKeyDown(shootKey) && Time.time >= nextShootTime)
        {
            Shoot();
            nextShootTime = Time.time + shootInterval;
        }

        // Регенерация здоровья
        if (currentHealth < maxHealth)
        {
            currentHealth += healthRegenRate * Time.deltaTime;
            currentHealth = Mathf.Min(currentHealth, maxHealth);
            Debug.Log($"Ship health: {currentHealth}/{maxHealth}");
        }

        // Проверка условия победы
        if (targetPoint != null && Vector3.Distance(transform.position, targetPoint.position) < victoryDistance)
        {
            Debug.Log("Victory condition met. Distance: " + Vector3.Distance(transform.position, targetPoint.position));
            if (victoryText != null)
            {
                Canvas canvas = victoryText.GetComponentInParent<Canvas>();
                if (canvas != null && !canvas.gameObject.activeSelf)
                {
                    canvas.gameObject.SetActive(true);
                    Debug.Log("Canvas activated: " + canvas.gameObject.name);
                }
                victoryText.SetActive(true);
                Debug.Log("Victory text activated: " + victoryText.activeSelf);
                Debug.Log("Victory text parent active: " + (victoryText.transform.parent != null ? victoryText.transform.parent.gameObject.activeSelf : "No parent"));
                Debug.Log("Ура, вы справились!");
                Time.timeScale = 0;
            }
            else
            {
                Debug.LogError("Victory text is null!");
            }
        }
        else
        {
            Debug.Log("Victory condition not met. Distance: " + Vector3.Distance(transform.position, targetPoint.position));
        }
    }

    void FixedUpdate()
    {
        if (!enabled) return;

        // Применение движения
        rb.AddRelativeForce(Vector3.forward * currentThrust * Time.fixedDeltaTime, ForceMode.Force);

        // Плавное вращение корабля
        targetRotation = Quaternion.Euler(0f, targetYaw, 0f);
        rb.MoveRotation(Quaternion.Lerp(rb.rotation, targetRotation, Time.fixedDeltaTime * rotationSmoothness));

        // Ограничение скорости
        if (rb.linearVelocity.magnitude > maxSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }

        Debug.Log($"Ship velocity: {rb.linearVelocity.magnitude}, Position: {rb.position}, Yaw: {targetYaw}, Pitch: {targetPitch}");
    }

    void Shoot()
    {
        if (bulletPrefab != null)
        {
            GameObject bullet = Instantiate(bulletPrefab, shipCameraPivot.position, shipCameraPivot.rotation);
            if (bullet != null)
            {
                Rigidbody bulletRb = bullet.GetComponent<Rigidbody>();
                if (bulletRb != null)
                {
                    bulletRb.linearVelocity = shipCameraPivot.forward * bulletSpeed;
                }
                BulletBehaviour bulletBehaviour = bullet.GetComponent<BulletBehaviour>();
                if (bulletBehaviour != null)
                {
                    bulletBehaviour.targetTag = "Drone";
                }
                Debug.Log("Ship fired");
            }
        }
        else
        {
            Debug.LogError("Bullet prefab is not assigned!");
        }
    }

    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        Debug.Log($"Ship took damage, health: {currentHealth}/{maxHealth}");
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void Shake()
    {
        isShaking = true;
        shakeTimer = shakeDuration;
        Debug.Log("Ship shaking");
    }

    void Die()
    {
        Debug.Log("Ship destroyed");
        enabled = false;
    }

    public float GetCurrentHealth()
    {
        return currentHealth;
    }

    public float GetMaxHealth()
    {
        return maxHealth;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Bullet"))
        {
            TakeDamage(5f);
            Destroy(collision.gameObject);
        }
        else if (collision.gameObject.CompareTag("Meteorite"))
        {
            TakeDamage(10f);
            Shake();
            Destroy(collision.gameObject);
            Debug.Log("Meteorite hit ship, dealt 10 damage");
        }
    }
}