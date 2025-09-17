using UnityEngine;
using UnityEngine.UI;

public class ScreenHealthBar : MonoBehaviour
{
    [Header("Health Source Type")]
    public HealthSourceType healthSourceType = HealthSourceType.Capsule;
    
    [Header("References")]
    public CapsuleHealth capsuleHealth;
    public ShipController shipController;
    
    [Header("Visual Settings")]
    public Color fullHealthColor = Color.green;
    public Color mediumHealthColor = Color.yellow;
    public Color lowHealthColor = Color.red;
    public float mediumHealthThreshold = 0.5f;
    public float lowHealthThreshold = 0.25f;
    
    private Slider healthSlider;
    private Image fillImage;
    private Image backgroundImage;

    void Start()
    {
        healthSlider = GetComponent<Slider>();
        
        // Находим компоненты Image
        Transform fillArea = transform.Find("Fill Area");
        if (fillArea != null)
        {
            Transform fill = fillArea.Find("Fill");
            if (fill != null)
            {
                fillImage = fill.GetComponent<Image>();
            }
        }
        
        Transform backgroundArea = transform.Find("Background");
        if (backgroundArea != null)
        {
            backgroundImage = backgroundArea.GetComponent<Image>();
        }
        
        // Проверяем настройки в зависимости от типа источника
        switch (healthSourceType)
        {
            case HealthSourceType.Capsule:
                if (capsuleHealth == null)
                {
                    Debug.LogError($"CapsuleHealth не назначен для {gameObject.name}!");
                }
                break;
                
            case HealthSourceType.Ship:
                if (shipController == null)
                {
                    Debug.LogError($"ShipController не назначен для {gameObject.name}!");
                }
                break;
        }
        
        // Начальная настройка цвета
        UpdateHealthBar(1f);
    }

    void Update()
    {
        if (healthSlider == null) return;
        
        float healthPercentage = 0f;
        
        switch (healthSourceType)
        {
            case HealthSourceType.Capsule:
                if (capsuleHealth != null)
                {
                    healthPercentage = capsuleHealth.GetHealthPercentage();
                    healthSlider.value = healthPercentage;
                }
                break;
                
            case HealthSourceType.Ship:
                if (shipController != null)
                {
                    healthPercentage = shipController.GetCurrentHealth() / shipController.GetMaxHealth();
                    healthSlider.value = healthPercentage;
                }
                break;
        }
        
        // Обновляем цвет в зависимости от здоровья
        UpdateHealthBar(healthPercentage);
    }
    
    void UpdateHealthBar(float healthPercentage)
    {
        if (fillImage == null) return;
        
        // Изменяем цвет в зависимости от уровня здоровья
        if (healthPercentage > mediumHealthThreshold)
        {
            // Высокий уровень здоровья - зеленый
            fillImage.color = Color.Lerp(mediumHealthColor, fullHealthColor, 
                (healthPercentage - mediumHealthThreshold) / (1f - mediumHealthThreshold));
        }
        else if (healthPercentage > lowHealthThreshold)
        {
            // Средний уровень здоровья - желтый
            fillImage.color = Color.Lerp(lowHealthColor, mediumHealthColor, 
                (healthPercentage - lowHealthThreshold) / (mediumHealthThreshold - lowHealthThreshold));
        }
        else
        {
            // Низкий уровень здоровья - красный
            fillImage.color = lowHealthColor;
        }
    }
}

public enum HealthSourceType
{
    Capsule,
    Ship
}