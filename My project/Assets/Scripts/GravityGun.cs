using UnityEngine;
using System.Linq;

public class GravityGun : MonoBehaviour
{
    [Header("Gravity Gun Settings")]
    public Transform gravityPoint; // Точка фокуса (дочерний объект корабля)
    public Camera shipCamera; // Камера корабля для Raycast
    public float attractionRadius = 10f; // Радиус притяжения
    public float attractionForce = 500f; // Сила притяжения
    public float attractionInterval = 0.1f; // Интервал обновления силы и урона
    public LayerMask attractableLayers; // Слои для метеоритов и врагов

    [Header("Damage Settings")]
    public float maxDamage = 100f; // Урон для метеоритов
    public float droneMaxDamage = 20f; // Урон для дронов (отдельный параметр)
    
    [Header("Meteorite Effect Settings")]
    public float meteoriteForceMultiplier = 5f; // Множитель силы для метеоритов
    
    [Header("Drone Effect Settings")]
    public float droneEffectDuration = 2f; // Длительность воздействия на дронов
    public float droneEffectMultiplier = 1.5f; // Множитель силы для дронов

    private float nextAttractionTime = 0f;

    void Update()
    {
        if (Input.GetMouseButton(1)) // Правая кнопка мыши
        {
            Debug.Log("Gravity Gun activated");
            AttractObjects();
        }
    }

    void AttractObjects()
    {
        if (Time.time >= nextAttractionTime)
        {
            // Определяем точку фокуса через Raycast от камеры
            Ray ray = shipCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                gravityPoint.position = hit.point;
                Debug.Log($"Raycast hit at: {hit.point}");
            }
            else
            {
                gravityPoint.position = ray.origin + ray.direction * 20f;
                Debug.Log($"No Raycast hit, gravity point set to: {gravityPoint.position}");
            }

            // Притягиваем объекты в радиусе и наносим урон
            Collider[] colliders = Physics.OverlapSphere(gravityPoint.position, attractionRadius, attractableLayers);
            Debug.Log($"Found {colliders.Length} colliders in radius, LayerMask: {attractableLayers.value}");
            
            foreach (Collider collider in colliders)
            {
                Rigidbody rb = collider.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Vector3 direction = gravityPoint.position - collider.transform.position;
                    float distance = direction.magnitude;
                    
                    // Проверяем наличие компонента Meteorite
                    Meteorite meteorite = collider.GetComponent<Meteorite>();
                    if (meteorite != null)
                    {
                        // Рассчитываем урон для метеоритов
                        float damage = maxDamage * (1 - (distance / attractionRadius));
                        
                        // Применяем специальный эффект для метеоритов
                        Vector3 meteoriteForce = direction.normalized * attractionForce * meteoriteForceMultiplier;
                        meteorite.ApplyGravityEffect(meteoriteForce);
                        
                        // Наносим урон только если он больше 0
                        if (damage > 0)
                        {
                            meteorite.TakeDamage(damage);
                            Debug.Log($"Applied meteorite damage: {damage} to {collider.gameObject.name}");
                        }
                        
                        Debug.Log($"Applied enhanced gravity effect to meteorite {collider.gameObject.name}");
                    }
                    else
                    {
                        // Проверяем наличие компонента DroneBehaviour
                        DroneBehaviour drone = collider.GetComponent<DroneBehaviour>();
                        if (drone != null)
                        {
                            // Рассчитываем урон для дронов (отдельный параметр)
                            float droneDamage = droneMaxDamage * (1 - (distance / attractionRadius));
                            
                            // Применяем силу воздействия на дронов
                            Vector3 droneForce = direction.normalized * attractionForce * droneEffectMultiplier;
                            drone.ApplyGravityEffect(droneForce, droneEffectDuration);
                            
                            // Наносим урон только если он больше 0
                            if (droneDamage > 0)
                            {
                                drone.TakeDamage(droneDamage);
                                Debug.Log($"Applied drone damage: {droneDamage} to {collider.gameObject.name}");
                            }
                            
                            Debug.Log($"Applied gravity effect to {collider.gameObject.name} (Drone) with force: {droneForce}");
                        }
                        else
                        {
                            // Для других объектов
                            float damage = maxDamage * (1 - (distance / attractionRadius));
                            if (damage > 0)
                            {
                                rb.AddForce(direction.normalized * attractionForce * Time.fixedDeltaTime, ForceMode.Force);
                                Debug.Log($"Applied generic damage: {damage} to {collider.gameObject.name}");
                            }
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"Object {collider.gameObject.name} has no Rigidbody");
                }
            }

            nextAttractionTime = Time.time + attractionInterval;
        }
    }
}