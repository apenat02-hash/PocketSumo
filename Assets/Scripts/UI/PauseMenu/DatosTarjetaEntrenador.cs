using System;
using UnityEngine;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Datos que muestra la tarjeta de entrenador. ÚNICO PUNTO DE CONEXIÓN con los datos reales.
    ///
    /// Tal como está, trae valores de prueba editables en el Inspector. Cuando existan los datos
    /// reales, crea una clase que herede de esta, sobrescribe las propiedades que quieras y
    /// úsala en lugar de este componente; la parte gráfica no hay que tocarla.
    ///
    /// El nombre y el género del jugador NO están aquí: se leen de <see cref="EstadoJugadorMenu"/>,
    /// que ya existe para el menú de pausa (así no hay dos sitios donde cambiarlos).
    ///
    /// Equivalencias con el original (013_UI_TrainerCard.rb):
    ///   IdPublico        -> $player.public_ID
    ///   Dinero           -> $player.money
    ///   PokedexCapturados / PokedexVistos -> $player.pokedex.owned_count / seen_count
    ///   TiempoJugadoSegundos -> $stats.play_time
    ///   FechaInicio      -> $PokemonGlobal.startTime
    ///   RegionActual     -> pbGetCurrentRegion(0)
    ///   TieneMedalla     -> $player.badges[numero + region * 8]
    ///   SpriteEntrenador -> sprite frontal del jugador (player_front_sprite_filename)
    /// </summary>
    public class DatosTarjetaEntrenador : MonoBehaviour
    {
        public const int MedallasPorRegion = 8;

        [Header("Valores de prueba (se ignoran si una subclase sobrescribe las propiedades)")]
        [Tooltip("Número de 5 cifras. Se muestra con ceros a la izquierda (00000 - 99999).")]
        [Range(0, 99999)] [SerializeField] private int idPublico = 12345;
        [Min(0)] [SerializeField] private int dinero = 3000;
        [Min(0)] [SerializeField] private int pokedexCapturados = 12;
        [Min(0)] [SerializeField] private int pokedexVistos = 30;
        [Min(0)] [SerializeField] private int horasJugadas = 3;
        [Range(0, 59)] [SerializeField] private int minutosJugados = 25;

        [Header("Fecha de comienzo de la partida")]
        [Range(1, 31)] [SerializeField] private int diaInicio = 1;
        [Range(1, 12)] [SerializeField] private int mesInicio = 12;
        [Min(1)] [SerializeField] private int anioInicio = 2026;

        [Header("Medallas")]
        [Tooltip("Región cuyas 8 medallas se dibujan (0 = primera fila de icon_badges).")]
        [Min(0)] [SerializeField] private int regionActual;
        [Tooltip("Medallas conseguidas en la región actual (8 casillas).")]
        [SerializeField] private bool[] medallas = new bool[MedallasPorRegion];

        [Header("Sprite del jugador (aún sin decidir)")]
        [Tooltip("Imagen frontal del jugador. Si se deja vacía, la tarjeta se ve sin él.")]
        [SerializeField] private Sprite spriteEntrenador;

        public virtual int IdPublico => idPublico;
        public virtual int Dinero => dinero;
        public virtual int PokedexCapturados => pokedexCapturados;
        public virtual int PokedexVistos => pokedexVistos;
        public virtual int TiempoJugadoSegundos => horasJugadas * 3600 + minutosJugados * 60;
        public virtual int RegionActual => regionActual;
        public virtual Sprite SpriteEntrenador => spriteEntrenador;

        public virtual DateTime FechaInicio
        {
            get
            {
                int anio = Mathf.Clamp(anioInicio, 1, 9999);
                int mes = Mathf.Clamp(mesInicio, 1, 12);
                int dia = Mathf.Clamp(diaInicio, 1, DateTime.DaysInMonth(anio, mes));
                return new DateTime(anio, mes, dia);
            }
        }

        /// <summary>
        /// ¿Tiene el jugador la medalla número <paramref name="numero"/> (0-7) de la región indicada?
        /// </summary>
        public virtual bool TieneMedalla(int region, int numero)
        {
            return region == regionActual
                && medallas != null
                && numero >= 0
                && numero < medallas.Length
                && medallas[numero];
        }

        private void OnValidate()
        {
            if (medallas == null || medallas.Length != MedallasPorRegion)
            {
                Array.Resize(ref medallas, MedallasPorRegion);
            }
        }
    }
}
