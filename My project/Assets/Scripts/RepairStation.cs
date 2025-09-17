using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class RepairStation : MonoBehaviour
{
    [Header("Settings")]
    public float repairInterval = 1f; // Интервал восстановления здоровья
    public float repairAmount = 5f; // Урон, восстанавливаемый за интервал
    public float interactionDistance = 5f; // Расстояние для отображения интерфейса

    [Header("References")]
    public TextMeshProUGUI statusText; // Текст "ВКЛ" или "ВЫКЛ"
    public Slider resourceSlider; // Полоска ресурса
    public ShipController shipController; // Ссылка на корабль
    public CapsuleHealth[] capsules; // Ссылки на капсулы

    private bool isActive = false;
    private GameObject drone;
    private float nextRepairTime = 0f;
    private PlayerController player; // Ссылка на игрока
    private bool isPlayerInRange = false; // Флаг нахождения игрока в зоне

    void Start()
    {
        // Проверяем ссылки
        if (statusText == null)
        {
            Debug.LogError("statusText not assigned!");
        }
        if (resourceSlider == null)
        {
            Debug.LogError("resourceSlider not assigned!");
        }
        if (shipController == null)
        {
            Debug.LogError("shipController not assigned!");
        }
        if (capsules == null || capsules.Length == 0)
        {
            Debug.LogError("capsules not assigned!");
        }
        
        // Находим игрока
        player = FindObjectOfType<PlayerController>();
        if (player == null)
        {
            Debug.LogError("Player not found!");
        }
        
        // Изначально скрываем интерфейс
        UpdateUIVisibility(false);
    }

    void Update()
    {
        if (player == null) return;
        
        // Проверка расстояния до игрока
        float distance = Vector3.Distance(transform.position, player.transform.position);
        bool wasInRange = isPlayerInRange;
        isPlayerInRange = distance < interactionDistance;
        
        // Если состояние нахождения игрока в зоне изменилось
        if (wasInRange != isPlayerInRange)
        {
            UpdateUIVisibility(isPlayerInRange);
        }
        
        // Обработка нажатия E только если игрок в зоне
        if (isPlayerInRange && Input.GetKeyDown(KeyCode.E))
        {
            ToggleStation();
        }

        // Работа станции, если она активна
        if (isActive)
        {
            // Уменьшение ресурса
            ResourceManager.Instance.DrainResource(ResourceManager.Instance.resourceDrainRate * Time.deltaTime);
            if (ResourceManager.Instance.currentResource <= 0)
            {
                ToggleStation(); // Отключаем при нулевом ресурсе
            }

            // Восстановление здоровья
            if (Time.time >= nextRepairTime)
            {
                Repair();
                nextRepairTime = Time.time + repairInterval;
            }
        }
    }
    
    void UpdateUIVisibility(bool visible)
    {
        if (statusText != null)
        {
            statusText.gameObject.SetActive(visible);
            statusText.text = isActive ? "Станция починки(ВКЛ): Е" : "Станция починки(ВЫКЛ): Е";
        }
        if (resourceSlider != null)
        {
            resourceSlider.gameObject.SetActive(visible);
            if (visible)
            {
                resourceSlider.value = ResourceManager.Instance.currentResource / ResourceManager.Instance.maxResource;
            }
        }
    }

    void ToggleStation()
    {
        // Дополнительная проверка на случай, если игрок вышел из зоны
        if (!isPlayerInRange) return;
        
        isActive = !isActive;
        
        // Обновляем текст
        if (statusText != null)
        {
            statusText.text = isActive ? "Станция починки(ВКЛ): Е" : "Станция починки(ВЫКЛ): Е";
        }
        
        if (isActive)
        {
            Debug.Log("Repair Station activated");
        }
        else
        {
            Debug.Log("Repair Station deactivated");
        }
    }

    void Repair()
    {
        // Восстановление здоровья корабля
        if (shipController != null)
        {
            shipController.TakeDamage(-repairAmount); // Отрицательный урон для восстановления
            Debug.Log("Ship health restored: " + repairAmount);
        }

        // Восстановление здоровья капсул
        foreach (CapsuleHealth capsule in capsules)
        {
            if (capsule != null)
            {
                capsule.TakeDamage(-repairAmount); // Отрицательный урон для восстановления
                Debug.Log("Capsule health restored: " + repairAmount);
            }
        }
        Debug.Log("Repair performed, health restored");
    }
}