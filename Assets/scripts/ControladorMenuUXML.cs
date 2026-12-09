using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements; // Obligatorio para controlar el UXML

public class ControladorMenuUXML : MonoBehaviour
{
    // Aquí escribirás en el Inspector el nombre exacto de la escena del pueblo (ej. SampleScene)
    public string nombreEscenaPueblo = "SampleScene";

    private void OnEnable()
    {
        // 1. Obtenemos el componente UI Document de este objeto
        UIDocument uiDocument = GetComponent<UIDocument>();
        VisualElement root = uiDocument.rootVisualElement;

        // 2. Buscamos los botones usando los nombres exactos de tu captura
        Button botonJugar = root.Q<Button>("btnJugar");
        Button botonSalir = root.Q<Button>("btnSalir");

        // 3. Conectamos el botón Jugar para que cargue el pueblo
        if (botonJugar != null)
        {
            botonJugar.clicked += () => SceneManager.LoadScene(nombreEscenaPueblo);
        }

        // 4. Conectamos el botón Salir para cerrar el juego
        if (botonSalir != null)
        {
            botonSalir.clicked += () => 
            {
                Debug.Log("Cerrando Pocket Sumo...");
                Application.Quit();
            };
        }
    }
}
