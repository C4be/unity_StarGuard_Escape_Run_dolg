using UnityEngine;

public class MinimapCameraFollow : MonoBehaviour
{
    public Transform target; // Ссылка на корабль (Ship)

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 newPosition = target.position + Vector3.up * 100; // Камера над кораблём
            transform.position = newPosition;
            Debug.Log($"MinimapCamera position: {newPosition}");
        }
        else
        {
            Debug.LogError("Target для MinimapCamera не назначен!");
        }
    }
}