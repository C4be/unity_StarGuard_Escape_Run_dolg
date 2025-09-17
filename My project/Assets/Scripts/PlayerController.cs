using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 100f;

    [Header("Camera Settings")]
    public Transform cameraPivot;
    public float mouseSensitivity = 100f;
    public float minVerticalAngle = -90f;
    public float maxVerticalAngle = 90f;

    private CharacterController controller;
    private float verticalRotation;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        verticalRotation = 0f;

        if (cameraPivot != null && cameraPivot.GetComponent<Camera>() != null)
        {
            cameraPivot.GetComponent<Camera>().enabled = true;
        }
    }

    void Update()
    {
        HandleMovement();
        HandleCameraRotation();
        Debug.Log($"Vertical Rotation: {verticalRotation}");
    }

    void HandleMovement()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 moveDirection = transform.TransformDirection(
            new Vector3(horizontal, 0f, vertical)
        ).normalized;

        controller.SimpleMove(moveDirection * moveSpeed);
    }

    void HandleCameraRotation()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, minVerticalAngle, maxVerticalAngle);
        cameraPivot.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);
    }

    // Добавляем метод для сброса verticalRotation
    public void ResetVerticalRotation()
    {
        verticalRotation = 0f;
    }
}