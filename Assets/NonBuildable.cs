using UnityEngine;

// 1. Pon este script en paredes, rocas, o zonas restringidas.
public class NonBuildable : MonoBehaviour
{
    [Header("Configuración de Debug")]
    public Color gizmoColor = new Color(1f, 0f, 0f, 0.3f); // Rojo semitransparente

    // Dibuja un cubo rojo en el editor para que sepas qué es "No construible"
    private void OnDrawGizmos()
    {
        // Intenta obtener el collider para dibujar el gizmo de su tamaño exacto
        BoxCollider box = GetComponent<BoxCollider>();
        if (box != null)
        {
            Gizmos.color = gizmoColor;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}