using UnityEngine;
using System.Collections.Generic;

public class MeteoriteSpawner : MonoBehaviour
{
    [Header("Chunk Settings")]
    public float chunkSize = 100f;
    public int renderDistance = 3;
    public float chunkUpdateInterval = 1f; // Интервал обновления чанков
    
    [Header("Spawn Settings")]
    public GameObject meteoritePrefab;
    public int meteoritesPerChunk = 15;
    public float spawnRadius = 60f;
    public float safeDistanceFromShip = 25f;
    public float spawnHeightVariance = 10f;
    
    [Header("Physics Settings")]
    public float minMeteoriteMass = 2f;
    public float maxMeteoriteMass = 8f;
    public float maxInitialSpeed = 3f;
    
    [Header("Pooling")]
    public int initialPoolSize = 50;
    
    [Header("Smooth Transition")]
    public float transitionBuffer = 20f; // Буферная зона для плавного перехода между чанками
    
    private Dictionary<Vector2Int, List<GameObject>> activeChunks = new Dictionary<Vector2Int, List<GameObject>>();
    private Queue<GameObject> meteoritePool = new Queue<GameObject>();
    private Transform shipTransform;
    private Vector2Int currentShipChunk;
    private float nextChunkUpdate = 0f;
    
    void Start()
    {
        shipTransform = GameObject.FindGameObjectWithTag("Ship")?.transform;
        if (shipTransform == null)
        {
            Debug.LogError("Ship not found!");
            return;
        }
        
        InitializePool();
        currentShipChunk = GetChunkPosition(shipTransform.position);
        GenerateInitialChunks();
    }
    
    void Update()
    {
        if (shipTransform == null) return;
        
        // Обновляем чанки с интервалом, а не каждый кадр
        if (Time.time >= nextChunkUpdate)
        {
            Vector2Int newShipChunk = GetChunkPosition(shipTransform.position);
            
            if (newShipChunk != currentShipChunk)
            {
                UpdateChunks(newShipChunk);
                currentShipChunk = newShipChunk;
            }
            
            nextChunkUpdate = Time.time + chunkUpdateInterval;
        }
    }
    
    void InitializePool()
    {
        for (int i = 0; i < initialPoolSize; i++)
        {
            GameObject meteorite = Instantiate(meteoritePrefab);
            meteorite.SetActive(false);
            meteoritePool.Enqueue(meteorite);
        }
    }
    
    GameObject GetMeteoriteFromPool()
    {
        if (meteoritePool.Count > 0)
        {
            return meteoritePool.Dequeue();
        }
        else
        {
            GameObject meteorite = Instantiate(meteoritePrefab);
            meteorite.SetActive(false);
            return meteorite;
        }
    }
    
    void ReturnMeteoriteToPool(GameObject meteorite)
    {
        // Проверяем, не уничтожен ли уже объект
        if (meteorite == null) return;
        
        // Сбрасываем состояние метеорита
        Meteorite meteoriteScript = meteorite.GetComponent<Meteorite>();
        if (meteoriteScript != null)
        {
            meteoriteScript.ResetMeteorite();
        }
        
        meteorite.SetActive(false);
        meteoritePool.Enqueue(meteorite);
    }
    
    Vector2Int GetChunkPosition(Vector3 position)
    {
        return new Vector2Int(
            Mathf.FloorToInt(position.x / chunkSize),
            Mathf.FloorToInt(position.z / chunkSize)
        );
    }
    
    void GenerateInitialChunks()
    {
        for (int x = -renderDistance; x <= renderDistance; x++)
        {
            for (int z = -renderDistance; z <= renderDistance; z++)
            {
                Vector2Int chunkPos = new Vector2Int(
                    currentShipChunk.x + x,
                    currentShipChunk.y + z
                );
                GenerateChunk(chunkPos);
            }
        }
    }
    
    void UpdateChunks(Vector2Int newShipChunk)
    {
        List<Vector2Int> chunksToGenerate = new List<Vector2Int>();
        List<Vector2Int> chunksToRemove = new List<Vector2Int>();
        
        // Определяем чанки для генерации
        for (int x = -renderDistance; x <= renderDistance; x++)
        {
            for (int z = -renderDistance; z <= renderDistance; z++)
            {
                Vector2Int chunkPos = new Vector2Int(newShipChunk.x + x, newShipChunk.y + z);
                if (!activeChunks.ContainsKey(chunkPos))
                {
                    chunksToGenerate.Add(chunkPos);
                }
            }
        }
        
        // Определяем чанки для удаления с буфером
        foreach (Vector2Int chunkPos in activeChunks.Keys)
        {
            float distance = Mathf.Abs(chunkPos.x - newShipChunk.x) + Mathf.Abs(chunkPos.y - newShipChunk.y);
            if (distance > renderDistance * 1.5f + transitionBuffer)
            {
                // Проверяем, есть ли активные метеориты в чанке
                if (IsChunkSafeToRemove(chunkPos))
                {
                    chunksToRemove.Add(chunkPos);
                }
            }
        }
        
        // Генерируем новые чанки
        foreach (Vector2Int chunkPos in chunksToGenerate)
        {
            GenerateChunk(chunkPos);
        }
        
        // Удаляем старые чанки
        foreach (Vector2Int chunkPos in chunksToRemove)
        {
            RemoveChunk(chunkPos);
        }
    }
    
