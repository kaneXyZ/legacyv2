using UnityEngine;
using UnityEngine.InputSystem;

public class LegacyCameraLook : MonoBehaviour
{
    [Header("Configuración de Mira")]
    public float lookSensitivity = 0.1f;
    public Transform playerBody; // Arrastra aquí la cápsula padre

    [Header("Entrada")]
    public InputAction lookAction; // Delta [Mouse]

    [HideInInspector] public bool isLookLocked = false; // El script de construcción controlará esto

    private float _xRotation = 0f;

    void OnEnable()
    {
        lookAction.Enable();
    }

    void OnDisable()
    {
        lookAction.Disable();
    }

    void Start()
    {
        // Aseguramos que busque al padre si no se asignó en el inspector
        if (playerBody == null && transform.parent != null)
        {
            playerBody = transform.parent;
        }

        #if !UNITY_ANDROID && !UNITY_IOS
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        #endif
    }

    void Update()
    {
        if (isLookLocked) return; // Congelamiento inmediato si estamos ajustando altura

        Vector2 lookInput = lookAction.ReadValue<Vector2>();
        
        float mouseX = lookInput.x * lookSensitivity;
        float mouseY = lookInput.y * lookSensitivity;

        // Rotación Vertical (Cámara Local)
        _xRotation -= mouseY;
        _xRotation = Mathf.Clamp(_xRotation, -80f, 80f); 
        transform.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);

        // Rotación Horizontal (Cuerpo Padre en el eje del mundo)
        if (playerBody != null)
        {
            playerBody.Rotate(Vector3.up * mouseX, Space.World);
        }
    }
}