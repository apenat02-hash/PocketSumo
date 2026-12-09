using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Menú principal de pausa (ESC). Controla apertura, cierre, navegación, selección y
    /// cancelación. No dibuja nada: la parte visual y los sonidos se añadirán después
    /// escuchando los eventos de esta clase.
    ///
    /// Eventos y su equivalente en el original:
    ///   Abierto           -> sonido "Voltorb Flip point"
    ///   CursorMovido      -> sonido "Voltorb Flip mark" (y cambio de icono normal/seleccionado)
    ///   OpcionConfirmada  -> sonido de decisión
    ///   Cancelado         -> sonido de cancelación
    ///
    /// Orden de uso con un submenú (fase 4): al abrirlo llamar a SuspenderInput() y, al
    /// volver al menú, a ReanudarInput(). Si el submenú cierra el menú de pausa
    /// (p. ej. tras guardar), llamar a Cerrar().
    /// </summary>
    [RequireComponent(typeof(EstadoJugadorMenu))]
    public class MenuPausa : MonoBehaviour
    {
        /// <summary>Acción a ejecutar (configurable en el Inspector) cuando se confirma una opción.</summary>
        [Serializable]
        public class ManejadorOpcion
        {
            public OpcionMenuPausa opcion;
            public UnityEvent alConfirmar;
        }

        [Header("Datos")]
        [Tooltip("Opcional. Si se deja vacío se usan las 7 opciones originales en su orden.")]
        [SerializeField] private MenuPausaConfig configuracion;
        [Tooltip("Si se deja vacío se busca en este mismo GameObject.")]
        [SerializeField] private EstadoJugadorMenu estadoJugador;

        [Header("Bloqueo del jugador")]
        [Tooltip("Arrastra aquí el script de movimiento de tu personaje (y cualquier otro que deba parar). Se desactivan al abrir el menú y se reactivan al cerrarlo.")]
        [SerializeField] private Behaviour[] componentesABloquear;
        [Tooltip("Nombres de scripts del personaje que se desactivan al abrir el menú, sin tener que arrastrarlos. Por defecto: PlayerMovement.")]
        [SerializeField] private string[] nombresScriptsABloquear = { "PlayerMovement" };
        [Tooltip("Opcional: acciones extra al abrir o cerrar el menú.")]
        [SerializeField] private UnityEvent alAbrir;
        [SerializeField] private UnityEvent alCerrar;

        [Header("Conexión con los submenús (opcional: los submenús que se enlazan solos, como la tarjeta de entrenador, no necesitan nada aquí)")]
        [SerializeField] private List<ManejadorOpcion> manejadoresOpciones = new List<ManejadorOpcion>();

        [Header("Depuración (quitar al integrar los gráficos)")]
        [SerializeField] private bool registrarEnConsola = true;
        [SerializeField] private bool mostrarPanelDepuracion;

        public event Action Abierto;
        public event Action Cerrado;
        public event Action Cancelado;

        /// <summary>Parámetros: índice anterior e índice nuevo.</summary>
        public event Action<int, int> CursorMovido;

        public event Action<OpcionMenuPausa> OpcionConfirmada;

        public bool EstaAbierto { get; private set; }

        /// <summary>Opciones que se muestran en la apertura actual.</summary>
        public IReadOnlyList<OpcionVisible> Opciones => navegacion.Opciones;

        public int IndiceSeleccionado => navegacion.IndiceSeleccionado;

        /// <summary>
        /// Última opción seleccionada; se restaura al volver a abrir el menú. Como en el
        /// original, se guarda al mover el selector. Para conservarla entre partidas hay
        /// que guardarla desde tu sistema de guardado.
        /// </summary>
        public int UltimoIndiceSeleccionado { get; set; }

        /// <summary>
        /// Condición opcional para poder abrir el menú (p. ej. no hay diálogo ni escena
        /// en curso). Si es null, siempre se puede abrir.
        /// </summary>
        public Func<bool> PuedeAbrir { get; set; }

        private readonly MenuNavegacion navegacion = new MenuNavegacion();
        private readonly HashSet<OpcionMenuPausa> submenusConectados = new HashSet<OpcionMenuPausa>();
        private readonly List<Behaviour> bloqueados = new List<Behaviour>();
        private LectorInputMenu lector;
        private bool inputSuspendido;
        private int ignorarInputHastaFrame = -1;

        private void Awake()
        {
            if (estadoJugador == null)
            {
                estadoJugador = GetComponent<EstadoJugadorMenu>();
            }

            if (estadoJugador == null)
            {
                Debug.LogError("[MenuPausa] No se encuentra el componente EstadoJugadorMenu en este GameObject.", this);
                enabled = false;
                return;
            }

            if (configuracion == null)
            {
                // Sin asset de configuración se usan las opciones originales por defecto.
                configuracion = ScriptableObject.CreateInstance<MenuPausaConfig>();
            }

            lector = new LectorInputMenu(configuracion.RetardoRepeticion, configuracion.IntervaloRepeticion);
        }

        private void OnDisable()
        {
            // Si el componente se desactiva con el menú abierto, se cierra para no dejar al jugador bloqueado.
            if (EstaAbierto)
            {
                Cerrar();
            }
        }

        private void Update()
        {
            if (inputSuspendido || Time.frameCount <= ignorarInputHastaFrame)
            {
                return;
            }

            InputMenu input = lector.Leer(Time.unscaledDeltaTime);

            // Cerrado: solo ESC hace algo. Se sale del Update en el mismo frame en que se
            // abre, así ese mismo ESC no puede cerrar el menú nada más abrirlo.
            if (!EstaAbierto)
            {
                if (input.Cancelar)
                {
                    Abrir();
                }

                return;
            }

            // Mismo orden que el original: mover, confirmar y, por último, cancelar.
            if (input.Vertical != 0)
            {
                ProcesarMovimiento(input.Vertical);
            }

            if (input.Confirmar)
            {
                ProcesarConfirmar();
            }

            if (EstaAbierto && !inputSuspendido && input.Cancelar)
            {
                ProcesarCancelar();
            }
        }

        /// <summary>Abre el menú. Devuelve false si no se pudo abrir.</summary>
        public bool Abrir()
        {
            if (EstaAbierto || !isActiveAndEnabled)
            {
                return false;
            }

            if (PuedeAbrir != null && !PuedeAbrir())
            {
                return false;
            }

            ConstruirOpciones();

            if (!navegacion.HayOpciones)
            {
                Debug.LogWarning("[MenuPausa] No hay ninguna opción disponible; el menú no se abre.", this);
                return false;
            }

            EstaAbierto = true;
            lector.Reiniciar();

            Registrar("Abierto. Opciones: " + ListarOpciones() + ". Seleccionada: " + navegacion.Seleccionada.Etiqueta);

            BloquearJugador();

            if (alAbrir != null)
            {
                alAbrir.Invoke();
            }

            Abierto?.Invoke();
            return true;
        }

        /// <summary>Cierra el menú y devuelve el control al jugador.</summary>
        public void Cerrar()
        {
            if (!EstaAbierto)
            {
                return;
            }

            EstaAbierto = false;
            inputSuspendido = false;
            ignorarInputHastaFrame = Time.frameCount;

            Registrar("Cerrado.");

            Cerrado?.Invoke();

            if (alCerrar != null)
            {
                alCerrar.Invoke();
            }

            DesbloquearJugador();
        }

        /// <summary>Desactiva los componentes indicados (movimiento del personaje) mientras el menú está abierto.</summary>
        private void BloquearJugador()
        {
            bloqueados.Clear();

            // 1) Componentes arrastrados en el Inspector.
            if (componentesABloquear != null)
            {
                for (int i = 0; i < componentesABloquear.Length; i++)
                {
                    BloquearComponente(componentesABloquear[i]);
                }
            }

            // 2) Scripts indicados por nombre, en este GameObject o sus hijos.
            if (nombresScriptsABloquear != null && nombresScriptsABloquear.Length > 0)
            {
                Behaviour[] candidatos = GetComponentsInChildren<Behaviour>(true);

                for (int n = 0; n < nombresScriptsABloquear.Length; n++)
                {
                    string nombre = nombresScriptsABloquear[n];

                    if (string.IsNullOrEmpty(nombre))
                    {
                        continue;
                    }

                    for (int c = 0; c < candidatos.Length; c++)
                    {
                        if (candidatos[c] != null && candidatos[c].GetType().Name == nombre)
                        {
                            BloquearComponente(candidatos[c]);
                        }
                    }
                }
            }

            // Si el personaje se mueve con físicas, se detiene para que no siga deslizándose.
            Rigidbody2D cuerpo = GetComponent<Rigidbody2D>();
            if (cuerpo != null)
            {
#if UNITY_6000_0_OR_NEWER
                cuerpo.linearVelocity = Vector2.zero;
#else
                cuerpo.velocity = Vector2.zero;
#endif
            }
        }

        private void BloquearComponente(Behaviour componente)
        {
            // Nunca se desactiva el propio menú ni su parte gráfica.
            if (componente == null || !componente.enabled || componente is MenuPausa || componente is MenuPausaVista)
            {
                return;
            }

            componente.enabled = false;
            bloqueados.Add(componente);
        }

        /// <summary>Reactiva solo los componentes que este menú había desactivado.</summary>
        private void DesbloquearJugador()
        {
            for (int i = 0; i < bloqueados.Count; i++)
            {
                if (bloqueados[i] != null)
                {
                    bloqueados[i].enabled = true;
                }
            }

            bloqueados.Clear();
        }

        /// <summary>
        /// Un submenú avisa de que escucha la confirmación de esta opción (evento OpcionConfirmada),
        /// para que el menú no registre que "no tiene submenú conectado".
        /// </summary>
        public void DeclararSubmenu(OpcionMenuPausa opcion)
        {
            submenusConectados.Add(opcion);
        }

        /// <summary>El menú deja de leer el teclado (p. ej. mientras hay un submenú abierto).</summary>
        public void SuspenderInput()
        {
            inputSuspendido = true;
        }

        /// <summary>
        /// El menú vuelve a leer el teclado. Se ignora el resto del frame actual para que
        /// la pulsación que cerró el submenú no actúe también sobre el menú principal.
        /// </summary>
        public void ReanudarInput()
        {
            inputSuspendido = false;
            ignorarInputHastaFrame = Time.frameCount;

            if (lector != null)
            {
                lector.Reiniciar();
            }
        }

        private void ConstruirOpciones()
        {
            List<OpcionVisible> visibles = new List<OpcionVisible>();
            IReadOnlyList<DefinicionOpcion> definiciones = configuracion.Opciones;

            for (int i = 0; i < definiciones.Count; i++)
            {
                DefinicionOpcion definicion = definiciones[i];

                if (!CumpleCondicion(definicion.Condicion))
                {
                    continue;
                }

                string etiqueta = definicion.Etiqueta;
                if (definicion.UsarNombreJugador && !string.IsNullOrEmpty(estadoJugador.NombreJugador))
                {
                    etiqueta = estadoJugador.NombreJugador;
                }

                visibles.Add(new OpcionVisible(definicion.Opcion, etiqueta));
            }

            navegacion.Reconstruir(visibles, UltimoIndiceSeleccionado);
        }

        private bool CumpleCondicion(CondicionOpcion condicion)
        {
            switch (condicion)
            {
                case CondicionOpcion.RequierePokedex:
                    return estadoJugador.TienePokedex;
                case CondicionOpcion.RequiereEquipo:
                    return estadoJugador.PokemonEnEquipo > 0;
                default:
                    return true;
            }
        }

        private void ProcesarMovimiento(int paso)
        {
            int anterior = navegacion.IndiceSeleccionado;

            if (!navegacion.Mover(paso))
            {
                return;
            }

            UltimoIndiceSeleccionado = navegacion.IndiceSeleccionado;

            Registrar("Selector: " + Etiqueta(anterior) + " -> " + navegacion.Seleccionada.Etiqueta
                + " (índice " + navegacion.IndiceSeleccionado + ")");

            CursorMovido?.Invoke(anterior, navegacion.IndiceSeleccionado);
        }

        private void ProcesarConfirmar()
        {
            OpcionMenuPausa opcion = navegacion.Seleccionada.Opcion;

            Registrar("Confirmada: " + opcion);

            OpcionConfirmada?.Invoke(opcion);

            bool conectada = submenusConectados.Contains(opcion);
            for (int i = 0; i < manejadoresOpciones.Count; i++)
            {
                ManejadorOpcion manejador = manejadoresOpciones[i];

                if (manejador.opcion == opcion && manejador.alConfirmar != null)
                {
                    manejador.alConfirmar.Invoke();
                    conectada = true;
                }
            }

            if (!conectada)
            {
                Registrar("La opción " + opcion + " todavía no tiene ningún submenú conectado.");
            }
        }

        private void ProcesarCancelar()
        {
            Registrar("Cancelado.");

            Cancelado?.Invoke();
            Cerrar();
        }

        private string Etiqueta(int indice)
        {
            return navegacion.Opciones[indice].Etiqueta;
        }

        private string ListarOpciones()
        {
            string texto = string.Empty;

            for (int i = 0; i < navegacion.Cantidad; i++)
            {
                texto += (i > 0 ? ", " : string.Empty) + navegacion.Opciones[i].Etiqueta;
            }

            return texto;
        }

        private void Registrar(string mensaje)
        {
            if (registrarEnConsola)
            {
                Debug.Log("[MenuPausa] " + mensaje, this);
            }
        }

        // Panel de texto solo para probar la navegación sin gráficos. Se puede desactivar
        // en el Inspector o borrar este método cuando se integren los gráficos originales.
        private void OnGUI()
        {
            if (!mostrarPanelDepuracion || !EstaAbierto)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(10f, 10f, 260f, 320f), GUI.skin.box);
            GUILayout.Label("MENÚ DE PAUSA (depuración)");

            for (int i = 0; i < navegacion.Cantidad; i++)
            {
                string marca = i == navegacion.IndiceSeleccionado ? "> " : "    ";
                GUILayout.Label(marca + navegacion.Opciones[i].Etiqueta);
            }

            GUILayout.EndArea();
        }
    }
}
