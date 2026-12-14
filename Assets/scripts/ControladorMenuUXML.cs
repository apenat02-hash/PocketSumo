using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class ControladorMenuUXML : MonoBehaviour
{
    public string nombreEscenaPueblo = "SampleScene";

    private void OnEnable()
    {
        UIDocument uiDocument = GetComponent<UIDocument>();
        VisualElement root = uiDocument.rootVisualElement;

        // 1. Buscamos las dos pantallas (contenedores)
        VisualElement contenedorPrincipal = root.Q<VisualElement>("ContenedorPrincipal");
        VisualElement contenedorConfig = root.Q<VisualElement>("ContenedorConfig");

        // 2. Buscamos todos los botones
        Button botonJugar = root.Q<Button>("btnJugar");
        Button botonSalir = root.Q<Button>("btnSalir");
        Button botonConfig = root.Q<Button>("btnConfig");
        Button botonVolver = root.Q<Button>("btnVolver");

        // 3. Buscamos los controles de ajustes
        Slider sliderVolumen = root.Q<Slider>("sliderVolumen");
        Toggle togglePantalla = root.Q<Toggle>("togglePantalla");

        // --- BOTONES DEL MENÚ PRINCIPAL ---
        if (botonJugar != null)
        {
            botonJugar.clicked += () => SceneManager.LoadScene(nombreEscenaPueblo);
        }

        if (botonSalir != null)
        {
            botonSalir.clicked += () => 
            {
                Debug.Log("Cerrando Pocket Sumo...");
                Application.Quit();
            };
        }

        // Al pulsar Configuración: ocultamos el menú principal y mostramos los ajustes
        if (botonConfig != null)
        {
            botonConfig.clicked += () => 
            {
                contenedorPrincipal.style.display = DisplayStyle.None;
                contenedorConfig.style.display = DisplayStyle.Flex;
            };
        }

        // --- CONTROLES DE CONFIGURACIÓN ---
        // Al pulsar Volver: hacemos justo lo contrario
        if (botonVolver != null)
        {
            botonVolver.clicked += () => 
            {
                contenedorConfig.style.display = DisplayStyle.None;
                contenedorPrincipal.style.display = DisplayStyle.Flex;
            };
        }

        // Al mover la barra de volumen: cambiamos el volumen global de Unity (0 a 1)
        if (sliderVolumen != null)
        {
            sliderVolumen.RegisterValueChangedCallback(evento => 
            {
                AudioListener.volume = evento.newValue;
            });
        }

        // Al marcar/desmarcar la casilla: activamos o quitamos la pantalla completa
        if (togglePantalla != null)
        {
            togglePantalla.RegisterValueChangedCallback(evento => 
            {
                Screen.fullScreen = evento.newValue;
            });
        }
    }
}
