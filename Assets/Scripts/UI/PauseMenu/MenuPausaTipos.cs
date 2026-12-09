using System;
using UnityEngine;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Identifica cada opción del menú de pausa. Sirve para conectar los submenús
    /// (fase 4) sin depender del texto ni de la posición de la opción.
    /// </summary>
    public enum OpcionMenuPausa
    {
        Pokedex,
        Pokemon,
        Bolsa,
        TarjetaEntrenador,
        Guardar,
        Opciones,
        Salir
    }

    /// <summary>Condición que debe cumplirse para que una opción aparezca en el menú.</summary>
    public enum CondicionOpcion
    {
        /// <summary>La opción se muestra siempre.</summary>
        Siempre,

        /// <summary>Original: $player.has_pokedex.</summary>
        RequierePokedex,

        /// <summary>Original: $player.party.size &gt; 0.</summary>
        RequiereEquipo
    }

    /// <summary>
    /// Definición (editable en el Inspector) de una opción del menú:
    /// qué opción es, cómo se llama y cuándo aparece.
    /// </summary>
    [Serializable]
    public class DefinicionOpcion
    {
        [SerializeField] private OpcionMenuPausa opcion;
        [SerializeField] private string etiqueta;
        [SerializeField] private CondicionOpcion condicion;

        [Tooltip("Si está activo, el texto mostrado es el nombre del jugador (como la tarjeta de entrenador del original).")]
        [SerializeField] private bool usarNombreJugador;

        public DefinicionOpcion() { }

        public DefinicionOpcion(OpcionMenuPausa opcion, string etiqueta, CondicionOpcion condicion, bool usarNombreJugador = false)
        {
            this.opcion = opcion;
            this.etiqueta = etiqueta;
            this.condicion = condicion;
            this.usarNombreJugador = usarNombreJugador;
        }

        public OpcionMenuPausa Opcion => opcion;
        public string Etiqueta => etiqueta;
        public CondicionOpcion Condicion => condicion;
        public bool UsarNombreJugador => usarNombreJugador;
    }

    /// <summary>
    /// Opción ya resuelta para la apertura actual del menú: pasó su condición
    /// y tiene su texto final. Es lo que leerá la parte visual en la fase siguiente.
    /// </summary>
    public readonly struct OpcionVisible
    {
        public readonly OpcionMenuPausa Opcion;
        public readonly string Etiqueta;

        public OpcionVisible(OpcionMenuPausa opcion, string etiqueta)
        {
            Opcion = opcion;
            Etiqueta = etiqueta;
        }
    }
}
