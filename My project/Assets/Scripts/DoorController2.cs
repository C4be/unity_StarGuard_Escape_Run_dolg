using UnityEngine;

public class DoorController2 : MonoBehaviour
{
    [Header("Door References")]
    public Transform leftDoor; // Ссылка на левую дверь
    public Transform rightDoor; // Ссылка на правую дверь

    [Header("Settings")]
    public float openDistance = 2f; // Расстояние, на которое двери раздвигаются
    public float smoothSpeed = 2f; // Скорость открытия/закрытия дверей

    private bool isPlayerNear = false;
    private Vector3 leftClosedPosition;
    private Vector3 leftOpenPosition;
    private Vector3 rightClosedPosition;
    private Vector3 rightOpenPosition;

    void Start()
    {
        // Запоминаем начальные позиции дверей
        if (leftDoor == null || rightDoor == null)
        {
            Debug.LogError("LeftDoor или RightDoor не назначены в инспекторе!");
            return;
        }

        leftClosedPosition = leftDoor.localPosition;
        rightClosedPosition = rightDoor.localPosition;

        // Вычисляем позиции открытых дверей
        leftOpenPosition = leftClosedPosition + new Vector3(0, 0, -openDistance);
        rightOpenPosition = rightClosedPosition + new Vector3(0, 0, openDistance);
    }

    void Update()
    {
        // Определяем целевые позиции для дверей
        Vector3 leftTarget = isPlayerNear ? leftOpenPosition : leftClosedPosition;
        Vector3 rightTarget = isPlayerNear ? rightOpenPosition : rightClosedPosition;

        // Плавно перемещаем двери к целевым позициям
        leftDoor.localPosition = Vector3.Lerp(leftDoor.localPosition, leftTarget, Time.deltaTime * smoothSpeed);
        rightDoor.localPosition = Vector3.Lerp(rightDoor.localPosition, rightTarget, Time.deltaTime * smoothSpeed);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = true;
            Debug.Log("Игрок вошёл в зону триггера, двери открываются");
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;
            Debug.Log("Игрок покинул зону триггера, двери закрываются");
        }
    }
}