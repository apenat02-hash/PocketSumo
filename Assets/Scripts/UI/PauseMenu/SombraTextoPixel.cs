using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Sombra de texto como la del original (pbDrawShadowText): el texto se dibuja tres veces en
    /// el color de sombra, desplazado 2 px a la derecha, 2 px abajo y 2 px en diagonal, y encima
    /// el texto normal. El componente Shadow de Unity solo hace la copia diagonal.
    /// Se añade por código desde <see cref="TarjetaEntrenadorVista"/>; no hace falta ponerlo a mano.
    /// </summary>
    public class SombraTextoPixel : BaseMeshEffect
    {
        private Color32 colorSombra = new Color32(160, 160, 160, 255);
        private float distancia = 2f;

        public void Configurar(Color32 color, float distanciaPixeles)
        {
            colorSombra = color;
            distancia = distanciaPixeles;

            if (graphic != null)
            {
                graphic.SetVerticesDirty();
            }
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0)
            {
                return;
            }

            List<UIVertex> original = new List<UIVertex>();
            vh.GetUIVertexStream(original);

            Vector2[] desplazamientos =
            {
                new Vector2(distancia, 0f),
                new Vector2(0f, -distancia),
                new Vector2(distancia, -distancia)
            };

            List<UIVertex> resultado = new List<UIVertex>(original.Count * (desplazamientos.Length + 1));

            for (int d = 0; d < desplazamientos.Length; d++)
            {
                for (int i = 0; i < original.Count; i++)
                {
                    UIVertex vertice = original[i];
                    vertice.position += new Vector3(desplazamientos[d].x, desplazamientos[d].y, 0f);
                    vertice.color = colorSombra;
                    resultado.Add(vertice);
                }
            }

            resultado.AddRange(original);

            vh.Clear();
            vh.AddUIVertexTriangleStream(resultado);
        }
    }
}
