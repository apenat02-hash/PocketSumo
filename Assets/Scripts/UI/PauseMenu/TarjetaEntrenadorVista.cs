using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Tarjeta de entrenador (solo interfaz). Se abre al confirmar la opción del nombre del
    /// jugador en el menú de pausa y se cierra con ESC, volviendo al menú de pausa sin cerrarlo.
    ///
    /// Se conecta sola con <see cref="MenuPausa"/> (no hay que configurar nada en sus eventos).
    /// Los datos que muestra salen de <see cref="DatosTarjetaEntrenador"/> (nombre y género, de
    /// <see cref="EstadoJugadorMenu"/>).
    ///
    /// Medidas tomadas de 013_UI_TrainerCard.rb, en píxeles de la pantalla de 512x384:
    ///   - fondo (bg / bg_f) en mosaico y tarjeta (card / card_f) en la esquina superior izquierda;
    ///   - etiquetas a la izquierda en x = 34 y valores alineados a la derecha en x = 302,
    ///     en las filas y = 70, 118, 166, 214 y 262;
    ///   - "No. ID" en x = 332 y su número alineado a la derecha en x = 468 (fila y = 70);
    ///   - medallas de 32x32 en x = 72 (+48 cada una), y = 310, recortadas de icon_badges;
    ///   - sprite del jugador en (336, 112), centrado en una caja de 128x128 y apoyado en su base.
    /// </summary>
    [RequireComponent(typeof(MenuPausa))]
    [RequireComponent(typeof(DatosTarjetaEntrenador))]
    public class TarjetaEntrenadorVista : MonoBehaviour
    {
        private enum Fase
        {
            Cerrada,
            Entrando,
            Visible,
            Saliendo
        }

        // Medidas del original (013_UI_TrainerCard.rb).
        private const float ColEtiqueta = 34f;
        private const float ColValor = 302f;
        private const float ColIdEtiqueta = 332f;
        private const float ColIdValor = 468f;
        private const float FilaNombre = 70f;
        private const float FilaDinero = 118f;
        private const float FilaPokedex = 166f;
        private const float FilaTiempo = 214f;
        private const float FilaComienzo = 262f;
        private const float MedallaX = 72f;
        private const float MedallaY = 310f;
        private const float MedallaPaso = 48f;
        private const float MedallaTamano = 32f;
        private const float EntrenadorX = 336f;
        private const float EntrenadorY = 112f;
        private const float EntrenadorCaja = 128f;
        private const float AnchoTexto = 300f;
        private const float AlturaTexto = 32f;
        private const float DistanciaSombra = 2f;
        private const int MaximoMosaicos = 256;

        [Header("Referencias (se buscan en este mismo GameObject si se dejan vacías)")]
        [SerializeField] private MenuPausa menu;
        [SerializeField] private EstadoJugadorMenu estadoJugador;
        [SerializeField] private DatosTarjetaEntrenador datos;

        [Header("Gráficos (Graphics\\UI\\Trainer Card)")]
        [SerializeField] private Sprite fondo;
        [Tooltip("Opcional: si existe, se usa para jugadoras (bg_f).")]
        [SerializeField] private Sprite fondoFemenino;
        [SerializeField] private Sprite tarjeta;
        [Tooltip("Opcional: si existe, se usa para jugadoras (card_f).")]
        [SerializeField] private Sprite tarjetaFemenina;
        [Tooltip("Hoja de medallas (icon_badges): 8 medallas de 32x32 por fila y una fila por región.")]
        [SerializeField] private Sprite iconosMedallas;

        [Header("Texto")]
        [Tooltip("Si se deja vacía se usa la del menú de pausa y, si tampoco hay, Arial.")]
        [SerializeField] private Font fuente;
        [Tooltip("Tamaño estimado; ajústalo comparando con el original.")]
        [SerializeField] private int tamanoFuente = 29;
        [SerializeField] private Color colorTexto = new Color32(72, 72, 72, 255);
        [SerializeField] private Color colorSombra = new Color32(160, 160, 160, 255);
        [Tooltip("Ajuste fino de la posición de todo el texto (x a la derecha, y hacia abajo).")]
        [SerializeField] private Vector2 desplazamientoTexto = Vector2.zero;

        [Header("Textos de la tarjeta")]
        [SerializeField] private string etiquetaNombre = "Nombre";
        [SerializeField] private string etiquetaId = "No. ID";
        [SerializeField] private string etiquetaDinero = "Dinero";
        [SerializeField] private string etiquetaPokedex = "Pokédex";
        [SerializeField] private string etiquetaTiempo = "Tiempo";
        [SerializeField] private string etiquetaComienzo = "Comienzo";
        [SerializeField] private string sufijoDinero = "$";
        [SerializeField] private string separadorMiles = ",";
        [Tooltip("Abreviaturas de los meses para la fecha de comienzo. Son una suposición: cámbialas si el juego usa otras.")]
        [SerializeField] private string[] mesesAbreviados =
        {
            "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"
        };

        [Header("Pantalla")]
        [SerializeField] private Vector2 resolucionReferencia = new Vector2(512f, 384f);
        [Tooltip("Debe ser mayor que el del menú de pausa (100) para dibujarse por encima.")]
        [SerializeField] private int ordenCanvas = 110;
        [Tooltip("Color que rellena lo que queda fuera de los 512x384 si la ventana no es 4:3.")]
        [SerializeField] private Color colorRelleno = Color.black;
        [Tooltip("Duración del fundido al abrir y cerrar, en segundos. 0 = sin fundido. Valor aproximado (0,4 s).")]
        [Min(0f)] [SerializeField] private float duracionFundido = 0.4f;

        public bool EstaAbierta => fase != Fase.Cerrada;

        private LectorInputMenu lector;
        private GameObject canvasObjeto;
        private RectTransform canvasRect;
        private CanvasGroup grupo;
        private RectTransform pantalla;
        private Font fuenteEfectiva;
        private Fase fase = Fase.Cerrada;
        private float progreso;
        private int ignorarInputHastaFrame = -1;

        private void Awake()
        {
            if (menu == null)
            {
                menu = GetComponent<MenuPausa>();
            }

            if (estadoJugador == null)
            {
                estadoJugador = GetComponent<EstadoJugadorMenu>();
            }

            if (datos == null)
            {
                datos = GetComponent<DatosTarjetaEntrenador>();
            }

            if (menu == null || datos == null)
            {
                Debug.LogError("[TarjetaEntrenadorVista] Faltan los componentes MenuPausa o DatosTarjetaEntrenador en este GameObject.", this);
                enabled = false;
                return;
            }

            lector = new LectorInputMenu(0.575f, 0.15f);

            PrepararSprite(fondo);
            PrepararSprite(fondoFemenino);
            PrepararSprite(tarjeta);
            PrepararSprite(tarjetaFemenina);
            PrepararSprite(iconosMedallas);

            if (fondo == null || tarjeta == null || iconosMedallas == null)
            {
                Debug.LogWarning("[TarjetaEntrenadorVista] Falta algún sprite (bg, card o icon_badges). Usa 'Autocompletar sprites y fuente por nombre' en el menú del componente (los tres puntos).", this);
            }
        }

        private void OnEnable()
        {
            if (menu == null)
            {
                return;
            }

            menu.DeclararSubmenu(OpcionMenuPausa.TarjetaEntrenador);
            menu.OpcionConfirmada += AlConfirmarOpcion;
            menu.Cerrado += AlCerrarMenu;
        }

        private void OnDisable()
        {
            if (menu != null)
            {
                menu.OpcionConfirmada -= AlConfirmarOpcion;
                menu.Cerrado -= AlCerrarMenu;
            }

            if (fase != Fase.Cerrada)
            {
                OcultarYTerminar(true);
            }
        }

        private void OnDestroy()
        {
            if (canvasObjeto != null)
            {
                Destroy(canvasObjeto);
            }
        }

        private void Update()
        {
            switch (fase)
            {
                case Fase.Entrando:
                    progreso = duracionFundido > 0f ? progreso + Time.unscaledDeltaTime / duracionFundido : 1f;
                    grupo.alpha = Mathf.Clamp01(progreso);

                    if (progreso >= 1f)
                    {
                        grupo.alpha = 1f;
                        fase = Fase.Visible;
                    }

                    break;

                case Fase.Visible:
                    // Igual que el original: solo se espera la tecla de cancelar (BACK).
                    if (Time.frameCount > ignorarInputHastaFrame && lector.Leer(Time.unscaledDeltaTime).Cancelar)
                    {
                        Cerrar();
                    }

                    break;

                case Fase.Saliendo:
                    progreso = duracionFundido > 0f ? progreso - Time.unscaledDeltaTime / duracionFundido : 0f;
                    grupo.alpha = Mathf.Clamp01(progreso);

                    if (progreso <= 0f)
                    {
                        OcultarYTerminar(true);
                    }

                    break;
            }
        }

        // ---------------------------------------------------------------- apertura y cierre

        /// <summary>Abre la tarjeta. Devuelve false si ya estaba abierta.</summary>
        public bool Abrir()
        {
            if (fase != Fase.Cerrada || !isActiveAndEnabled)
            {
                return false;
            }

            if (canvasObjeto == null)
            {
                CrearCanvas();
            }

            ConstruirContenido();

            lector.Reiniciar();
            ignorarInputHastaFrame = Time.frameCount;

            progreso = duracionFundido > 0f ? 0f : 1f;
            grupo.alpha = progreso;
            fase = Fase.Entrando;
            canvasObjeto.SetActive(true);

            // El menú de pausa deja de leer el teclado mientras la tarjeta está abierta.
            menu.SuspenderInput();
            return true;
        }

        /// <summary>Cierra la tarjeta (con fundido) y devuelve el control al menú de pausa.</summary>
        public void Cerrar()
        {
            if (fase != Fase.Entrando && fase != Fase.Visible)
            {
                return;
            }

            fase = Fase.Saliendo;
        }

        private void AlConfirmarOpcion(OpcionMenuPausa opcion)
        {
            if (opcion == OpcionMenuPausa.TarjetaEntrenador)
            {
                Abrir();
            }
        }

        // Si el menú de pausa se cierra por otra vía mientras la tarjeta está abierta, desaparece sin más.
        private void AlCerrarMenu()
        {
            if (fase != Fase.Cerrada)
            {
                OcultarYTerminar(false);
            }
        }

        private void OcultarYTerminar(bool devolverControlAlMenu)
        {
            fase = Fase.Cerrada;

            if (canvasObjeto != null)
            {
                canvasObjeto.SetActive(false);
            }

            if (devolverControlAlMenu && menu != null)
            {
                menu.ReanudarInput();
            }
        }

        // ---------------------------------------------------------------- construcción

        private void CrearCanvas()
        {
            // En la raíz de la escena (no dentro del personaje) para que no le afecten su posición ni su escala.
            canvasObjeto = new GameObject("TarjetaEntrenador_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));

            Canvas canvas = canvasObjeto.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = ordenCanvas;

            CanvasScaler escalador = canvasObjeto.GetComponent<CanvasScaler>();
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = resolucionReferencia;
            escalador.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            grupo = canvasObjeto.GetComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            grupo.interactable = false;

            canvasRect = (RectTransform)canvasObjeto.transform;

            // Relleno de toda la ventana (por si no es 4:3), por debajo de la pantalla de 512x384.
            RectTransform relleno = CrearRect("Relleno", canvasRect);
            relleno.anchorMin = Vector2.zero;
            relleno.anchorMax = Vector2.one;
            relleno.offsetMin = Vector2.zero;
            relleno.offsetMax = Vector2.zero;

            Image imagenRelleno = relleno.gameObject.AddComponent<Image>();
            imagenRelleno.color = colorRelleno;
            imagenRelleno.raycastTarget = false;
        }

        private void ConstruirContenido()
        {
            if (pantalla != null)
            {
                pantalla.gameObject.SetActive(false);
                Destroy(pantalla.gameObject);
            }

            // Zona de 512x384 centrada en la ventana; recorta todo lo que se salga de ella.
            pantalla = CrearRect("Pantalla", canvasRect);
            pantalla.anchorMin = new Vector2(0.5f, 0.5f);
            pantalla.anchorMax = new Vector2(0.5f, 0.5f);
            pantalla.pivot = new Vector2(0.5f, 0.5f);
            pantalla.anchoredPosition = Vector2.zero;
            pantalla.sizeDelta = resolucionReferencia;
            pantalla.gameObject.AddComponent<RectMask2D>();

            fuenteEfectiva = ObtenerFuente();

            bool esMujer = estadoJugador != null && estadoJugador.JugadorEsMujer;

            // Original: las versiones "_f" solo se usan si el jugador es chica y el archivo existe.
            CrearFondoEnMosaico(esMujer && fondoFemenino != null ? fondoFemenino : fondo);
            Sprite spriteTarjeta = esMujer && tarjetaFemenina != null ? tarjetaFemenina : tarjeta;
            CrearImagen("Tarjeta", spriteTarjeta, 0f, 0f);

            CrearTextos();
            CrearMedallas();
            CrearEntrenador();
        }

        private void CrearFondoEnMosaico(Sprite sprite)
        {
            if (sprite == null)
            {
                return;
            }

            Vector2 tamano = sprite.rect.size;
            int columnas = Mathf.CeilToInt(resolucionReferencia.x / tamano.x);
            int filas = Mathf.CeilToInt(resolucionReferencia.y / tamano.y);

            if (columnas * filas > MaximoMosaicos)
            {
                Debug.LogWarning("[TarjetaEntrenadorVista] El fondo es demasiado pequeño para repetirlo; se dibuja una sola vez.", this);
                columnas = 1;
                filas = 1;
            }

            // El plano de fondo del original se repite desde la esquina superior izquierda.
            for (int f = 0; f < filas; f++)
            {
                for (int c = 0; c < columnas; c++)
                {
                    CrearImagen("Fondo", sprite, c * tamano.x, f * tamano.y);
                }
            }
        }

        private void CrearTextos()
        {
            DateTime inicio = datos.FechaInicio;
            string mes = (inicio.Month >= 1 && inicio.Month <= 12 && mesesAbreviados != null && mesesAbreviados.Length >= inicio.Month)
                ? mesesAbreviados[inicio.Month - 1]
                : inicio.Month.ToString(CultureInfo.InvariantCulture);

            int segundos = Mathf.Max(0, datos.TiempoJugadoSegundos);
            int horas = segundos / 3600;
            int minutos = segundos / 60 % 60;
            string tiempo = horas > 0 ? horas + "h " + minutos + "m" : minutos + "m";

            string nombre = estadoJugador != null ? estadoJugador.NombreJugador : string.Empty;
            string id = Mathf.Clamp(datos.IdPublico, 0, 99999).ToString("D5", CultureInfo.InvariantCulture);
            string dinero = datos.Dinero.ToString("N0", CultureInfo.InvariantCulture).Replace(",", separadorMiles) + sufijoDinero;
            string pokedex = datos.PokedexCapturados + "/" + datos.PokedexVistos;
            string comienzo = inicio.Day + " " + mes + " " + inicio.Year;

            CrearTexto(etiquetaNombre, ColEtiqueta, FilaNombre, false);
            CrearTexto(nombre, ColValor, FilaNombre, true);
            CrearTexto(etiquetaId, ColIdEtiqueta, FilaNombre, false);
            CrearTexto(id, ColIdValor, FilaNombre, true);
            CrearTexto(etiquetaDinero, ColEtiqueta, FilaDinero, false);
            CrearTexto(dinero, ColValor, FilaDinero, true);
            CrearTexto(etiquetaPokedex, ColEtiqueta, FilaPokedex, false);
            CrearTexto(pokedex, ColValor, FilaPokedex, true);
            CrearTexto(etiquetaTiempo, ColEtiqueta, FilaTiempo, false);
            CrearTexto(tiempo, ColValor, FilaTiempo, true);
            CrearTexto(etiquetaComienzo, ColEtiqueta, FilaComienzo, false);
            CrearTexto(comienzo, ColValor, FilaComienzo, true);
        }

        private void CrearMedallas()
        {
            if (iconosMedallas == null || iconosMedallas.texture == null)
            {
                return;
            }

            Texture2D textura = iconosMedallas.texture;
            Rect hoja = iconosMedallas.rect;   // en píxeles de la textura, con el origen abajo a la izquierda
            int region = Mathf.Max(0, datos.RegionActual);

            // Fila de la región, contada desde arriba como en el original (region * 32).
            float yInferior = hoja.yMax - (region + 1) * MedallaTamano;

            if (yInferior < hoja.y)
            {
                Debug.LogWarning("[TarjetaEntrenadorVista] icon_badges no tiene fila para la región " + region + "; no se dibujan medallas.", this);
                return;
            }

            for (int i = 0; i < DatosTarjetaEntrenador.MedallasPorRegion; i++)
            {
                if (!datos.TieneMedalla(region, i))
                {
                    continue;
                }

                float xIzquierda = hoja.x + i * MedallaTamano;
                if (xIzquierda + MedallaTamano > hoja.xMax)
                {
                    continue;
                }

                RectTransform rect = CrearRect("Medalla_" + i, pantalla);
                Colocar(rect, new Vector2(0f, 1f), MedallaX + MedallaPaso * i, MedallaY, new Vector2(MedallaTamano, MedallaTamano));

                RawImage imagen = rect.gameObject.AddComponent<RawImage>();
                imagen.texture = textura;
                imagen.uvRect = new Rect(
                    xIzquierda / textura.width,
                    yInferior / textura.height,
                    MedallaTamano / textura.width,
                    MedallaTamano / textura.height);
                imagen.raycastTarget = false;
            }
        }

        private void CrearEntrenador()
        {
            Sprite sprite = datos.SpriteEntrenador;
            if (sprite == null)
            {
                return;
            }

            PrepararSprite(sprite);

            Vector2 tamano = sprite.rect.size;

            // Original: x -= (ancho - 128) / 2 ; y -= (alto - 128)  -> centrado y apoyado en la base de la caja.
            float x = EntrenadorX - (tamano.x - EntrenadorCaja) / 2f;
            float y = EntrenadorY - (tamano.y - EntrenadorCaja);

            CrearImagen("Entrenador", sprite, x, y);
        }

        // ---------------------------------------------------------------- utilidades de dibujo

        private static RectTransform CrearRect(string nombre, Transform padre)
        {
            GameObject objeto = new GameObject(nombre, typeof(RectTransform));
            objeto.transform.SetParent(padre, false);
            return (RectTransform)objeto.transform;
        }

        /// <summary>Coloca un elemento respecto a la esquina superior izquierda de la pantalla (y hacia abajo, como en RPG Maker).</summary>
        private static void Colocar(RectTransform rect, Vector2 pivote, float x, float y, Vector2 tamano)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = pivote;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = tamano;
        }

        private Image CrearImagen(string nombre, Sprite sprite, float x, float y)
        {
            RectTransform rect = CrearRect(nombre, pantalla);
            Colocar(rect, new Vector2(0f, 1f), x, y, sprite != null ? sprite.rect.size : Vector2.zero);

            Image imagen = rect.gameObject.AddComponent<Image>();
            imagen.sprite = sprite;
            imagen.raycastTarget = false;
            imagen.enabled = sprite != null;
            return imagen;
        }

        private void CrearTexto(string contenido, float x, float y, bool alineadoDerecha)
        {
            RectTransform rect = CrearRect("Texto", pantalla);

            // A la derecha, "x" es el borde derecho del texto; a la izquierda, el borde izquierdo.
            Vector2 pivote = alineadoDerecha ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            Colocar(rect, pivote, x + desplazamientoTexto.x, y + desplazamientoTexto.y, new Vector2(AnchoTexto, AlturaTexto));

            Text texto = rect.gameObject.AddComponent<Text>();
            texto.font = fuenteEfectiva;
            texto.fontSize = tamanoFuente;
            texto.color = colorTexto;
            texto.text = contenido;
            texto.alignment = alineadoDerecha ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            texto.horizontalOverflow = HorizontalWrapMode.Overflow;
            texto.verticalOverflow = VerticalWrapMode.Overflow;
            texto.supportRichText = false;
            texto.raycastTarget = false;

            SombraTextoPixel sombra = rect.gameObject.AddComponent<SombraTextoPixel>();
            sombra.Configurar(colorSombra, DistanciaSombra);
        }

        private Font ObtenerFuente()
        {
            if (fuente != null)
            {
                return fuente;
            }

            // Misma tipografía que el menú de pausa, para no tener que asignarla dos veces.
            MenuPausaVista vistaMenu = GetComponent<MenuPausaVista>();
            if (vistaMenu != null && vistaMenu.FuenteEfectiva != null)
            {
                return vistaMenu.FuenteEfectiva;
            }

            Debug.LogWarning("[TarjetaEntrenadorVista] No hay fuente asignada; se usa Arial. Asigna la tipografía del juego en el campo Fuente.", this);
            return Font.CreateDynamicFontFromOSFont("Arial", tamanoFuente);
        }

        /// <summary>Pixel-art: sin suavizado al escalar.</summary>
        private static void PrepararSprite(Sprite sprite)
        {
            if (sprite != null && sprite.texture != null)
            {
                sprite.texture.filterMode = FilterMode.Point;
            }
        }

#if UNITY_EDITOR
        // ------------------------------------------------------------ ayuda en el editor
        // Rellena los sprites y la fuente buscándolos por nombre dentro de la carpeta
        // "Trainer Card" del proyecto. Se ejecuta solo al añadir el componente; para repetirlo:
        // botón de los tres puntos del componente > "Autocompletar sprites y fuente por nombre".

        private void Reset()
        {
            AutocompletarRecursos();
        }

        [ContextMenu("Autocompletar sprites y fuente por nombre")]
        private void AutocompletarRecursos()
        {
            const string carpeta = "Trainer Card";
            const string log = "TarjetaEntrenadorVista";

            fondo = RecursosEditorMenu.BuscarSprite("bg", carpeta, log);
            fondoFemenino = RecursosEditorMenu.BuscarSprite("bg_f", carpeta, log);
            tarjeta = RecursosEditorMenu.BuscarSprite("card", carpeta, log);
            tarjetaFemenina = RecursosEditorMenu.BuscarSprite("card_f", carpeta, log);
            iconosMedallas = RecursosEditorMenu.BuscarSprite("icon_badges", carpeta, log);

            if (fuente == null)
            {
                fuente = RecursosEditorMenu.BuscarFuente("power green");
            }

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("[TarjetaEntrenadorVista] Recursos autocompletados. Revisa en el Inspector que no quede ningún hueco vacío (mira los avisos de la consola).", this);
        }
#endif
    }
}
