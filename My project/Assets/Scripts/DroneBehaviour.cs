using UnityEngine;
using System.Collections.Generic;

public class DroneBehaviour : MonoBehaviour
{
    [Header("Health & Resources")]
    public float maxHealth = 50f;
    public float currentHealth;
    public float resourceDrop = 20f;
    
    [Header("Movement Settings")]
    public float speed = 12f;
    public float rotationSpeed = 5f;
    public float approachDistance = 40f;
    public float waypointReachedDistance = 2f;
    
    [Header("Orbit Settings")]
    public float minOrbitRadius = 25f;
    public float maxOrbitRadius = 45f;
    public float heightVariation = 5f;
    public float orbitSpeed = 1.5f;
    
    [Header("Combat Settings")]
    public float shootInterval = 2f;
    public float predictionTime = 1f;
    public float lineOfSightCheckInterval = 0.5f;
    public float bulletOffset = 2f; // Смещение пули вперед от дрона
    
    [Header("Layer Settings")]
    public LayerMask obstacleLayers;
    public LayerMask shipLayer;
    
    [Header("References")]
    public GameObject bulletPrefab;
    public GameObject deathEffect;
    public Transform firePoint; // Точка создания пули
    
    private enum DroneState { Approaching, Orbiting, GravityAffected, Recovering }
    private DroneState currentState = DroneState.Approaching;
    
    private Rigidbody rb;
    private Transform shipTransform;
    private ShipController shipController;
    
    // Навигация
    private List<Vector3> currentPath;
    private int currentWaypointIndex;
    private float nextPathUpdate;
    private bool pathCalculationFailed = false;
    
    // Параметры орбиты
    private float orbitRadius;
    private float orbitHeightOffset;
    private float orbitAngle;
    private float orbitPhase;
    
    // Combat
    private float nextShootTime;
    private float lastLineOfSightCheck;
    private bool hasLineOfSight = false;
    
    // Gravity Gun Resistance
    private float gravityEffectTimer = 0f;
    private float gravityEffectDuration = 2f; // Как долго дрон находится под влиянием гравипушки
    private Vector3 externalForce = Vector3.zero;
    
    // Recovery Settings
    private float targetHeightOffset = 0f; // Целевая высота для восстановления
    private float recoverySpeed = 3f; // Скорость восстановления высоты
    private float recoveryTolerance = 0.5f; // Допуск для завершения восстановления
    
    // Events
    public System.Action<GameObject> OnDestroyed;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        shipTransform = GameObject.FindGameObjectWithTag("Ship")?.transform;
        shipController = shipTransform?.GetComponent<ShipController>();
        
        if (shipTransform == null)
        {
            Debug.LogError("Ship not found!");
            enabled = false;
            return;
        }
        
        // Если точка огня не назначена, создаем ее впереди дрона
        if (firePoint == null)
        {
            firePoint = new GameObject("FirePoint").transform;
            firePoint.SetParent(transform);
            firePoint.localPosition = Vector3.forward * bulletOffset;
        }
        
        currentHealth = maxHealth;
        nextShootTime = Time.time + shootInterval;
        nextPathUpdate = Time.time;
        lastLineOfSightCheck = Time.time;
        
        // Инициализируем путь
        currentPath = new List<Vector3>();
        
        // Генерируем уникальные параметры орбиты
        GenerateOrbitParameters();
        
        // Начинаем с подлета к кораблю
        currentState = DroneState.Approaching;
        CalculatePath();
        
