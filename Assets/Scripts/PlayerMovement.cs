
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Configuracion del movimiento")]
    [SerializeField] private float velocidad = 2.5f;
    [SerializeField] private float multiplicadorSprint = 1.5f;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private Vector2 direccion;

    private bool sprintando;

    private string ultimaDireccion = "Up";
    private string estadoActual = "";

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        LeerTeclado();

        ActualizarDireccion();

        ActualizarAnimacion();
    }

    void FixedUpdate()
    {
        float velocidadActual = velocidad;

        if (sprintando)
        {
            velocidadActual *= multiplicadorSprint;
        }

        rb.linearVelocity = direccion * velocidadActual;
    }

    private void LeerTeclado()
    {
        direccion = Vector2.zero;
        sprintando = false;

        Keyboard teclado = Keyboard.current;

        if (teclado != null)
        {
            float horizontal = 0;
            float vertical = 0;

            // Movimiento horizontal
            if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed)
            {
                horizontal -= 1;
            }

            if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed)
            {
                horizontal += 1;
            }

            // Movimiento vertical
            if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed)
            {
                vertical += 1;
            }

            if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed)
            {
                vertical -= 1;
            }

            // Normalizar para evitar mayor velocidad diagonal
            direccion = new Vector2(horizontal, vertical).normalized;

            // Activar sprint con cualquiera de las teclas Shift
            sprintando = teclado.leftShiftKey.isPressed ||
                         teclado.rightShiftKey.isPressed;
        }
    }

    private void ActualizarDireccion()
    {
        if (direccion.y > 0)
        {
            ultimaDireccion = "Up";
            spriteRenderer.flipX = false;
        }
        else if (direccion.y < 0)
        {
            ultimaDireccion = "Down";
            spriteRenderer.flipX = false;
        }
        else if (direccion.x < 0)
        {
            ultimaDireccion = "Side";
            spriteRenderer.flipX = false;
        }
        else if (direccion.x > 0)
        {
            ultimaDireccion = "Side";
            spriteRenderer.flipX = true;
        }
    }

    private void ActualizarAnimacion()
    {
        string nuevoEstado = "";

        if (direccion == Vector2.zero)
        {
            nuevoEstado = "Idle_" + ultimaDireccion;
        }
        else if (direccion.y > 0)
        {
            nuevoEstado = "Walk_Up";
        }
        else if (direccion.y < 0)
        {
            nuevoEstado = "Walk_Down";
        }
        else
        {
            nuevoEstado = "Walk_Side";
        }

        if (nuevoEstado != estadoActual)
        {
            animator.Play("Base Layer." + nuevoEstado, 0, 0f);

            estadoActual = nuevoEstado;
        }
    }
}
