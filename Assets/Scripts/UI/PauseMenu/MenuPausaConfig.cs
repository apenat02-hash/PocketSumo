using System.Collections.Generic;
using UnityEngine;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Configuración del menú de pausa. Se crea desde el menú de Unity:
    /// Assets > Create > Pokemon Anil > Menu de pausa > Configuracion.
    /// Por defecto trae las opciones en el mismo orden que el menú original (plugin DP Pause Menu).
    /// </summary>
    [CreateAssetMenu(fileName = "MenuPausaConfig", menuName = "Pokemon Anil/Menu de pausa/Configuracion")]
    public class MenuPausaConfig : ScriptableObject
    {
        [Header("Opciones (orden del menú original de Pokémon Añil)")]
        [SerializeField] private List<DefinicionOpcion> opciones = CrearOpcionesOriginales();

        [Header("Repetición al mantener ↑ / ↓")]
        [Tooltip("Segundos hasta la primera repetición. Valor aproximado al de RPG Maker (23 frames a 40 fps).")]
        [Min(0f)] [SerializeField] private float retardoRepeticion = 0.575f;

        [Tooltip("Segundos entre repeticiones. Valor aproximado al de RPG Maker (6 frames a 40 fps).")]
        [Min(0.01f)] [SerializeField] private float intervaloRepeticion = 0.15f;

        public IReadOnlyList<DefinicionOpcion> Opciones => opciones;
        public float RetardoRepeticion => retardoRepeticion;
        public float IntervaloRepeticion => intervaloRepeticion;

        /// <summary>Se ejecuta al crear el asset o al usar "Reset" en el Inspector: restaura el orden original.</summary>
        private void Reset()
        {
            opciones = CrearOpcionesOriginales();
        }

        private static List<DefinicionOpcion> CrearOpcionesOriginales()
        {
            // Orden y condiciones tomados de Plugins\DP Pause Menu\Script.rb.
            return new List<DefinicionOpcion>
            {
                new DefinicionOpcion(OpcionMenuPausa.Pokedex, "Pokédex", CondicionOpcion.RequierePokedex),
                new DefinicionOpcion(OpcionMenuPausa.Pokemon, "Pokémon", CondicionOpcion.RequiereEquipo),
                new DefinicionOpcion(OpcionMenuPausa.Bolsa, "Bolsa", CondicionOpcion.Siempre),
                new DefinicionOpcion(OpcionMenuPausa.TarjetaEntrenador, "Tarjeta", CondicionOpcion.Siempre, true),
                new DefinicionOpcion(OpcionMenuPausa.Guardar, "Guardar", CondicionOpcion.Siempre),
                new DefinicionOpcion(OpcionMenuPausa.Opciones, "Opciones", CondicionOpcion.Siempre),
                new DefinicionOpcion(OpcionMenuPausa.Salir, "Salir", CondicionOpcion.Siempre)
            };
        }
    }
}
