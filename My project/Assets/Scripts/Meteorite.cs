using UnityEngine;
using System.Linq;

public class Meteorite : MonoBehaviour
{
    [Header("Meteorite Settings")]
    public float damage = 10f;
    public float health = 50f;
    public float resourceDrop = 10f;
    public GameObject destructionEffect;
    
    [Header("Physics Settings")]
    public float baseMass = 5f;
    public float gravityMultiplier = 3f;
    
    [Header("Resource Pickup")]
    public GameObject resourcePickupPrefab;
    
    private Rigidbody rb;
    private bool isReturningToPool = false;
    private bool isUnderGravityInfluence = false;
    private Vector3 lastPosition;
    private float positionCheckInterval = 0.5f;
    private float nextPositionCheck = 0f;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        
        // Важно: настраиваем Rigidbody для стабильности
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.sleepThreshold = 0.1f;
        
        UpdateMass();
        
        // Сохраняем начальную позицию
        lastPosition = transform.position;
        
        // Добавляем начальное случайное движение
        rb.linearVelocity = Random.insideUnitSphere * 2f;
        rb.angularVelocity = Random.insideUnitSphere * 0.2f;
    }
    
    void Update()
    {
        // Проверяем на резкие перемещения (телепортацию)
        if (Time.time >= nextPositionCheck)
        {
            CheckForTeleportation();
            nextPositionCheck = Time.time + positionCheckInterval;
        }
    }
    
    void CheckForTeleportation()
    {
        Vector3 currentPosition = transform.position;
        float distance = Vector3.Distance(currentPosition, lastPosition);
        
        // Если объект переместился слишком быстро, это телепортация
        if (distance > 50f && Time.time > 1f) // Игнорируем первый кадр
        {
            Debug.LogWarning($"Meteorite {gameObject.name} teleported from {lastPosition} to {currentPosition}");
            // Сбрасываем скорость после телепортации
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
        
        lastPosition = currentPosition;
    }
    
    void UpdateMass()
    {
        if (rb != null)
        {
            float sizeMultiplier = transform.localScale.magnitude;
            rb.mass = baseMass * sizeMultiplier;
        }
    }
    
    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ship"))
        {
            ShipController shipController = collision.gameObject.GetComponent<ShipController>();
            if (shipController != null)
            {
                shipController.TakeDamage(damage);
                shipController.Shake();
                Debug.Log($"Meteorite hit ship, dealt {damage} damage");
            }
            
            ResourceManager.Instance.AddResource(resourceDrop);
            
            if (destructionEffect != null)
            {
                Instantiate(destructionEffect, transform.position, Quaternion.identity);
            }
            
            CreateResourcePickupEffect();
            ReturnToPool();
        }
    }
    
    public void TakeDamage(float damage)
    {
        health -= damage;
        if (health <= 0)
        {
            ResourceManager.Instance.AddResource(resourceDrop);
            
            if (destructionEffect != null)
            {
                Instantiate(destructionEffect, transform.position, Quaternion.identity);
            }
            
            CreateResourcePickupEffect();
            ReturnToPool();
        }
    }
    
    void CreateResourcePickupEffect()
    {
        if (resourcePickupPrefab != null)
        {
            GameObject pickupEffect = Instantiate(resourcePickupPrefab, transform.position, Quaternion.identity);
            
            ResourcePickupEffect effectScript = pickupEffect.GetComponent<ResourcePickupEffect>();
                        
            Debug.Log("Created resource pickup effect");
        }
        else
        {
            Debug.LogWarning("Resource pickup prefab is not assigned");
        }
    }
    
    void ReturnToPool()
    {
        if (isReturningToPool) return;
        isReturningToPool = true;
        
        // Плавно останавливаем движение
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep(); // Усыпляем Rigidbody для экономии ресурсов
        }
        
        // Отключаем объект
        gameObject.SetActive(false);
    }
    
    public void ResetMeteorite()
    {
        isReturningToPool = false;
        isUnderGravityInfluence = false;
        health = 50f;
        
        UpdateMass();
        
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp(); // Просыпаем Rigidbody
        }
        
        // Сбрасываем позицию проверки
        lastPosition = transform.position;
    }
    
    public void ApplyGravityEffect(Vector3 force)
    {
        if (rb == null) return;
        
        isUnderGravityInfluence = true;
        
        float originalMass = rb.mass;
        rb.mass = originalMass / gravityMultiplier;
        
        rb.AddForce(force * gravityMultiplier, ForceMode.Impulse);
        
        Invoke(nameof(RestoreMass), 0.2f);
        
        Debug.Log($"Applied gravity effect to meteorite {gameObject.name}. Force: {force * gravityMultiplier}");
    }
    
    private void RestoreMass()
    {
        if (rb != null)
        {
            UpdateMass();
            isUnderGravityInfluence = false;
        }
    }
    
    void OnDrawGizmosSelected()
    {
        if (isUnderGravityInfluence)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, transform.localScale.magnitude * 1.5f);
        }
    }
}