    bool IsChunkSafeToRemove(Vector2Int chunkPos)
    {
        if (!activeChunks.TryGetValue(chunkPos, out List<GameObject> chunkMeteorites))
            return true;
        
        // Проверяем, все ли метеориты в чанке неактивны или далеко от корабля
        foreach (GameObject meteorite in chunkMeteorites)
        {
            if (meteorite != null && meteorite.activeInHierarchy)
            {
                float distanceToShip = Vector3.Distance(meteorite.transform.position, shipTransform.position);
                // Если метеорит активен и близко к кораблю, не удаляем чанк
                if (distanceToShip < renderDistance * chunkSize)
                {
                    return false;
                }
            }
        }
        
        return true;
    }
    
    void GenerateChunk(Vector2Int chunkPos)
    {
        List<GameObject> chunkMeteorites = new List<GameObject>();
        
        for (int i = 0; i < meteoritesPerChunk; i++)
        {
            Vector3 position = GetRandomPositionInChunk(chunkPos);
            GameObject meteorite = GetMeteoriteFromPool();
            
            if (meteorite == null) continue;
            
            meteorite.transform.position = position;
            meteorite.transform.localScale = Vector3.one * Random.Range(2f, 8f);
            meteorite.transform.rotation = Random.rotation;
            
            // Настраиваем Rigidbody
            Rigidbody rb = meteorite.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // Важно: включаем интерполяцию для плавного движения
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                
                // Устанавливаем массу в заданных пределах
                rb.mass = Random.Range(minMeteoriteMass, maxMeteoriteMass);
                
                // Устанавливаем случайную скорость
                rb.angularVelocity = Random.insideUnitSphere * 0.2f;
                rb.linearVelocity = Random.insideUnitSphere * maxInitialSpeed;
                
                // Сбрасываем силы
                rb.ResetInertiaTensor();
                rb.ResetCenterOfMass();
            }
            else
            {
                Debug.LogError($"Meteorite has no Rigidbody component!");
            }
            
            meteorite.SetActive(true);
            chunkMeteorites.Add(meteorite);
        }
        
        activeChunks[chunkPos] = chunkMeteorites;
    }
    
    void RemoveChunk(Vector2Int chunkPos)
    {
        if (activeChunks.TryGetValue(chunkPos, out List<GameObject> chunkMeteorites))
        {
            foreach (GameObject meteorite in chunkMeteorites)
            {
                if (meteorite != null)
                {
                    ReturnMeteoriteToPool(meteorite);
                }
            }
            activeChunks.Remove(chunkPos);
        }
    }
    
    Vector3 GetRandomPositionInChunk(Vector2Int chunkPos)
    {
        float x = chunkPos.x * chunkSize + Random.Range(0f, chunkSize);
        float z = chunkPos.y * chunkSize + Random.Range(0f, chunkSize);
        float y = Random.Range(-spawnHeightVariance, spawnHeightVariance);
        
        return new Vector3(x, y, z);
    }
    
    void OnDrawGizmos()
    {
        if (shipTransform != null)
        {
            Vector2Int shipChunk = GetChunkPosition(shipTransform.position);
            
            // Рисуем активные чанки
            Gizmos.color = Color.green;
            for (int x = -renderDistance; x <= renderDistance; x++)
            {
                for (int z = -renderDistance; z <= renderDistance; z++)
                {
                    Vector2Int chunkPos = new Vector2Int(shipChunk.x + x, shipChunk.y + z);
                    Vector3 center = new Vector3(chunkPos.x * chunkSize + chunkSize/2, 0, chunkPos.y * chunkSize + chunkSize/2);
                    Gizmos.DrawWireCube(center, new Vector3(chunkSize, 1, chunkSize));
                }
            }
            
            // Рисуем буферную зону
            Gizmos.color = Color.yellow;
            for (int x = -renderDistance - 1; x <= renderDistance + 1; x++)
            {
                for (int z = -renderDistance - 1; z <= renderDistance + 1; z++)
                {
                    Vector2Int chunkPos = new Vector2Int(shipChunk.x + x, shipChunk.y + z);
                    if (Mathf.Abs(x) > renderDistance || Mathf.Abs(z) > renderDistance)
                    {
                        Vector3 center = new Vector3(chunkPos.x * chunkSize + chunkSize/2, 0, chunkPos.y * chunkSize + chunkSize/2);
                        Gizmos.DrawWireCube(center, new Vector3(chunkSize, 1, chunkSize));
                    }
                }
            }
            
            // Текущий чанк корабля
            Gizmos.color = Color.red;
            Vector3 currentCenter = new Vector3(shipChunk.x * chunkSize + chunkSize/2, 0, shipChunk.y * chunkSize + chunkSize/2);
            Gizmos.DrawWireCube(currentCenter, new Vector3(chunkSize, 2, chunkSize));
        }
    }
}