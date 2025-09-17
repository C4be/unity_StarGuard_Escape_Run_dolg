using UnityEngine;
using System.Collections.Generic;

public class Pathfinder : MonoBehaviour
{
    public static Pathfinder Instance;
    
    private void Awake()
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
    
    public List<Vector3> FindPath(Vector3 startPos, Vector3 targetPos)
    {
        if (DynamicNodeGenerator.Instance == null)
        {
            Debug.LogError("DynamicNodeGenerator not found!");
            return null;
        }
        
        Node startNode = DynamicNodeGenerator.Instance.FindNearestNode(startPos);
        Node targetNode = DynamicNodeGenerator.Instance.FindNearestNode(targetPos);
        
        if (startNode == null || targetNode == null)
        {
            return null;
        }
        
        return FindPath(startNode, targetNode);
    }
    
    public List<Vector3> FindPath(Node startNode, Node targetNode)
    {
        List<Node> openSet = new List<Node>();
        HashSet<Node> closedSet = new HashSet<Node>();
        
        Dictionary<Node, Node> cameFrom = new Dictionary<Node, Node>();
        Dictionary<Node, float> gScore = new Dictionary<Node, float>();
        Dictionary<Node, float> fScore = new Dictionary<Node, float>();
        
        openSet.Add(startNode);
        gScore[startNode] = 0;
        fScore[startNode] = Heuristic(startNode, targetNode);
        
        while (openSet.Count > 0)
        {
            Node current = GetLowestFScoreNode(openSet, fScore);
            
            if (current == targetNode)
            {
                return ReconstructPath(cameFrom, current);
            }
            
            openSet.Remove(current);
            closedSet.Add(current);
            
            List<Node> neighbors = current.GetReachableNeighbors();
            foreach (Node neighbor in neighbors)
            {
                if (closedSet.Contains(neighbor))
                    continue;
                
                float tentativeGScore = gScore[current] + GetDistance(current, neighbor);
                
                if (!openSet.Contains(neighbor))
                {
                    openSet.Add(neighbor);
                }
                else if (tentativeGScore >= gScore[neighbor])
                {
                    continue;
                }
                
                cameFrom[neighbor] = current;
                gScore[neighbor] = tentativeGScore;
                fScore[neighbor] = gScore[neighbor] + Heuristic(neighbor, targetNode);
            }
        }
        
        return null;
    }
    
    private float Heuristic(Node a, Node b)
    {
        return Vector3.Distance(a.transform.position, b.transform.position);
    }
    
    private float GetDistance(Node a, Node b)
    {
        return Vector3.Distance(a.transform.position, b.transform.position);
    }
    
    private Node GetLowestFScoreNode(List<Node> openSet, Dictionary<Node, float> fScore)
    {
        Node lowest = openSet[0];
        float lowestScore = fScore.ContainsKey(lowest) ? fScore[lowest] : float.MaxValue;
        
        for (int i = 1; i < openSet.Count; i++)
        {
            Node node = openSet[i];
            float score = fScore.ContainsKey(node) ? fScore[node] : float.MaxValue;
            if (score < lowestScore)
            {
                lowest = node;
                lowestScore = score;
            }
        }
        
        return lowest;
    }
    
    private List<Vector3> ReconstructPath(Dictionary<Node, Node> cameFrom, Node current)
    {
        List<Vector3> path = new List<Vector3>();
        path.Add(current.transform.position);
        
        while (cameFrom.ContainsKey(current))
        {
            current = cameFrom[current];
            path.Insert(0, current.transform.position);
        }
        
        return path;
    }
}