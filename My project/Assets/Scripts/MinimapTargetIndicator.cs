using UnityEngine;
using UnityEngine.UI;

public class MinimapTargetIndicator : MonoBehaviour
{
    [Header("References")]
    public Camera minimapCamera; // Камера мини-карты
    public RawImage minimapRawImage; // UI RawImage мини-карты
    public RectTransform targetIndicator; // UI-индикатор для TargetPoint
    public Transform targetPoint; // Объект TargetPoint

    void Update()
    {
        if (targetPoint != null && minimapCamera != null && minimapRawImage != null && targetIndicator != null)
        {
            // Получаем позицию TargetPoint в пространстве экрана мини-карты
            Vector3 viewportPoint = minimapCamera.WorldToViewportPoint(targetPoint.position);
            Debug.Log($"TargetPoint viewport: {viewportPoint}");

            // Зажимаем координаты в пределах [0, 1]
            float normalizedX = Mathf.Clamp(viewportPoint.x, 0f, 1f);
            float normalizedY = Mathf.Clamp(viewportPoint.y, 0f, 1f);

            // Получаем размеры мини-карты
            RectTransform minimapRect = minimapRawImage.GetComponent<RectTransform>();

            // Вычисляем позицию индикатора
            float uiX = (normalizedX - 0.5f) * minimapRect.sizeDelta.x;
            float uiY = (normalizedY - 0.5f) * minimapRect.sizeDelta.y;

            // Устанавливаем позицию индикатора
            targetIndicator.anchoredPosition = new Vector2(uiX, uiY);
            targetIndicator.gameObject.SetActive(true);

            // Проверяем, зажат ли индикатор на границе
            bool isClamped = viewportPoint.x < 0 || viewportPoint.x > 1 || viewportPoint.y < 0 || viewportPoint.y > 1;
            Debug.Log($"TargetIndicator position: {targetIndicator.anchoredPosition}, Clamped: {isClamped}");
        }
        else
        {
            if (targetIndicator != null)
            {
                targetIndicator.gameObject.SetActive(false);
                Debug.LogWarning("Одна из ссылок (minimapCamera, minimapRawImage, targetIndicator, targetPoint) не назначена!");
            }
        }
    }
}