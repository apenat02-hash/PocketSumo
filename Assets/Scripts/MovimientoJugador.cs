using UnityEngine;

public class MovimientoJugador : MonoBehaviour
{
    public float velocidad = 5f;
    private Rigidbody2D rb;
    private Vector2 direccionMovimiento;

    void Start()
    {
        // Esto busca automáticamente el componente físico del personaje al empezar
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // 1. Capturar el input (Flechas del teclado o WASD)
        // Guardará -1 (izquierda/abajo), 1 (derecha/arriba) o 0 (quieto)
        float moverX = Input.GetAxisRaw("Horizontal");
        float moverY = Input.GetAxisRaw("Vertical");

        // 2. Guardar la dirección en la que queremos ir
        direccionMovimiento = new Vector2(moverX, moverY).normalized;
    }

    void FixedUpdate()
    {
        // 3. Mover al personaje usando la física de Unity
        rb.linearVelocity = direccionMovimiento * velocidad;
    }
}
