using UnityEngine;
using System.Collections.Generic;

public class Node : MonoBehaviour
{
    [Header("Node Settings")]
    public float radius = 15f;
    public bool isWalkable = true;
    public float updateInterval = 1f;
    
    [Header("Connections")]
    public List<Node> connectedNodes = new List<Node>();
    
    private float nextUpdate;
    
    void Start()
    {
        nextUpdate = Time.time;
        AutoConnectNearbyNodes();
    }
    
    void Update()
    {
        if (Time.time >= nextUpdate)
        {
            CheckWalkable();
            UpdateConnections();
            nextUpdate = Time.time + updateInterval;
        }
    }
    
    void CheckWalkable()
    {
        // Проверяем только метеориты
        Collider[] obstacles = Physics.OverlapSphere(transform.position, radius);
        isWalkable = true;
        
        foreach (Collider obstacle in obstacles)
        {
            if (obstacle.CompareTag("Meteorite"))
            {
                isWalkable = false;
                break;
            }
        }
    }
    
    void AutoConnectNearbyNodes()
    {
        // Находим все узлы в радиусе связи
        Collider[] nodeColliders = Physics.OverlapSphere(transform.position, radius * 2f);
        
        foreach (Collider col in nodeColliders)
        {
            Node otherNode = col.GetComponent<Node>();
            if (otherNode != null && otherNode != this && !connectedNodes.Contains(otherNode))
            {
                connectedNodes.Add(otherNode);
                otherNode.connectedNodes.Add(this);
            }
        }
    }
    
    void UpdateConnections()
    {
        // Удаляем недоступные соединения
        for (int i = connectedNodes.Count - 1; i >= 0; i--)
        {
            if (connectedNodes[i] == null || !HasDirectPath(connectedNodes[i]))
            {
                connectedNodes.RemoveAt(i);
            }
        }
        
        // Добавляем новые соединения
        AutoConnectNearbyNodes();
    }
    
    bool HasDirectPath(Node targetNode)
    {
        Vector3 direction = targetNode.transform.position - transform.position;
        float distance = direction.magnitude;
        
        RaycastHit hit;
        return !Physics.SphereCast(transform.position, radius * 0.3f, direction.normalized, out hit, distance);
    }
    
    public List<Node> GetReachableNeighbors()
    {
        List<Node> neighbors = new List<Node>();
        
        foreach (Node node in connectedNodes)
        {
            if (node != null && node.isWalkable && HasDirectPath(node))
            {
                neighbors.Add(node);
            }
        }
        
        return neighbors;
    }
    
    void OnDrawGizmos()
    {
        Gizmos.color = isWalkable ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
        
        Gizmos.color = Color.blue;
        foreach (Node node in connectedNodes)
        {
            if (node != null)
            {
                Gizmos.DrawLine(transform.position, node.transform.position);
            }
        }
    }
}