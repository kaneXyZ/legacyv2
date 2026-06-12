using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class LegacyBuildingSystem : MonoBehaviour
{
    [Header("--- MOVIMIENTO ---")]
    public float moveSpeed = 5f;
    public float gravity = -9.81f;

    [Header("--- REFERENCIAS ---")]
    public Camera playerCamera;
    public GameObject ghostPrefab;       // El prefab con pivote centrado y malla hijo verde
    public GameObject realBuildingPrefab;  // El prefab con pivote centrado y malla hijo de madera

    [Header("--- CONFIGURACIÓN ESPACIAL ---")]
    public float maxBuildRadius = 5f;
    public LayerMask buildableLayer;     // Capa del suelo
    public LayerMask heightAdjustLayer;  // Capa "ajustar_altura"
    public float heightSensitivity = 0.005f;

    [Header("--- ENTRADAS (INPUT ACTIONS) ---")]
    public InputAction moveAction;
    public InputAction lookAction;       // Delta [Mouse] (Se usa aquí SOLO para la altura)
    public InputAction clickAction;      // Clic izquierdo o Tap
    public InputAction rotateAction;     // Tecla R o botón

    // Estados de movimiento
    private CharacterController _controller;
    private Vector3 _velocity;
    private LegacyCameraLook _cameraLookScript; // Referencia al script de la cámara

    // Estados de construcción
    private GameObject _currentGhost;
    private BuildingGhost _ghostScript;
    private Vector3 _targetPosition;
    private float _currentHeightOffset = 0f;
    private float _currentYRotation = 0f;
    private bool _isValidPlacementSurface;
    private Quaternion _initialGhostRotation; 

    private Vector3 _lockedGroundPosition;
    private bool _isAdjustingHeight = false;

    void OnEnable()
    {
        moveAction.Enable();
        lookAction.Enable();
        clickAction.Enable();
        rotateAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        lookAction.Disable();
        clickAction.Disable();
        rotateAction.Disable();
    }

    void Start()
    {
        _controller = GetComponent<CharacterController>();
        if (playerCamera == null) playerCamera = Camera.main;

        // Buscamos el script de la cámara en los componentes hijos
        if (playerCamera != null)
        {
            _cameraLookScript = playerCamera.GetComponent<LegacyCameraLook>();
        }

        // Instanciar fantasma
        if (ghostPrefab != null)
        {
            _currentGhost = Instantiate(ghostPrefab);
            _ghostScript = _currentGhost.GetComponent<BuildingGhost>();
            _initialGhostRotation = ghostPrefab.transform.rotation;
            _currentGhost.SetActive(false);
        }
    }

    void Update()
    {
        PerformRaycastLogic();
        HandlePlayerMovement();
        HandleConstructionInputs();
        UpdateGhostVisuals();
    }

    private void HandlePlayerMovement()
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

    private void PerformRaycastLogic()
    {
        if (playerCamera == null) return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit hit;
        LayerMask combinedMask = buildableLayer | heightAdjustLayer;

        if (Physics.Raycast(ray, out hit, maxBuildRadius * 2f, combinedMask))
        {
            _isValidPlacementSurface = true;

            // ¿Impactamos la zona de altura?
            if (((1 << hit.collider.gameObject.layer) & heightAdjustLayer) != 0)
            {
                if (!_isAdjustingHeight)
                {
                    // Bloqueamos la posición del mundo antes de alterar la Y
                    _lockedGroundPosition = new Vector3(_targetPosition.x, _targetPosition.y - _currentHeightOffset, _targetPosition.z);
                    
                    // Congelamos la cámara de forma externa y limpia
                    if (_cameraLookScript != null) _cameraLookScript.isLookLocked = true;
                }
                
                _isAdjustingHeight = true;
                
                // Leemos el delta del ratón directamente para procesar la altura
                float deltaY = lookAction.ReadValue<Vector2>().y;
                ProcessDynamicHeight(deltaY);
            }
            else
            {
                // Suelo normal
                ResetCameraLock();
                CalculateGroundPosition(hit.point);
            }
        }
        else
        {
            _isValidPlacementSurface = false;
            ResetCameraLock();
        }
    }

    private void ProcessDynamicHeight(float mouseDeltaY)
    {
        _currentHeightOffset += (mouseDeltaY * heightSensitivity);
        _currentHeightOffset = Mathf.Clamp(_currentHeightOffset, -3f, 3f);

        _targetPosition = new Vector3(
            _lockedGroundPosition.x,
            _lockedGroundPosition.y + _currentHeightOffset,
            _lockedGroundPosition.z
        );
    }

    private void CalculateGroundPosition(Vector3 hitPoint)
    {
        Vector3 playerPos = transform.position;
        Vector3 groundCenter = new Vector3(playerPos.x, hitPoint.y, playerPos.z);

        float distanceToHit = Vector3.Distance(groundCenter, hitPoint);
        Vector3 basePosition = hitPoint;

        if (distanceToHit > maxBuildRadius)
        {
            Vector3 direction = (hitPoint - groundCenter).normalized;
            basePosition = groundCenter + (direction * maxBuildRadius);
        }

        basePosition.y += _currentHeightOffset;
        _targetPosition = basePosition;
    }

    private void HandleConstructionInputs()
    {
        if (rotateAction.triggered)
        {
            _currentYRotation += 90f;
            if (_currentYRotation >= 360f) _currentYRotation = 0f;
        }

        if (clickAction.triggered)
        {
            if (!_isValidPlacementSurface)
            {
                Debug.LogWarning("Construcción denegada: No apuntas al suelo o zona válida.");
                return;
            }

            if (_ghostScript != null && !_ghostScript.IsPlacementValid)
            {
                Debug.LogWarning("Construcción denegada: El cimiento está colisionando (Rojo).");
                return;
            }

            PlaceRealBuilding();
        }
    }

    private void UpdateGhostVisuals()
    {
        if (_currentGhost == null) return;

        if (_isValidPlacementSurface)
        {
            _currentGhost.SetActive(true);
            float lerpSpeed = _isAdjustingHeight ? 30f : 15f;
            
            _currentGhost.transform.position = Vector3.Lerp(_currentGhost.transform.position, _targetPosition, Time.deltaTime * lerpSpeed);

            Quaternion targetRot = Quaternion.Euler(0, _currentYRotation, 0) * _initialGhostRotation;
            _currentGhost.transform.rotation = Quaternion.Lerp(_currentGhost.transform.rotation, targetRot, Time.deltaTime * 15f);
        }
        else
        {
            _currentGhost.SetActive(false);
        }
    }

    private void PlaceRealBuilding()
    {
        if (realBuildingPrefab != null)
        {
            Quaternion finalRotation = Quaternion.Euler(0, _currentYRotation, 0) * realBuildingPrefab.transform.rotation;
            Instantiate(realBuildingPrefab, _targetPosition, finalRotation);
            ResetCameraLock();
        }
    }

    private void ResetCameraLock()
    {
        if (_isAdjustingHeight && _cameraLookScript != null) 
        {
            _cameraLookScript.isLookLocked = false;
        }
        _isAdjustingHeight = false;
    }

    private void OnDrawGizmos()
    {
        if (playerCamera == null) return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(ray.origin, ray.direction * (maxBuildRadius * 2f));

        if (Application.isPlaying && _isValidPlacementSurface)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawSphere(_targetPosition, 0.15f);

            if (_isAdjustingHeight)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(_lockedGroundPosition, _targetPosition);
            }
        }
    }
}