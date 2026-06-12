using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Configuración de Movimiento")]
    public float moveSpeed = 5f;
    public float gravity = -9.81f;

    [Header("Configuración de Cámara")]
    public Transform playerCamera;
    public float lookSensitivity = 0.1f;

    [Header("Entradas (Inputs)")]
    public InputAction moveAction;
    public InputAction lookAction;

    // NUEVO: Bandera para congelar la rotación de la cámara desde otros scripts
    [HideInInspector] public bool isCameraRotationLocked = false;

    private CharacterController _controller;
    private float _xRotation = 0f;
    private Vector3 _velocity;

    void OnEnable()
    {
        moveAction.Enable();
        lookAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        lookAction.Disable();
    }

    void Start()
    {
        _controller = GetComponent<CharacterController>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        HandleLook();
        HandleMovement();
    }

    private void HandleLook()
    {
        Vector2 lookInput = lookAction.ReadValue<Vector2>();
        
        float mouseX = lookInput.x * lookSensitivity;
        float mouseY = lookInput.y * lookSensitivity;

        // CORRECCIÓN: Si el sistema de construcción está ajustando altura, 
        // congelamos COMPLETAMENTE el movimiento vertical y horizontal de la mira.
        if (isCameraRotationLocked) return;

        // Rotar la cámara arriba/abajo
        _xRotation -= mouseY;
        _xRotation = Mathf.Clamp(_xRotation, -85f, 85f); // Ajustado a 85 para evitar tirones en los límites
        playerCamera.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);

        // Rotar el cuerpo del jugador izquierda/derecha
        transform.Rotate(Vector3.up * mouseX);
    }

    private void HandleMovement()
    {
        Vector2 moveInput = moveAction.ReadValue<Vector2>();

        Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;
        _controller.Move(move * moveSpeed * Time.deltaTime);

        if (_controller.isGrounded && _velocity.y < 0)
        {
            _velocity.y = -2f;
        }
        
        _velocity.y += gravity * Time.deltaTime;
        _controller.Move(_velocity * Time.deltaTime);
    }
}