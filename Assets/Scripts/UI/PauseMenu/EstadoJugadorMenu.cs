using UnityEngine;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Datos del jugador que necesita el menú de pausa para decidir qué opciones mostrar
    /// y qué iconos usar.
    ///
    /// Tal como está, trae valores editables en el Inspector para poder probar el menú.
    /// Para conectarlo con los datos reales de tu juego, crea una clase que herede de esta
    /// y sobrescribe las propiedades; después úsala en lugar de este componente.
    /// </summary>
    public class EstadoJugadorMenu : MonoBehaviour
    {
        [Header("Valores de prueba (se ignoran si una subclase sobrescribe las propiedades)")]
        [SerializeField] private bool tienePokedex = true;
        [Min(0)] [SerializeField] private int pokemonEnEquipo = 1;
        [SerializeField] private string nombreJugador = "Jugador";
        [SerializeField] private bool jugadorEsMujer;

        /// <summary>Original: $player.has_pokedex.</summary>
        public virtual bool TienePokedex => tienePokedex;

        /// <summary>Original: $player.party.size.</summary>
        public virtual int PokemonEnEquipo => pokemonEnEquipo;

        /// <summary>Original: $player.name (texto de la opción de tarjeta de entrenador).</summary>
        public virtual string NombreJugador => nombreJugador;

        /// <summary>
        /// Original: $player.gender (0 = chico, 1 = chica). Decide el icono seleccionado de
        /// Bolsa y Guardar (versión "Bm" o "Bf").
        /// </summary>
        public virtual bool JugadorEsMujer => jugadorEsMujer;
    }
}
