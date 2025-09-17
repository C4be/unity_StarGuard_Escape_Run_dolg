using UnityEngine;

public class CapsuleHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    private float currentHealth;

    [Header("Visuals")]
    public Color burningColor = Color.red;
    public Color cooledColor = Color.blue;
    private Renderer capsuleRenderer;

    [Header("Effects")]
    public ParticleSystem fireEffect; // поле для Partical System

    [HideInInspector] public bool isBurning = false;

    void Start()
    {
        currentHealth = maxHealth / 2;
        capsuleRenderer = GetComponent<Renderer>();

        if (capsuleRenderer != null)
        {
            capsuleRenderer.material = new Material(capsuleRenderer.material);
            capsuleRenderer.material.color = cooledColor; // начальный цвет оставляем синим
        }

        if (fireEffect != null)
            fireEffect.Stop(); // убираем горение при запуске игры
    }

    public void TakeDamage(float damage)
    {
        if (!isBurning) return;

        currentHealth -= damage;
        if (currentHealth < 0) currentHealth = 0;

        Debug.Log($"Capsule {gameObject.name} health: {currentHealth}/{maxHealth}");
    }

    public void StartBurning()
    {
        if (isBurning) return; // уже горит

        isBurning = true;
        if (capsuleRenderer != null)
            capsuleRenderer.material.color = burningColor;

        if (fireEffect != null)
            fireEffect.Play(); // запускаем огонь
    }

    public void Extinguish()
    {
        if (!isBurning) return; // уже потушена

        isBurning = false;
        if (capsuleRenderer != null)
            capsuleRenderer.material.color = cooledColor;

        if (fireEffect != null)
            fireEffect.Stop(); // выключаем огонь
    }

    public float GetHealthPercentage()
    {
        return currentHealth / maxHealth;
    }

    public void StopBurning()
    {
        // заглушка для обратной совместимости
        Extinguish();
    }
}
