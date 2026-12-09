#if UNITY_EDITOR
using System;
using UnityEngine;

namespace PokemonAnil.UI
{
    /// <summary>
    /// Ayudas solo para el editor: buscan sprites y tipografías por nombre en el proyecto y dejan
    /// los PNG listos para pixel-art (Sprite único, filtro Point, sin compresión).
    /// Las usan los submenús (de momento, la tarjeta de entrenador).
    /// </summary>
    public static class RecursosEditorMenu
    {
        /// <summary>
        /// Busca un PNG por nombre exacto. Si se indica <paramref name="carpeta"/>, solo vale
        /// un PNG cuya ruta contenga esa carpeta (p. ej. "Trainer Card"): nombres genéricos como
        /// "bg" o "card" existen en muchas carpetas del juego.
        /// </summary>
        public static Sprite BuscarSprite(string nombre, string carpeta, string etiquetaLog)
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets(nombre);
            string fragmento = string.IsNullOrEmpty(carpeta) ? null : "/" + carpeta + "/";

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

                if (fragmento != null && ruta.IndexOf(fragmento, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                ConfigurarImportacion(ruta);
                return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
            }

            Debug.LogWarning("[" + etiquetaLog + "] No se encontró ningún PNG llamado '" + nombre + "'"
                + (carpeta != null ? " dentro de una carpeta '" + carpeta + "'" : string.Empty) + ".");
            return null;
        }

        public static Font BuscarFuente(string nombre)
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
    }
}
#endif
