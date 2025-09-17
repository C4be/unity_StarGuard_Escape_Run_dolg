using UnityEngine;

public class ResourcePickupEffect : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 15f;
    public float acceleration = 2f;
    public float rotationSpeed = 5f;
    
    [Header("Effects")]
    public float destroyDelay = 0.2f;
    public GameObject pickupEffect;
    
    private Transform shipTransform;
    private Rigidbody rb;
    private bool isMoving = false;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        shipTransform = GameObject.FindGameObjectWithTag("Ship")?.transform;
        
        if (shipTransform == null)
        {
            Debug.LogError("Ship not found for resource pickup!");
            Destroy(gameObject);
            return;
        }
        
        // Начинаем движение с небольшой задержкой
        Invoke(nameof(StartMoving), 0.3f);
    }
    
    void StartMoving()
    {
        isMoving = true;
        
        // Добавляем случайное вращение
        if (rb != null)
        {
            rb.angularVelocity = Random.insideUnitSphere * rotationSpeed;
        }
    }
    
    void FixedUpdate()
    {
        if (!isMoving || shipTransform == null) return;
        
        // Направление к кораблю
        Vector3 direction = (shipTransform.position - transform.position).normalized;
        
        // Ускоряем движение со временем
        moveSpeed += acceleration * Time.fixedDeltaTime;
        
        // Движемся к кораблю
        if (rb != null)
        {
            rb.linearVelocity = direction * moveSpeed;
        }
        else
        {
            transform.position += direction * moveSpeed * Time.fixedDeltaTime;
        }
        
        // Проверяем, достиг ли корабля
        if (Vector3.Distance(transform.position, shipTransform.position) < 1f)
        {
            ReachShip();
        }
    }
    
    void ReachShip()
    {
        isMoving = false;
        
        // Создаем эффект подбора
        if (pickupEffect != null)
        {
            Instantiate(pickupEffect, transform.position, Quaternion.identity);
        }
        
        // Уничтожаем объект с задержкой
        Destroy(gameObject, destroyDelay);
    }
}