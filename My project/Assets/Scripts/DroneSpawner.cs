using UnityEngine;
using System.Collections.Generic;

public class DroneSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    public GameObject dronePrefab;
    public int dronesPerWave = 3;
    public float spawnRadius = 60f;
    public float safeDistanceFromShip = 25f;
    public float spawnHeightVariance = 10f;
    
    [Header("Progression Settings")]
    public Transform startPoint;
    public Transform endPoint;
    public float[] spawnProgressPoints = { 0.2f, 0.4f, 0.6f, 0.8f };
    
    [Header("Wave Configuration")]
    public float waveDelay = 1f;
    public float droneSpawnInterval = 0.5f;
    
    private List<GameObject> activeDrones = new List<GameObject>();
    private bool[] spawnPointTriggered;
    private Transform shipTransform;
    private bool isSpawningWave = false;
    
    void Start()
    {
        shipTransform = GameObject.FindGameObjectWithTag("Ship")?.transform;
        spawnPointTriggered = new bool[spawnProgressPoints.Length];
        
        if (shipTransform == null)
        {
            Debug.LogError("Ship not found!");
            return;
        }
    }
    
    void Update()
    {
        if (shipTransform == null || isSpawningWave) return;
        
        float progress = CalculateProgress();
        
        for (int i = 0; i < spawnProgressPoints.Length; i++)
        {
            if (!spawnPointTriggered[i] && progress >= spawnProgressPoints[i])
            {
                StartCoroutine(SpawnWaveRoutine(i));
                spawnPointTriggered[i] = true;
            }
        }
    }
    
    System.Collections.IEnumerator SpawnWaveRoutine(int waveIndex)
    {
        isSpawningWave = true;
        Debug.Log($"Starting drone wave {waveIndex + 1} spawn");
        
        for (int i = 0; i < dronesPerWave; i++)
        {
            Vector3 spawnPosition = FindOptimalSpawnPosition();
            
            if (spawnPosition != Vector3.zero)
            {
                GameObject drone = Instantiate(dronePrefab, spawnPosition, Quaternion.identity);
                drone.tag = "Drone";
                
                DroneBehaviour droneBehaviour = drone.GetComponent<DroneBehaviour>();
                if (droneBehaviour != null)
                {
                    droneBehaviour.OnDestroyed += OnDroneDestroyed;
                }
                
                Rigidbody droneRb = drone.GetComponent<Rigidbody>();
                if (droneRb != null)
                {
                    droneRb.interpolation = RigidbodyInterpolation.Interpolate;
                    droneRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    droneRb.linearDamping = 0.1f;
                    droneRb.angularDamping = 0.5f;
                }
                
                activeDrones.Add(drone);
                Debug.Log($"Drone {i + 1}/{dronesPerWave} spawned at wave {waveIndex + 1}");
            }
            
            yield return new WaitForSeconds(droneSpawnInterval);
        }
        
        isSpawningWave = false;
        Debug.Log($"Wave {waveIndex + 1} spawn completed");
    }
    
    float CalculateProgress()
    {
        if (startPoint == null || endPoint == null) return 0f;
        
        float totalDistance = Vector3.Distance(startPoint.position, endPoint.position);
        float currentDistance = Vector3.Distance(startPoint.position, shipTransform.position);
        
        return Mathf.Clamp01(currentDistance / totalDistance);
    }
    
    Vector3 FindOptimalSpawnPosition()
    {
        Vector3 bestPosition = Vector3.zero;
        float bestScore = float.MinValue;
        
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector3 randomDirection = Random.onUnitSphere;
            randomDirection.y = 0;
            randomDirection.Normalize();
            
            Vector3 spawnPosition = shipTransform.position + randomDirection * spawnRadius;
            spawnPosition.y += Random.Range(-spawnHeightVariance, spawnHeightVariance);
            
            float score = EvaluateSpawnPosition(spawnPosition);
            
            if (score > bestScore)
            {
                bestScore = score;
                bestPosition = spawnPosition;
            }
        }
        
        return bestPosition;
    }
    
    float EvaluateSpawnPosition(Vector3 position)
    {
        float score = 0f;
        
        float distanceToShip = Vector3.Distance(position, shipTransform.position);
        if (distanceToShip < safeDistanceFromShip)
            return float.MinValue;
        
        if (distanceToShip > spawnRadius * 0.7f)
            score += 10f;
        
        Collider[] meteors = Physics.OverlapSphere(position, 8f);
        bool hasMeteorite = false;
        foreach (Collider meteor in meteors)
        {
            if (meteor.CompareTag("Meteorite"))
            {
                hasMeteorite = true;
                break;
            }
        }
        if (!hasMeteorite)
            score += 20f;
        
        if (!HasDronesNearby(position, 12f))
            score += 15f;
        
        return score;
    }
    
    bool HasDronesNearby(Vector3 position, float radius)
    {
        foreach (GameObject drone in activeDrones)
        {
            if (drone != null && Vector3.Distance(position, drone.transform.position) < radius)
            {
                return true;
            }
        }
        return false;
    }
    
    void OnDroneDestroyed(GameObject drone)
    {
        activeDrones.Remove(drone);
        Debug.Log($"Drone destroyed. Active drones: {activeDrones.Count}");
    }
    
    void OnDrawGizmos()
    {
        if (startPoint != null && endPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(startPoint.position, endPoint.position);
            
            Gizmos.color = Color.red;
            for (int i = 0; i < spawnProgressPoints.Length; i++)
            {
                Vector3 spawnPoint = Vector3.Lerp(startPoint.position, endPoint.position, spawnProgressPoints[i]);
                Gizmos.DrawWireSphere(spawnPoint, 5f);
            }
        }
        
        if (shipTransform != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(shipTransform.position, spawnRadius);
        }
    }
}