        Debug.Log($"Drone initialized: Layer={LayerMask.LayerToName(gameObject.layer)}, Ship Layer={LayerMask.LayerToName(shipTransform.gameObject.layer)}");
    }
    
    void GenerateOrbitParameters()
    {
        orbitRadius = Random.Range(minOrbitRadius, maxOrbitRadius);
        orbitHeightOffset = Random.Range(-heightVariation, heightVariation);
        orbitPhase = Random.Range(0f, Mathf.PI * 2f);
        orbitAngle = orbitPhase;
        
        Debug.Log($"Drone orbit parameters: Radius={orbitRadius}, HeightOffset={orbitHeightOffset}, Phase={orbitPhase}");
    }
    
    void FixedUpdate()
    {
        if (shipTransform == null) return;
        
        // Обновляем таймер влияния гравитации
        if (gravityEffectTimer > 0)
        {
            gravityEffectTimer -= Time.fixedDeltaTime;
            if (gravityEffectTimer <= 0)
            {
                // Переходим в состояние восстановления
                currentState = DroneState.Recovering;
                targetHeightOffset = orbitHeightOffset; // Сохраняем целевую высоту
                externalForce = Vector3.zero;
                Debug.Log($"Drone {gameObject.name} starting recovery to height offset: {targetHeightOffset}");
            }
        }
        
        UpdateState();
        HandleMovement();
        HandleCombat();
    }
    
    void UpdateState()
    {
        // Если дрон под влиянием гравитации или восстанавливается, не меняем состояние
        if (currentState == DroneState.GravityAffected || currentState == DroneState.Recovering) return;
        
        float distanceToShip = Vector3.Distance(transform.position, shipTransform.position);
        
        switch (currentState)
        {
            case DroneState.Approaching:
                if (distanceToShip <= approachDistance)
                {
                    currentState = DroneState.Orbiting;
                    Debug.Log($"Drone {gameObject.name}: Approaching -> Orbiting (Distance: {distanceToShip})");
                }
                break;
                
            case DroneState.Orbiting:
                if (distanceToShip > approachDistance * 1.5f)
                {
                    currentState = DroneState.Approaching;
                    CalculatePath();
                    Debug.Log($"Drone {gameObject.name}: Orbiting -> Approaching (Distance: {distanceToShip})");
                }
                break;
        }
    }
    
    void HandleMovement()
    {
        Vector3 targetPosition = Vector3.zero;
        
        switch (currentState)
        {
            case DroneState.Approaching:
                targetPosition = GetNextWaypoint();
                break;
                
            case DroneState.Orbiting:
                targetPosition = CalculateOrbitPosition();
                break;
                
            case DroneState.GravityAffected:
                // Под влиянием гравитации не управляем движением
                return;
                
            case DroneState.Recovering:
                HandleRecovery();
                return;
        }
        
        if (targetPosition != Vector3.zero)
        {
            MoveToPosition(targetPosition);
        }
    }
    
    void HandleRecovery()
    {
        if (shipTransform == null) return;
        
        // Рассчитываем целевую позицию с учетом высоты корабля и целевого смещения
        Vector3 targetPosition = new Vector3(
            transform.position.x, // Сохраняем текущую X позицию
            shipTransform.position.y + targetHeightOffset, // Целевая высота
            transform.position.z  // Сохраняем текущую Z позицию
        );
        
        // Плавно перемещаем к целевой высоте
        Vector3 newPosition = Vector3.Lerp(
            transform.position, 
            targetPosition, 
            recoverySpeed * Time.fixedDeltaTime
        );
        
        rb.MovePosition(newPosition);
        
        // Проверяем, достигли ли мы целевой высоты
        float heightDifference = Mathf.Abs(transform.position.y - targetPosition.y);
        if (heightDifference <= recoveryTolerance)
        {
            // Восстановление завершено, возвращаемся в нормальное состояние
            currentState = DroneState.Approaching;
            Debug.Log($"Drone {gameObject.name} completed height recovery");
        }
    }
    
    void MoveToPosition(Vector3 targetPosition)
    {
        Vector3 direction = (targetPosition - transform.position).normalized;
        
        // Применяем силу движения только если не под влиянием гравитации
        if (currentState != DroneState.GravityAffected && currentState != DroneState.Recovering)
        {
            Vector3 newPosition = transform.position + direction * speed * Time.fixedDeltaTime;
            rb.MovePosition(newPosition);
        }
        
        // Управляем вращением
        if (direction != Vector3.zero)
        {
            Quaternion targetRotation;
            
            if (currentState == DroneState.Orbiting && shipTransform != null)
            {
                Vector3 toShip = (shipTransform.position - transform.position).normalized;
                targetRotation = Quaternion.LookRotation(toShip);
                targetRotation = Quaternion.Euler(0, targetRotation.eulerAngles.y, 0);
            }
            else
            {
                targetRotation = Quaternion.LookRotation(direction);
                targetRotation = Quaternion.Euler(0, targetRotation.eulerAngles.y, 0);
            }
            
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, Time.fixedDeltaTime * rotationSpeed));
        }
    }
    
    Vector3 GetNextWaypoint()
    {
        // Если корабль не найден, остаемся на месте
        if (shipTransform == null)
        {
            Debug.LogWarning("Drone: Ship not found, staying in place");
            return transform.position;
        }
        
        // Если путь пуст или не инициализирован, создаем новый путь
        if (currentPath == null || currentPath.Count == 0)
        {
            Debug.Log("Drone: Path is null or empty, calculating new path");
            CalculatePath();
            
            // Если после расчета путь все еще пуст, движемся прямо к кораблю
            if (currentPath == null || currentPath.Count == 0)
            {
                Debug.Log("Drone: No path found, moving directly to ship");
                return shipTransform.position;
            }
        }
        
        // Проверяем, нужно ли обновить путь
        if (Time.time >= nextPathUpdate || currentWaypointIndex >= currentPath.Count)
        {
            Debug.Log($"Drone: Updating path (Time: {Time.time}, NextUpdate: {nextPathUpdate}, WaypointIndex: {currentWaypointIndex}/{currentPath.Count})");
            CalculatePath();
            nextPathUpdate = Time.time + 1f;
        }
        
        // Проверяем, что путь не пуст и индекс в пределах диапазона
        if (currentPath != null && currentPath.Count > 0 && currentWaypointIndex < currentPath.Count)
        {
            Vector3 currentWaypoint = currentPath[currentWaypointIndex];
            float distanceToWaypoint = Vector3.Distance(transform.position, currentWaypoint);
            
            Debug.Log($"Drone: Moving to waypoint {currentWaypointIndex}, Distance: {distanceToWaypoint}");
            
            // Проверяем, достигли ли точки
            if (distanceToWaypoint < waypointReachedDistance)
            {
                currentWaypointIndex++;
                Debug.Log($"Drone: Reached waypoint, moving to {currentWaypointIndex}");
                
                if (currentWaypointIndex >= currentPath.Count)
                {
                    Debug.Log("Drone: Reached end of path, calculating new path");
                    CalculatePath();
                }
            }
            
            // Возвращаем текущую точку пути с проверкой
            return currentPath[Mathf.Min(currentWaypointIndex, currentPath.Count - 1)];
        }
        
        // Если что-то пошло не так, движемся к кораблю
        Debug.LogWarning("Drone: Path error, moving directly to ship");
        return shipTransform.position;
    }
    
    Vector3 CalculateOrbitPosition()
    {
        if (shipTransform == null) return transform.position;
        
        orbitAngle += orbitSpeed * Time.fixedDeltaTime;
        
        Vector3 orbitOffset = new Vector3(
            Mathf.Cos(orbitAngle) * orbitRadius,
            orbitHeightOffset,
            Mathf.Sin(orbitAngle) * orbitRadius
        );
        
        return shipTransform.position + orbitOffset;
    }
    
    void CalculatePath()
    {
        if (Pathfinder.Instance != null && shipTransform != null)
        {
            Debug.Log($"Drone: Calculating path from {transform.position} to {shipTransform.position}");
            currentPath = Pathfinder.Instance.FindPath(transform.position, shipTransform.position);
            currentWaypointIndex = 0;
            
            if (currentPath == null || currentPath.Count == 0)
            {
                Debug.LogWarning("Drone: Pathfinder returned null or empty path");
                pathCalculationFailed = true;
                
                // Создаем прямой путь к кораблю
                currentPath = new List<Vector3>();
                currentPath.Add(shipTransform.position);
                Debug.Log("Drone: Created direct path to ship");
            }
            else
            {
                pathCalculationFailed = false;
                Debug.Log($"Drone: Path calculated with {currentPath.Count} waypoints");
            }
        }
        else
        {
            Debug.LogWarning("Drone: Cannot calculate path - Pathfinder or ship is null");
            pathCalculationFailed = true;
        }
    }
    
    void HandleCombat()
    {
        // В состоянии восстановления не стреляем
        if (currentState == DroneState.Recovering) return;
        
        if (currentState == DroneState.Orbiting)
        {
            if (Time.time - lastLineOfSightCheck > lineOfSightCheckInterval)
            {
                hasLineOfSight = HasLineOfSight();
                lastLineOfSightCheck = Time.time;
                
                Debug.Log($"Drone {gameObject.name}: Line of sight check - {hasLineOfSight}");
            }
            
            if (Time.time >= nextShootTime && hasLineOfSight)
            {
                Shoot();
                nextShootTime = Time.time + shootInterval;
            }
        }
    }
    
    void Shoot()
    {
        if (bulletPrefab == null)
        {
            Debug.LogError($"Drone {gameObject.name}: Bullet prefab is not assigned!");
            return;
        }
        
        if (shipTransform == null)
        {
            Debug.LogError($"Drone {gameObject.name}: Ship transform is null!");
            return;
        }
        
        Debug.Log($"=== DRONE SHOOTING ===");
        Debug.Log($"Drone: {gameObject.name}");
        Debug.Log($"Position: {transform.position}");
        Debug.Log($"Ship Position: {shipTransform.position}");
        Debug.Log($"Distance to ship: {Vector3.Distance(transform.position, shipTransform.position)}");
        Debug.Log($"Has line of sight: {hasLineOfSight}");
        Debug.Log($"Time since last shot: {Time.time - (nextShootTime - shootInterval)}");
        
        Vector3 predictedPosition = shipTransform.position;
        if (shipController != null)
        {
            Rigidbody shipRb = shipController.GetComponent<Rigidbody>();
            if (shipRb != null)
            {
                predictedPosition += shipRb.linearVelocity * predictionTime;
                Debug.Log($"Ship velocity: {shipRb.linearVelocity}, Predicted position: {predictedPosition}");
            }
        }
        
        // Используем точку огня вместо позиции дрона
        Vector3 spawnPosition = firePoint != null ? firePoint.position : transform.position + transform.forward * bulletOffset;
        
        Debug.Log($"Bullet spawn position: {spawnPosition}");
        
        GameObject bullet = Instantiate(bulletPrefab, spawnPosition, transform.rotation);
        Rigidbody bulletRb = bullet.GetComponent<Rigidbody>();
        
        if (bulletRb != null)
        {
            Vector3 shootDirection = (predictedPosition - spawnPosition).normalized;
            bulletRb.linearVelocity = shootDirection * 25f;
            
            // Убедимся, что пуля не сталкивается с дроном
            Physics.IgnoreCollision(bullet.GetComponent<Collider>(), GetComponent<Collider>());
            
            BulletBehaviour bulletBehaviour = bullet.GetComponent<BulletBehaviour>();
            if (bulletBehaviour != null)
            {
                bulletBehaviour.targetTag = "Ship";
                Debug.Log($"Bullet targetTag set to: {bulletBehaviour.targetTag}");
            }
            else
            {
                Debug.LogWarning($"Drone {gameObject.name}: BulletBehaviour component not found on bullet!");
            }
            
            Debug.Log($"Drone {gameObject.name}: Bullet fired! Direction: {shootDirection}, Speed: {bulletRb.linearVelocity.magnitude}");
            Debug.Log($"Bullet position after spawn: {bullet.transform.position}");
            Debug.Log($"Bullet velocity: {bulletRb.linearVelocity}");
        }
        else
        {
            Debug.LogWarning($"Drone {gameObject.name}: Rigidbody component not found on bullet!");
        }
        
        Debug.Log($"=== END SHOOT ===");
    }
    
    bool HasLineOfSight()
    {
        if (shipTransform == null) 
        {
            Debug.LogWarning("Drone: Cannot check line of sight - shipTransform is null");
            return false;
        }
        
        RaycastHit hit;
        Vector3 direction = (shipTransform.position - transform.position).normalized;
        float distance = Vector3.Distance(transform.position, shipTransform.position);
        
        Debug.Log($"Drone: Checking line of sight - Distance: {distance}, Direction: {direction}");
        
        bool result = !Physics.Raycast(transform.position, direction, out hit, distance, obstacleLayers);
        
        if (!result && hit.collider != null)
        {
            bool hitShip = ((1 << hit.collider.gameObject.layer) & shipLayer.value) != 0;
            Debug.Log($"Drone: Raycast hit {hit.collider.gameObject.name} on layer {LayerMask.LayerToName(hit.collider.gameObject.layer)}, hitShip: {hitShip}");
            
            if (hitShip)
            {
                result = true;
                Debug.Log("Drone: Hit ship directly, line of sight is clear");
            }
        }
        
        Debug.Log($"Drone: Line of sight result: {result}");
        return result;
    }
    
    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        Debug.Log($"Drone {gameObject.name} took {damage} damage, health: {currentHealth}/{maxHealth}");
        
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    
    void Die()
    {
        Debug.Log($"Drone {gameObject.name} destroyed");
        ResourceManager.Instance.AddResource(resourceDrop);
        
        if (deathEffect != null)
        {
            Instantiate(deathEffect, transform.position, Quaternion.identity);
        }
        
        OnDestroyed?.Invoke(gameObject);
        Destroy(gameObject);
    }
    
    // Метод для воздействия гравитационной пушки
    public void ApplyGravityEffect(Vector3 force, float duration)
    {
        externalForce = force;
        gravityEffectTimer = duration;
        currentState = DroneState.GravityAffected;
        
        // Применяем силу сразу (уменьшена)
        rb.AddForce(force * 0.5f, ForceMode.Impulse); // Уменьшил силу вдвое
        
        Debug.Log($"Drone {gameObject.name} affected by gravity gun for {duration} seconds with force {force}");
    }
    
    void OnDrawGizmosSelected()
    {
        Gizmos.color = currentState == DroneState.Approaching ? Color.blue : 
                      currentState == DroneState.Orbiting ? Color.yellow : 
                      currentState == DroneState.GravityAffected ? Color.red : Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 2f);
        
        // Отрисовка точки огня
        if (firePoint != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(firePoint.position, 0.5f);
        }
        
        // В состоянии восстановления рисуем целевую высоту
        if (currentState == DroneState.Recovering && shipTransform != null)
        {
            Gizmos.color = Color.green;
            Vector3 targetPos = new Vector3(transform.position.x, shipTransform.position.y + targetHeightOffset, transform.position.z);
            Gizmos.DrawLine(transform.position, targetPos);
            Gizmos.DrawWireSphere(targetPos, 1f);
        }
        
        if (currentPath != null && currentPath.Count > 0)
        {
            Gizmos.color = Color.gray;
            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                if (i < currentPath.Count - 1)
                {
                    Gizmos.DrawLine(currentPath[i], currentPath[i + 1]);
                }
            }
            
            // Отмечаем текущую точку пути
            if (currentWaypointIndex < currentPath.Count)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(currentPath[currentWaypointIndex], 1f);
            }
        }
        
        if (shipTransform != null && currentState == DroneState.Orbiting)
        {
            Gizmos.color = Color.cyan;
            Vector3 lastPoint = shipTransform.position + new Vector3(orbitRadius, orbitHeightOffset, 0);
            
            for (int i = 1; i <= 32; i++)
            {
                float angle = (i / 32f) * Mathf.PI * 2;
                Vector3 point = shipTransform.position + new Vector3(
                    Mathf.Cos(angle) * orbitRadius,
                    orbitHeightOffset,
                    Mathf.Sin(angle) * orbitRadius
                );
                Gizmos.DrawLine(lastPoint, point);
                lastPoint = point;
            }
        }
        
        if (shipTransform != null)
        {
            Gizmos.color = hasLineOfSight ? Color.green : Color.red;
            Gizmos.DrawLine(transform.position, shipTransform.position);
        }
    }
}