using UnityEngine;

[RequireComponent(typeof(Renderer), typeof(Collider), typeof(Rigidbody))]
public class BuildingGhost : MonoBehaviour
{
    [Header("Zona de Ajuste de Altura")]
    public SphereCollider heightAdjustZone; // Arrastraremos la esfera aquí

    private Renderer _renderer;
    private MaterialPropertyBlock _propBlock;
    private static readonly int CanBuildId = Shader.PropertyToID("_CanBuild");

    private int _blockingObjectsCount = 0;

    public bool IsPlacementValid => _blockingObjectsCount == 0;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _propBlock = new MaterialPropertyBlock();
        
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // Desactivamos la zona al inicio
        if (heightAdjustZone != null)
        {
            heightAdjustZone.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        bool canBuild = IsPlacementValid;

        // Actualizar el Shader
        _renderer.GetPropertyBlock(_propBlock);
        _propBlock.SetFloat(CanBuildId, canBuild ? 1.0f : 0.0f);
        _renderer.SetPropertyBlock(_propBlock);

        // Activar/Desactivar el círculo invisible
        if (heightAdjustZone != null)
        {
            heightAdjustZone.gameObject.SetActive(canBuild);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ignoramos la colisión si es la propia zona de altura u otros triggers
        if (other.isTrigger) return; 

        if (other.GetComponent<NonBuildable>() != null)
        {
            _blockingObjectsCount++;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.isTrigger) return;

        if (other.GetComponent<NonBuildable>() != null)
        {
            _blockingObjectsCount--;
            if (_blockingObjectsCount < 0) _blockingObjectsCount = 0; 
        }
    }
}