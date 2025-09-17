using UnityEngine;

public class BulletBehaviour : MonoBehaviour
{
    public float damage = 10f;
    public float lifetime = 2f;
    public string targetTag = "Untagged"; // Значение по умолчанию

    void Start()
    {
        if (string.IsNullOrEmpty(targetTag))
        {
            Debug.LogWarning("Bullet targetTag is null or empty, defaulting to 'Untagged'");
            targetTag = "Untagged";
        }
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        Debug.Log($"Bullet hit {collision.gameObject.name} with targetTag: {targetTag}");
        if (collision.gameObject.CompareTag("Meteorite"))
        {
            Meteorite meteorite = collision.gameObject.GetComponent<Meteorite>();
            if (meteorite != null)
            {
                meteorite.TakeDamage(damage);
                Debug.Log($"Bullet hit {collision.gameObject.name}, dealt {damage} damage (Meteorite)");
            }
            else
            {
                Debug.LogError($"No Meteorite component found on {collision.gameObject.name}");
            }
            Destroy(gameObject);
        }
        else if (!string.IsNullOrEmpty(targetTag) && collision.gameObject.CompareTag(targetTag))
        {
            if (targetTag == "Ship")
            {
                ShipController shipController = collision.gameObject.GetComponent<ShipController>();
                if (shipController != null)
                {
                    shipController.TakeDamage(damage);
                    Debug.Log($"Bullet hit {collision.gameObject.name}, dealt {damage} damage (Ship)");
                }
                else
                {
                    Debug.LogError($"No ShipController found on {collision.gameObject.name}");
                }
            }
            else if (targetTag == "Drone")
            {
                DroneBehaviour droneBehaviour = collision.gameObject.GetComponent<DroneBehaviour>();
                if (droneBehaviour != null)
                {
                    droneBehaviour.TakeDamage(damage);
                    Debug.Log($"Bullet hit {collision.gameObject.name}, dealt {damage} damage (Drone)");
                }
                else
                {
                    Debug.LogError($"No DroneBehaviour found on {collision.gameObject.name}");
                }
            }
            else
            {
                Debug.LogWarning($"Unknown targetTag: {targetTag}, no damage applied");
            }
            Destroy(gameObject);
        }
        else
        {
            Debug.Log($"Tag mismatch or empty: {targetTag}, hit object tag: {collision.gameObject.tag}");
            Destroy(gameObject);
        }
    }
}