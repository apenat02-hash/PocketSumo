using UnityEngine;
using UnityEngine.SceneManagement;

public class Puerta : MonoBehaviour
{
    public string escenaDestino;
    public Vector2 posicionDestino;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        DatosJuego.posicionAparicion = posicionDestino;
        DatosJuego.hayPosicion = true;
        SceneManager.LoadScene(escenaDestino);
    }
}

public static class DatosJuego
{
    public static Vector2 posicionAparicion;
    public static bool hayPosicion;
}