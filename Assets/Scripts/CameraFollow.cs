
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Configuracion de la camara")]
    [SerializeField] private Transform objetivo;

    [Header("Limites del escenario")]
    [SerializeField] private Renderer mapaRenderer;

    private Camera camara;

    void Awake()
    {
        camara = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (objetivo == null || mapaRenderer == null)
        {
            return;
        }

        // Obtener los limites reales del mapa
        Bounds limites = mapaRenderer.bounds;

        // Calcular el espacio que ocupa la camara
        float mitadAlto = camara.orthographicSize;
        float mitadAncho = mitadAlto * camara.aspect;

        // Calcular los limites permitidos
        float minX = limites.min.x + mitadAncho;
        float maxX = limites.max.x - mitadAncho;

        float minY = limites.min.y + mitadAlto;
        float maxY = limites.max.y - mitadAlto;

        // Limitar el movimiento de la camara
        float posicionX = minX > maxX
            ? limites.center.x
            : Mathf.Clamp(objetivo.position.x, minX, maxX);

        float posicionY = minY > maxY
            ? limites.center.y
            : Mathf.Clamp(objetivo.position.y, minY, maxY);

        // Actualizar la posicion conservando Z
        transform.position = new Vector3(
            posicionX,
            posicionY,
            transform.position.z
        );
    }
}
