using UnityEngine;
using UnityEngine.UI;

public class ShipInteraction : MonoBehaviour
{
    [Header("Settings")]
    public KeyCode interactKey = KeyCode.E;
    public float interactionDistance = 2f;

    [Header("References")]
    public Transform shipControlSeat;
    public PlayerController playerController;
    public ShipController shipController;
    public Camera playerCamera;
    public Camera shipCamera;
    public TMPro.TextMeshProUGUI interactionPrompt; // Ссылка на текст подсказки

    private bool isInControl = false;

    void Start()
    {
        playerController.enabled = true;
        shipController.enabled = false;
        playerCamera.enabled = true;
        shipCamera.enabled = false;
        isInControl = false;

        // Скрываем подсказку при запуске
        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        // Проверяем, может ли игрок взаимодействовать с панелью
        bool canInteract = CanInteractWithPanel() && !isInControl;

        // Отображаем или скрываем подсказку
        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(canInteract);
        }

        // Обработка нажатия клавиши E
        if (Input.GetKeyDown(interactKey))
        {
            if (!isInControl && CanInteractWithPanel())
            {
                Debug.Log("Attempting to enter ship control");
                EnterShipControl();
            }
            else if (isInControl)
            {
                Debug.Log("Attempting to exit ship control");
                ExitShipControl();
            }
        }
    }

    bool CanInteractWithPanel()
    {
        RaycastHit hit;
        Vector3 direction = playerCamera.transform.forward;
        bool canInteract = Physics.Raycast(playerCamera.transform.position, direction, out hit, interactionDistance)
                           && hit.collider.gameObject == gameObject;
        Debug.Log($"Can interact with panel: {canInteract}, Hit object: {(hit.collider != null ? hit.collider.gameObject.name : "None")}");
        return canInteract;
    }

    void EnterShipControl()
    {
        Debug.Log("Entering ship control");
        playerController.enabled = false;
        playerController.GetComponent<CharacterController>().enabled = false;

        playerController.transform.SetParent(shipControlSeat);
        playerController.transform.localPosition = Vector3.zero;
        playerController.transform.localRotation = Quaternion.identity;

        shipController.enabled = true;
        shipController.GetComponent<Rigidbody>().isKinematic = false;

        playerCamera.enabled = false;
        shipCamera.enabled = true;

        isInControl = true;
    }

    void ExitShipControl()
    {
        Debug.Log("Exiting ship control");
        playerController.enabled = true;
        playerController.GetComponent<CharacterController>().enabled = true;

        playerController.transform.SetParent(null);

        shipController.enabled = false;
        shipController.GetComponent<Rigidbody>().isKinematic = true;

        playerCamera.enabled = true;
        shipCamera.enabled = false;

        isInControl = false;
    }
}