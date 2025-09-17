using UnityEngine;
using System.Collections.Generic;

public class DynamicNodeGenerator : MonoBehaviour
{
    public static DynamicNodeGenerator Instance;
    
    [Header("Generation Settings")]
    public float nodeSpacing = 30f;
    public float generationRadius = 100f;
    public float updateInterval = 2f;
    public GameObject nodePrefab;
    
    [Header("References")]
    public Transform shipTransform;
    
    private List<Node> allNodes = new List<Node>();
    private float nextUpdate;
    private Vector3 lastShipPosition;
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    void Start()
    {
        nextUpdate = Time.time;
        lastShipPosition = shipTransform.position;
        GenerateInitialNodes();
    }
    
    void Update()
    {
        if (Time.time >= nextUpdate)
        {
            UpdateNodeNetwork();
            nextUpdate = Time.time + updateInterval;
        }
    }
    
    void GenerateInitialNodes()
    {
        // Генерируем узлы вокруг начальной позиции корабля
        for (float x = -generationRadius; x <= generationRadius; x += nodeSpacing)
        {
            for (float z = -generationRadius; z <= generationRadius; z += nodeSpacing)
            {
                Vector3 position = new Vector3(x, 0, z) + shipTransform.position;
                CreateNode(position);
            }
        }
    }
    
    void UpdateNodeNetwork()
    {
        // Проверяем, переместился ли корабль значительно
        if (Vector3.Distance(shipTransform.position, lastShipPosition) > nodeSpacing)
        {
            GenerateNodesInDirection(shipTransform.position - lastShipPosition);
            lastShipPosition = shipTransform.position;
        }
        
        // Удаляем узлы, которые слишком далеко от корабля
        RemoveDistantNodes();
    }
    
    void GenerateNodesInDirection(Vector3 direction)
    {
        direction = direction.normalized;
        
        // Генерируем новые узлы в направлении движения корабля
        for (int i = 0; i < 5; i++)
        {
            Vector3 basePos = shipTransform.position + direction * generationRadius;
            
            for (float x = -nodeSpacing; x <= nodeSpacing; x += nodeSpacing)
            {
                for (float z = -nodeSpacing; z <= nodeSpacing; z += nodeSpacing)
                {
                    Vector3 offset = new Vector3(x, 0, z);
                    Vector3 position = basePos + offset;
                    
                    // Проверяем, нет ли уже узла рядом
                    if (!HasNodeNearby(position, nodeSpacing * 0.5f))
                    {
                        CreateNode(position);
                    }
                }
            }
        }
    }
    
    void CreateNode(Vector3 position)
    {
        GameObject nodeObj = Instantiate(nodePrefab, position, Quaternion.identity, transform);
        Node node = nodeObj.GetComponent<Node>();
        allNodes.Add(node);
    }
    
    bool HasNodeNearby(Vector3 position, float radius)
    {
        foreach (Node node in allNodes)
        {
            if (node != null && Vector3.Distance(node.transform.position, position) < radius)
            {
                return true;
            }
        }
        return false;
    }
    
    void RemoveDistantNodes()
    {
        float maxDistance = generationRadius * 1.5f;
        
        for (int i = allNodes.Count - 1; i >= 0; i--)
        {
            if (allNodes[i] == null || 
                Vector3.Distance(allNodes[i].transform.position, shipTransform.position) > maxDistance)
            {
                Destroy(allNodes[i].gameObject);
                allNodes.RemoveAt(i);
            }
        }
    }
    
    public List<Node> GetAllNodes()
    {
        return allNodes;
    }
    
    public Node FindNearestNode(Vector3 position)
    {
        Node nearest = null;
        float minDistance = float.MaxValue;
        
        foreach (Node node in allNodes)
        {
            if (node != null && node.isWalkable)
            {
                float distance = Vector3.Distance(position, node.transform.position);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    nearest = node;
                }
            }
        }
        
        return nearest;
    }
    
    void OnDrawGizmos()
    {
        if (shipTransform != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(shipTransform.position, generationRadius);
        }
    }
}