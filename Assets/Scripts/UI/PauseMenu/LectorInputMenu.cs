using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PokemonAnil.UI
{
    /// <summary>Resultado de leer el teclado en un frame.</summary>
    public struct InputMenu
    {
        /// <summary>ESC pulsado en este frame (abre, cancela o cierra).</summary>
        public bool Cancelar;

        /// <summary>Enter pulsado en este frame.</summary>
        public bool Confirmar;

        /// <summary>-1 = arriba, +1 = abajo, 0 = nada. Ya incluye la repetición al mantener pulsado.</summary>
        public int Vertical;
    }

    /// <summary>
    /// Lee el teclado para el menú de pausa. Funciona con el sistema de entrada clásico
    /// (Input) y con el nuevo (Input System) según lo que tenga activo el proyecto en
    /// Project Settings > Player > Active Input Handling.
    ///
    /// Teclas: ESC, Enter (también el del teclado numérico) y flechas ↑ / ↓.
    /// W y S no se usan a propósito: en el menú original son atajos de objetos.
    /// </summary>
    public sealed class LectorInputMenu
    {
        private readonly float retardoRepeticion;
        private readonly float intervaloRepeticion;

        private int direccionMantenida;
        private float tiempoMantenida;
        private float proximaRepeticion;
        private bool pendienteSincronizar = true;

        public LectorInputMenu(float retardoRepeticion, float intervaloRepeticion)
        {
            this.retardoRepeticion = retardoRepeticion;
            this.intervaloRepeticion = intervaloRepeticion;
        }

        /// <summary>
        /// Debe llamarse al abrir el menú. Una flecha que ya estuviera pulsada en ese
        /// momento no cuenta como pulsación nueva.
        /// </summary>
        public void Reiniciar()
        {
            direccionMantenida = 0;
            tiempoMantenida = 0f;
            proximaRepeticion = 0f;
            pendienteSincronizar = true;
        }

        public InputMenu Leer(float deltaTime)
        {
            InputMenu resultado = new InputMenu();
            resultado.Cancelar = EscapePulsado();
            resultado.Confirmar = ConfirmarPulsado();
            resultado.Vertical = LeerVertical(deltaTime);
            return resultado;
        }

        /// <summary>
        /// Equivale a Input.repeat? del original: movimiento inmediato al pulsar y,
        /// si se mantiene, repeticiones tras un retardo inicial.
        /// </summary>
        private int LeerVertical(float deltaTime)
        {
            int direccion = DireccionActual();

            if (pendienteSincronizar)
            {
                pendienteSincronizar = false;
                direccionMantenida = direccion;
                tiempoMantenida = 0f;
                proximaRepeticion = retardoRepeticion;
                return 0;
            }

            if (direccion != direccionMantenida)
            {
                direccionMantenida = direccion;
                tiempoMantenida = 0f;
                proximaRepeticion = retardoRepeticion;
                return direccion;
            }

            if (direccion == 0)
            {
                return 0;
            }

            tiempoMantenida += deltaTime;
            if (tiempoMantenida >= proximaRepeticion)
            {
                proximaRepeticion += intervaloRepeticion;
                return direccion;
            }

            return 0;
        }

        private static int DireccionActual()
        {
            bool arriba = ArribaMantenida();
            bool abajo = AbajoMantenida();

            if (arriba == abajo)
            {
                return 0;
            }

            return abajo ? 1 : -1;
        }

        private static bool EscapePulsado()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard teclado = Keyboard.current;
            return teclado != null && teclado.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private static bool ConfirmarPulsado()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard teclado = Keyboard.current;
            return teclado != null
                && (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#else
            return false;
#endif
        }

        private static bool ArribaMantenida()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard teclado = Keyboard.current;
            return teclado != null && teclado.upArrowKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.UpArrow);
#else
            return false;
#endif
        }

        private static bool AbajoMantenida()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard teclado = Keyboard.current;
            return teclado != null && teclado.downArrowKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.DownArrow);
#else
            return false;
#endif
        }
    }
}
