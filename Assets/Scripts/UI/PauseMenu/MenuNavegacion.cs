using System.Collections.Generic;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Lógica pura de navegación del menú de pausa (no depende de Unity):
    /// guarda las opciones visibles y cuál está seleccionada.
    /// </summary>
    public sealed class MenuNavegacion
    {
        private readonly List<OpcionVisible> opciones = new List<OpcionVisible>();

        public IReadOnlyList<OpcionVisible> Opciones => opciones;
        public int Cantidad => opciones.Count;
        public bool HayOpciones => opciones.Count > 0;
        public int IndiceSeleccionado { get; private set; }

        /// <summary>Opción seleccionada. Solo usar si <see cref="HayOpciones"/> es true.</summary>
        public OpcionVisible Seleccionada => opciones[IndiceSeleccionado];

        /// <summary>
        /// Sustituye las opciones y coloca el selector en el índice indicado.
        /// Igual que el original: si ese índice ya no existe (porque hay menos opciones
        /// que la última vez), el selector vuelve a la primera opción.
        /// </summary>
        public void Reconstruir(IEnumerable<OpcionVisible> nuevasOpciones, int indicePreferido)
        {
            opciones.Clear();
            opciones.AddRange(nuevasOpciones);

            bool indiceValido = indicePreferido >= 0 && indicePreferido < opciones.Count;
            IndiceSeleccionado = indiceValido ? indicePreferido : 0;
        }

        /// <summary>
        /// Mueve el selector (+1 abajo, -1 arriba) con vuelta circular.
        /// Devuelve true solo si el selector cambió de opción.
        /// </summary>
        public bool Mover(int paso)
        {
            if (paso == 0 || opciones.Count < 2)
            {
                return false;
            }

            int anterior = IndiceSeleccionado;
            int total = opciones.Count;
            IndiceSeleccionado = ((anterior + paso) % total + total) % total;
            return IndiceSeleccionado != anterior;
        }
    }
}
