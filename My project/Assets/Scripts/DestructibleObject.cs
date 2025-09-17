using UnityEngine;

public class DestructibleObject : MonoBehaviour
{
    [Header("Destructible Settings")]
    public float health = 50f; // Здоровье объекта
    public GameObject destructionEffect; // эфект разрушения

    public void TakeDamage(float damage)
    {
        health -= damage;
        if (health <= 0)
        {
            Destroy(gameObject);
            if (destructionEffect != null)
            {
                Instantiate(destructionEffect, transform.position, Quaternion.identity);
            }
            Debug.Log($"Destructible object {gameObject.name} destroyed");
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude > 5f) // Если скорость столкновения большая
        {
            TakeDamage(collision.relativeVelocity.magnitude * 10f); // Урон на основе скорости
            Debug.Log($"Destructible object {gameObject.name} collided with {collision.gameObject.name}");
        }
    }
}