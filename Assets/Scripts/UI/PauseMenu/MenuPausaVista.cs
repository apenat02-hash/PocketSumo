using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Parte gráfica del menú de pausa. Escucha los eventos de <see cref="MenuPausa"/> y dibuja
    /// el menú con los PNG originales de Pokémon Añil (carpeta "DP Pause Menu").
    ///
    /// Crea por código su propio Canvas (512x384 de referencia, el tamaño del juego original),
    /// así que no hace falta montar ningún objeto de interfaz a mano.
    ///
    /// Todas las medidas salen de Plugins\DP Pause Menu\Script.rb:
    ///   - panel de 200 px de ancho y 24 + 48 x (nº de opciones) de alto, a 4 px de la esquina superior derecha;
    ///   - fondo en tres piezas: bgTop (arriba), bgMid (tira de 1 px estirada en vertical) y bgBtm (abajo);
    ///   - 48 px entre opciones; icono centrado en (39, 36 + 48 x i); texto en (72, 26 + 48 x i);
    ///   - selector en (8, 10 + 48 x i), sin transición;
    ///   - icono seleccionado: pulso inicial y bamboleo continuo, a 40 fotogramas por segundo.
    /// </summary>
    [RequireComponent(typeof(MenuPausa))]
    public class MenuPausaVista : MonoBehaviour
    {
        /// <summary>Iconos de una opción: estado normal ("A") y seleccionado ("B").</summary>
        [Serializable]
        public class IconosOpcion
        {
            public OpcionMenuPausa opcion;

            [Tooltip("Icono con la opción sin seleccionar (archivos terminados en A).")]
            public Sprite normal;

            [Tooltip("Icono con la opción seleccionada (terminados en B). En Bolsa y Guardar, la versión masculina (bagBm / saveBm).")]
            public Sprite seleccionado;

            [Tooltip("Solo Bolsa y Guardar: icono seleccionado cuando el jugador es chica (bagBf / saveBf).")]
            public Sprite seleccionadoFemenino;
        }

        // Medidas del original (Script.rb), en píxeles de la pantalla de 512x384.
        private const float AnchoPanel = 200f;
        private const float MargenPanel = 4f;
        private const float AlturaBorde = 12f;
        private const float AlturaExtraPanel = 24f;
        private const float SeparacionOpciones = 48f;
        private const float SelectorX = 8f;
        private const float SelectorY = 10f;
        private const float IconoX = 39f;
        private const float IconoY = 36f;
        private const float TextoX = 72f;
        private const float TextoY = 26f;
        private const float AnchoTexto = 128f;
        private const float AlturaTexto = 32f;

        // Animación del icono seleccionado (método update del original).
        private const float IncrementoZoom = 0.033f;
        private const float GradosPorFrame = 0.5f;

        [Header("Referencias (se buscan en este mismo GameObject si se dejan vacías)")]
        [SerializeField] private MenuPausa menu;
        [SerializeField] private EstadoJugadorMenu estadoJugador;

        [Header("Fondo del panel (Graphics\\Pictures\\DP Pause Menu)")]
        [SerializeField] private Sprite bgTop;
        [SerializeField] private Sprite bgMid;
        [SerializeField] private Sprite bgBtm;

        [Header("Selector")]
        [SerializeField] private Sprite selector;

        [Header("Iconos de cada opción")]
        [SerializeField] private List<IconosOpcion> iconos = new List<IconosOpcion>();

        [Header("Texto")]
        [Tooltip("Tipografía del texto. Si se deja vacía se usa Arial, que no es la del original.")]
        [SerializeField] private Font fuente;
        [Tooltip("Tamaño estimado; ajústalo comparando con el original.")]
        [SerializeField] private int tamanoFuente = 29;
        [SerializeField] private Color colorTexto = new Color32(250, 250, 250, 255);
        [SerializeField] private Color colorSombra = new Color32(75, 75, 75, 255);
        [Tooltip("Desplazamiento de la sombra en píxeles (derecha, abajo).")]
        [SerializeField] private Vector2 distanciaSombra = new Vector2(2f, -2f);
        [Tooltip("Ajuste fino de la posición del texto (x a la derecha, y hacia abajo).")]
        [SerializeField] private Vector2 desplazamientoTexto = Vector2.zero;

        [Header("Pantalla")]
        [SerializeField] private Vector2 resolucionReferencia = new Vector2(512f, 384f);
        [SerializeField] private int ordenCanvas = 100;
        [Tooltip("Fotogramas por segundo a los que se anima el icono (el original va a 40).")]
        [SerializeField] private float fotogramasPorSegundo = 40f;

        private readonly Dictionary<OpcionMenuPausa, IconosOpcion> iconosPorOpcion =
            new Dictionary<OpcionMenuPausa, IconosOpcion>();

        private GameObject canvasObjeto;
        private RectTransform canvasRect;
        private RectTransform panel;
        private RectTransform rectSelector;
        private Image[] imagenesIconos;
        private Font fuenteEfectiva;

        // Estado de la animación del icono seleccionado.
        private int indiceAnimado;
        private int escalando = -1;   // -1 = terminado (equivale a nil en el original)
        private int contador;
        private float zoomActual = 1f;
        private float anguloActual;
        private float acumulador;

        /// <summary>Tipografía en uso (la asignada o Arial). Las pantallas de los submenús la reutilizan.</summary>
        public Font FuenteEfectiva => fuenteEfectiva;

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

            if (menu == null)
            {
                Debug.LogError("[MenuPausaVista] No se encuentra el componente MenuPausa. Ponlo en este mismo GameObject o asígnalo en el Inspector.", this);
                enabled = false;
                return;
            }

            PrepararSprites();

            if (fuente != null)
            {
                fuenteEfectiva = fuente;
            }
            else
            {
                Debug.LogWarning("[MenuPausaVista] No hay fuente asignada; se usa Arial. Asigna la tipografía del juego en el campo Fuente.", this);
                fuenteEfectiva = Font.CreateDynamicFontFromOSFont("Arial", tamanoFuente);
            }
        }

        private void OnDestroy()
        {
            if (canvasObjeto != null)
            {
                Destroy(canvasObjeto);
            }
        }

        private void OnEnable()
        {
            if (menu == null)
            {
                return;
            }

            menu.Abierto += AlAbrir;
            menu.Cerrado += AlCerrar;
            menu.CursorMovido += AlMoverCursor;
        }

        private void OnDisable()
        {
            if (menu == null)
            {
                return;
            }

            menu.Abierto -= AlAbrir;
            menu.Cerrado -= AlCerrar;
            menu.CursorMovido -= AlMoverCursor;

            if (canvasObjeto != null)
            {
                canvasObjeto.SetActive(false);
            }
        }

        private void Update()
        {
            if (!menu.EstaAbierto || panel == null)
            {
                return;
            }

            // La animación avanza en pasos fijos (fotogramas del original), no según el frame de Unity.
            float paso = 1f / Mathf.Max(1f, fotogramasPorSegundo);
            acumulador += Time.unscaledDeltaTime;

            if (acumulador > paso * 10f)
            {
                acumulador = paso * 10f;
            }

            while (acumulador >= paso)
            {
                acumulador -= paso;
                PasoAnimacion();
            }
        }

        // ---------------------------------------------------------------- eventos del menú

        private void AlAbrir()
        {
            // El Canvas se crea al abrir por primera vez, y se vuelve a crear si una
            // carga de escena lo destruyó (por ejemplo, con un personaje que persiste entre escenas).
            if (canvasObjeto == null)
            {
                CrearCanvas();
            }

            ConstruirPanel(menu.Opciones, menu.IndiceSeleccionado);
            canvasObjeto.SetActive(true);
            ReiniciarAnimacion(menu.IndiceSeleccionado);
        }

        private void AlCerrar()
        {
            if (canvasObjeto != null)
            {
                canvasObjeto.SetActive(false);
            }
        }

        private void AlMoverCursor(int anterior, int nuevo)
        {
            if (panel == null || imagenesIconos == null)
            {
                return;
            }

            // Igual que el original: la opción anterior vuelve a su icono normal, sin giro ni zoom,
            // la nueva pasa al icono seleccionado y el selector salta a su fila.
            AsignarIcono(anterior, false);
            RestablecerTransformacion(anterior);

            AsignarIcono(nuevo, true);
            RestablecerTransformacion(nuevo);

            rectSelector.anchoredPosition = new Vector2(SelectorX, -(SelectorY + SeparacionOpciones * nuevo));

            ReiniciarAnimacion(nuevo);
        }

        // ---------------------------------------------------------------- construcción

        private void CrearCanvas()
        {
            // Se crea en la raíz de la escena, no dentro del personaje: así no le afectan su
            // posición, escala ni giro (por ejemplo, si el personaje se voltea cambiando su escala).
            canvasObjeto = new GameObject("MenuPausa_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));

            Canvas canvas = canvasObjeto.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = ordenCanvas;

            CanvasScaler escalador = canvasObjeto.GetComponent<CanvasScaler>();
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = resolucionReferencia;
            escalador.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            canvasRect = (RectTransform)canvasObjeto.transform;
        }

        private void ConstruirPanel(IReadOnlyList<OpcionVisible> opciones, int seleccionada)
        {
            if (panel != null)
            {
                Destroy(panel.gameObject);
            }

            int total = opciones.Count;
            float alturaMedio = SeparacionOpciones * total;
            float alturaPanel = AlturaExtraPanel + alturaMedio;

            // Panel pegado a la esquina superior derecha: la distancia de 4 px al borde es la misma
            // que en el original, donde el panel empieza en x = ancho de pantalla - 204.
            panel = CrearRect("Panel", canvasRect);
            panel.anchorMin = new Vector2(1f, 1f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(1f, 1f);
            panel.anchoredPosition = new Vector2(-MargenPanel, -MargenPanel);
            panel.sizeDelta = new Vector2(AnchoPanel, alturaPanel);
            panel.gameObject.AddComponent<RectMask2D>();   // el original recorta todo a su "viewport" de 200 px

            Vector2 arribaIzquierda = new Vector2(0f, 1f);

            // Orden de dibujo del original: fondo, textos, iconos y, por encima, el selector.
            CrearImagen("bgTop", bgTop, arribaIzquierda, 0f, 0f, TamanoDe(bgTop));

            // bgMid es una tira de 1 px de alto que el original estira en vertical (zoom_y).
            Vector2 tamanoMedio = bgMid != null
                ? new Vector2(bgMid.rect.width, bgMid.rect.height * alturaMedio)
                : Vector2.zero;
            CrearImagen("bgMid", bgMid, arribaIzquierda, 0f, AlturaBorde, tamanoMedio);

            CrearImagen("bgBtm", bgBtm, arribaIzquierda, 0f, AlturaBorde + alturaMedio, TamanoDe(bgBtm));

            for (int i = 0; i < total; i++)
            {
                CrearTexto(i, opciones[i].Etiqueta);
            }

            imagenesIconos = new Image[total];
            for (int i = 0; i < total; i++)
            {
                Sprite sprite = ObtenerIcono(opciones[i].Opcion, i == seleccionada);
                imagenesIconos[i] = CrearImagen(
                    "Icono_" + opciones[i].Opcion,
                    sprite,
                    new Vector2(0.5f, 0.5f),   // el original centra el origen del icono (center_origins)
                    IconoX,
                    IconoY + SeparacionOpciones * i,
                    TamanoDe(sprite));
            }

            Image imagenSelector = CrearImagen(
                "Selector",
                selector,
                arribaIzquierda,
                SelectorX,
                SelectorY + SeparacionOpciones * seleccionada,
                TamanoDe(selector));
            rectSelector = imagenSelector.rectTransform;
        }

        private static RectTransform CrearRect(string nombre, Transform padre)
        {
            GameObject objeto = new GameObject(nombre, typeof(RectTransform));
            objeto.transform.SetParent(padre, false);
            return (RectTransform)objeto.transform;
        }

        /// <summary>Coloca un elemento respecto a la esquina superior izquierda del panel (y hacia abajo, como en RPG Maker).</summary>
        private static void Colocar(RectTransform rect, Vector2 pivote, float x, float y, Vector2 tamano)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = pivote;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = tamano;
        }

        private static Vector2 TamanoDe(Sprite sprite)
        {
            // Tamaño real del PNG en píxeles; no se deforma ni depende de los "Pixels Per Unit".
            return sprite != null ? sprite.rect.size : Vector2.zero;
        }

        private Image CrearImagen(string nombre, Sprite sprite, Vector2 pivote, float x, float y, Vector2 tamano)
        {
            RectTransform rect = CrearRect(nombre, panel);
            Colocar(rect, pivote, x, y, tamano);

            Image imagen = rect.gameObject.AddComponent<Image>();
            imagen.sprite = sprite;
            imagen.raycastTarget = false;
            imagen.enabled = sprite != null;
            return imagen;
        }

        private void CrearTexto(int indice, string contenido)
        {
            RectTransform rect = CrearRect("Texto_" + indice, panel);
            Colocar(
                rect,
                new Vector2(0f, 1f),
                TextoX + desplazamientoTexto.x,
                TextoY + SeparacionOpciones * indice + desplazamientoTexto.y,
                new Vector2(AnchoTexto, AlturaTexto));

            Text texto = rect.gameObject.AddComponent<Text>();
            texto.font = fuenteEfectiva;
            texto.fontSize = tamanoFuente;
            texto.color = colorTexto;
            texto.text = contenido;
            texto.alignment = TextAnchor.UpperLeft;
            texto.horizontalOverflow = HorizontalWrapMode.Overflow;
            texto.verticalOverflow = VerticalWrapMode.Overflow;
            texto.supportRichText = false;
            texto.raycastTarget = false;

            Shadow sombra = rect.gameObject.AddComponent<Shadow>();
            sombra.effectColor = colorSombra;
            sombra.effectDistance = distanciaSombra;
            sombra.useGraphicAlpha = false;
        }

        // ---------------------------------------------------------------- iconos

        private Sprite ObtenerIcono(OpcionMenuPausa opcion, bool seleccionado)
        {
            IconosOpcion definicion;
            if (!iconosPorOpcion.TryGetValue(opcion, out definicion) || definicion == null)
            {
                return null;
            }

            if (!seleccionado)
            {
                return definicion.normal;
            }

            // Original: path[$player.gender] -> [versión chico, versión chica].
            bool esMujer = estadoJugador != null && estadoJugador.JugadorEsMujer;
            if (esMujer && definicion.seleccionadoFemenino != null)
            {
                return definicion.seleccionadoFemenino;
            }

            return definicion.seleccionado;
        }

        private void AsignarIcono(int indice, bool seleccionado)
        {
            if (indice < 0 || indice >= imagenesIconos.Length)
            {
                return;
            }

            Sprite sprite = ObtenerIcono(menu.Opciones[indice].Opcion, seleccionado);
            Image imagen = imagenesIconos[indice];
            imagen.sprite = sprite;
            imagen.rectTransform.sizeDelta = TamanoDe(sprite);
            imagen.enabled = sprite != null;
        }

        private void RestablecerTransformacion(int indice)
        {
            if (indice < 0 || indice >= imagenesIconos.Length)
            {
                return;
            }

            RectTransform rect = imagenesIconos[indice].rectTransform;
            rect.localScale = Vector3.one;
            rect.localEulerAngles = Vector3.zero;
        }

        // ---------------------------------------------------------------- animación

        /// <summary>Equivale a @scaling = 0, @i = 0 y angle = 0 en el original.</summary>
        private void ReiniciarAnimacion(int indice)
        {
            indiceAnimado = indice;
            escalando = 0;
            contador = 0;
            zoomActual = 1f;
            anguloActual = 0f;
        }

        /// <summary>
        /// Un fotograma del método update del original sobre el icono seleccionado:
        /// primero un pulso de zoom y después un bamboleo que se repite cada 96 fotogramas.
        /// </summary>
        private void PasoAnimacion()
        {
            if (imagenesIconos == null || indiceAnimado < 0 || indiceAnimado >= imagenesIconos.Length)
            {
                return;
            }

            if (escalando >= 0)
            {
                escalando++;

                if (escalando >= 1 && escalando <= 6)
                {
                    zoomActual += IncrementoZoom;
                }
                else if (escalando >= 12 && escalando <= 18)
                {
                    zoomActual -= IncrementoZoom;
                }

                if (escalando == 18)
                {
                    escalando = -1;
                }
            }
            else
            {
                contador++;

                if (contador >= 1 && contador <= 48)
                {
                    anguloActual -= GradosPorFrame;
                }
                else if (contador >= 49 && contador <= 96)
                {
                    anguloActual += GradosPorFrame;
                }

                if (contador == 96)
                {
                    contador = 0;
                }
            }

            RectTransform rect = imagenesIconos[indiceAnimado].rectTransform;
            rect.localScale = new Vector3(zoomActual, zoomActual, 1f);
            rect.localEulerAngles = new Vector3(0f, 0f, anguloActual);
        }

        // ---------------------------------------------------------------- preparación de sprites

        private void PrepararSprites()
        {
            iconosPorOpcion.Clear();

            PrepararSprite(bgTop);
            PrepararSprite(bgMid);
            PrepararSprite(bgBtm);
            PrepararSprite(selector);

            if (bgMid != null && !Mathf.Approximately(bgMid.rect.height, 1f))
            {
                Debug.LogWarning("[MenuPausaVista] bgMid debería ser una tira de 1 px de alto (el original la estira en vertical). Mide " + bgMid.rect.height + " px, así que el panel puede verse mal.", this);
            }

            for (int i = 0; i < iconos.Count; i++)
            {
                IconosOpcion definicion = iconos[i];
                if (definicion == null)
                {
                    continue;
                }

                iconosPorOpcion[definicion.opcion] = definicion;
                PrepararSprite(definicion.normal);
                PrepararSprite(definicion.seleccionado);
                PrepararSprite(definicion.seleccionadoFemenino);
            }

            foreach (OpcionMenuPausa opcion in Enum.GetValues(typeof(OpcionMenuPausa)))
            {
                if (!iconosPorOpcion.ContainsKey(opcion))
                {
                    Debug.LogWarning("[MenuPausaVista] Faltan los iconos de la opción " + opcion + ". Esa opción se verá sin icono.", this);
                }
            }

            if (bgTop == null || bgMid == null || bgBtm == null || selector == null)
            {
                Debug.LogWarning("[MenuPausaVista] Falta algún sprite del fondo o del selector. Usa 'Autocompletar sprites' en el menú del componente (los tres puntos).", this);
            }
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
        // Rellena los sprites y la fuente buscándolos por su nombre en todo el proyecto y deja
        // los PNG listos para pixel-art (Sprite único, filtro Point, sin compresión).
        // Se ejecuta solo al añadir el componente. Para repetirlo: botón de los tres puntos del
        // componente > "Autocompletar sprites y fuente por nombre".

        private void Reset()
        {
            AutocompletarRecursos();
        }

        [ContextMenu("Autocompletar sprites y fuente por nombre")]
        private void AutocompletarRecursos()
        {
            if (fuente == null)
            {
                fuente = BuscarFuente("power green");

                if (fuente == null)
                {
                    Debug.LogWarning("[MenuPausaVista] No se encontró la tipografía 'power green'. Arrastra la que quieras al campo Fuente.");
                }
            }

            bgTop = BuscarSprite("bgTop");
            bgMid = BuscarSprite("bgMid");
            bgBtm = BuscarSprite("bgBtm");
            selector = BuscarSprite("selector");

            iconos = new List<IconosOpcion>
            {
                CrearIconos(OpcionMenuPausa.Pokedex, "pokedexA", "pokedexB", null),
                CrearIconos(OpcionMenuPausa.Pokemon, "pokemonA", "pokemonB", null),
                CrearIconos(OpcionMenuPausa.Bolsa, "bagA", "bagBm", "bagBf"),
                CrearIconos(OpcionMenuPausa.TarjetaEntrenador, "playercardA", "playercardB", null),
                CrearIconos(OpcionMenuPausa.Guardar, "saveA", "saveBm", "saveBf"),
                CrearIconos(OpcionMenuPausa.Opciones, "optionsA", "optionsB", null),
                CrearIconos(OpcionMenuPausa.Salir, "exitA", "exitB", null)
            };

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("[MenuPausaVista] Recursos autocompletados. Revisa en el Inspector que no quede ningún hueco vacío (mira los avisos de la consola).", this);
        }

        private static Font BuscarFuente(string nombre)
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets(nombre + " t:Font");

            for (int i = 0; i < guids.Length; i++)
            {
                string ruta = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                string nombreArchivo = System.IO.Path.GetFileNameWithoutExtension(ruta);

                if (string.Equals(nombreArchivo, nombre, StringComparison.OrdinalIgnoreCase))
                {
                    return UnityEditor.AssetDatabase.LoadAssetAtPath<Font>(ruta);
                }
            }

            return null;
        }

        private static IconosOpcion CrearIconos(OpcionMenuPausa opcion, string normal, string seleccionado, string femenino)
        {
            IconosOpcion resultado = new IconosOpcion();
            resultado.opcion = opcion;
            resultado.normal = BuscarSprite(normal);
            resultado.seleccionado = BuscarSprite(seleccionado);
            resultado.seleccionadoFemenino = femenino != null ? BuscarSprite(femenino) : null;
            return resultado;
        }

        private static Sprite BuscarSprite(string nombre)
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets(nombre);
            string mejorRuta = null;

            for (int i = 0; i < guids.Length; i++)
            {
                string ruta = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);

                if (!ruta.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string nombreArchivo = System.IO.Path.GetFileNameWithoutExtension(ruta);
                if (!string.Equals(nombreArchivo, nombre, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                bool enCarpetaDelMenu = ruta.IndexOf("DP Pause Menu", StringComparison.OrdinalIgnoreCase) >= 0;
                if (mejorRuta == null || enCarpetaDelMenu)
                {
                    mejorRuta = ruta;
                }
            }

            if (mejorRuta == null)
            {
                Debug.LogWarning("[MenuPausaVista] No se encontró ningún PNG llamado '" + nombre + "' en el proyecto.");
                return null;
            }

            ConfigurarImportacion(mejorRuta);
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(mejorRuta);
        }

        private static void ConfigurarImportacion(string ruta)
        {
            UnityEditor.TextureImporter importador = UnityEditor.AssetImporter.GetAtPath(ruta) as UnityEditor.TextureImporter;
            if (importador == null)
            {
                return;
            }

            bool cambiado = false;

            if (importador.textureType != UnityEditor.TextureImporterType.Sprite)
            {
                importador.textureType = UnityEditor.TextureImporterType.Sprite;
                cambiado = true;
            }

            if (importador.spriteImportMode != UnityEditor.SpriteImportMode.Single)
            {
                importador.spriteImportMode = UnityEditor.SpriteImportMode.Single;
                cambiado = true;
            }

            if (importador.filterMode != FilterMode.Point)
            {
                importador.filterMode = FilterMode.Point;
                cambiado = true;
            }

            if (importador.textureCompression != UnityEditor.TextureImporterCompression.Uncompressed)
            {
                importador.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
                cambiado = true;
            }

            if (importador.mipmapEnabled)
            {
                importador.mipmapEnabled = false;
                cambiado = true;
            }

            if (!importador.alphaIsTransparency)
            {
                importador.alphaIsTransparency = true;
                cambiado = true;
            }

            if (cambiado)
            {
                importador.SaveAndReimport();
            }
        }
#endif
    }
}
