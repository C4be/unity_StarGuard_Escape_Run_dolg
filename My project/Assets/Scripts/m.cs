using UnityEngine;
using UnityEngine.UI;

public class StartMessage : MonoBehaviour
{
    private Text startText; // Ссылка на текстовый компонент

    void Start()
    {
        // Ищем текстовый компонент среди дочерних объектов
        startText = GetComponentInChildren<Text>();
        if (startText != null)
        {
            startText.gameObject.SetActive(true);
            Debug.Log("Начальное сообщение отображено");
        }
        else
        {
            Debug.LogError("Текстовый компонент не найден среди дочерних объектов!");
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (startText != null)
            {
                startText.gameObject.SetActive(false);
                Debug.Log("Начальное сообщение скрыто");
            }
        }
    }
}