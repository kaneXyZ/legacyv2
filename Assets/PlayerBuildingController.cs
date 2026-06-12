using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerBuildingController : MonoBehaviour
{
    [Header("Referencias")]
    public Camera playerCamera;
    public GameObject ghostPrefab;
    public GameObject realBuildingPrefab;

    [Header("Configuración Espacial")]
    public float maxBuildRadius = 5f;
    public LayerMask buildableLayer;     // La capa del suelo
    public LayerMask heightAdjustLayer;  // La capa "ajustar_altura"
    
    [Header("Ajuste de Altura Dinámico")]
    public float heightSensitivity = 0.005f;

    [Header("Entradas")]
    public InputAction clickAction;
    public InputAction rotateAction;
    public InputAction lookAction;

    private GameObject _currentGhost;
    private BuildingGhost _ghostScript;
    private PlayerController _playerController; // Referencia al script de movimiento
    private bool _isBuildingModeActive = true;

    private Vector3 _targetPosition;
    private float _currentHeightOffset = 0f;
    private float _currentYRotation = 0f;
    private bool _isValidPlacementSurface;
    private Quaternion _initialGhostRotation; 

    private Vector3 _lockedGroundPosition;
    private bool _isAdjustingHeight = false;

    void OnEnable()
    {
        clickAction.Enable();
        rotateAction.Enable();
        lookAction.Enable();
    }

    void OnDisable()
    {
        clickAction.Disable();
        rotateAction.Disable();
        lookAction.Disable();
    }

    void Start()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        
        // Buscamos el componente PlayerController adjunto al mismo objeto o en los padres
        _playerController = GetComponentInParent<PlayerController>();
        if (_playerController == null) _playerController = GetComponent<PlayerController>();

        _currentGhost = Instantiate(ghostPrefab);
        _ghostScript = _currentGhost.GetComponent<BuildingGhost>();
        _currentGhost.SetActive(false);

        _initialGhostRotation = ghostPrefab.transform.rotation;
    }

    void Update()
    {
        if (!_isBuildingModeActive) return;

        HandleInputs();
        PerformRaycastLogic();
        UpdateGhostVisuals();
    }

    private void HandleInputs()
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
                Debug.LogWarning("Fallo: No estás apuntando a una zona válida.");
            }
            else if (!_ghostScript.IsPlacementValid)
            {
                Debug.LogWarning("Fallo: Colisión detectada o cimiento en ROJO.");
            }
            else
            {
                Debug.Log("¡Construcción Exitosa!");
                PlaceRealBuilding();
            }
        }
    }

    private void PerformRaycastLogic()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit hit;

        LayerMask combinedMask = buildableLayer | heightAdjustLayer;

        if (Physics.Raycast(ray, out hit, maxBuildRadius * 2f, combinedMask))
        {
            _isValidPlacementSurface = true;

            // 1. ¿Golpeamos el círculo invisible de ajustar altura?
            if (((1 << hit.collider.gameObject.layer) & heightAdjustLayer) != 0)
            {
                if (!_isAdjustingHeight)
                {
                    // Bloquear posición base del suelo antes de empezar a alterar la Y
                    _lockedGroundPosition = new Vector3(_targetPosition.x, _targetPosition.y - _currentHeightOffset, _targetPosition.z);
                    
                    // NUEVO: Avisar al PlayerController que congele la mira del ratón
                    if (_playerController != null) _playerController.isCameraRotationLocked = true;
                }

                _isAdjustingHeight = true;
                ProcessDynamicHeight();
            }
            // 2. Golpeamos el suelo normal
            else
            {
                // NUEVO: Si salimos de la esfera de altura, liberamos la cámara inmediatamente
                if (_isAdjustingHeight && _playerController != null) 
                {
                    _playerController.isCameraRotationLocked = false;
                }
                
                _isAdjustingHeight = false;
                CalculateGroundPosition(hit.point);
            }
        }
        else
        {
            _isValidPlacementSurface = false;
            
            if (_isAdjustingHeight && _playerController != null) 
            {
                _playerController.isCameraRotationLocked = false;
            }
            _isAdjustingHeight = false;
        }
    }

    private void ProcessDynamicHeight()
    {
        float verticalMovement = lookAction.ReadValue<Vector2>().y;

        // Modifica el offset de altura
        _currentHeightOffset += (verticalMovement * heightSensitivity);
        _currentHeightOffset = Mathf.Clamp(_currentHeightOffset, -3f, 3f);

        // Actualizamos la posición Y manteniendo X y Z anclados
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

    private void UpdateGhostVisuals()
    {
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
            
            // NUEVO: Al construir, liberamos la rotación de cámara por seguridad para el próximo bloque
            if (_playerController != null) _playerController.isCameraRotationLocked = false;
            _isAdjustingHeight = false;
        }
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