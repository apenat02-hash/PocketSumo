
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

[Serializable]
public class PocketSumoMapJsonRoot
{
    public PocketSumoMapData mapData;
}

[Serializable]
public class PocketSumoMapData
{
    public int map_id;
    public string map_name;
    public int tileset_id;
    public int width;
    public int height;
    public int[] data;
}

public static class MapJsonInspector
{
    private const string JsonPath =
        "Assets/External/PokemonAnil_Referencia/Mapas/Map003.json";

    private static readonly string[] AutotileNames =
    {
        "catarata",
        "agua",
        "florAmarilla",
        "florAmarillaGrande",
        "florAmarillaGrandeTop",
        "florLilaGrande",
        "florLilaGrandeTop"
    };

    [MenuItem("PocketSumo/Analizar Map003 JSON")]
    public static void AnalyzeMap()
    {
        TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);

        if (json == null)
        {
            Debug.LogError("No se encuentra Map003.json en: " + JsonPath);
            return;
        }

        try
        {
            PocketSumoMapJsonRoot root =
                JsonUtility.FromJson<PocketSumoMapJsonRoot>(json.text);

            if (root == null || root.mapData == null)
            {
                Debug.LogError("No se ha podido leer la sección mapData.");
                return;
            }

            PocketSumoMapData map = root.mapData;

            if (map.data == null)
            {
                Debug.LogError("No se ha encontrado el array data.");
                return;
            }

            int expected = map.width * map.height * 3;
            int empty = 0;
            int autotiles = 0;
            int regularTiles = 0;
            int other = 0;
            int invalid = 0;

            int[] slotCounts = new int[7];
            HashSet<int> uniqueIds = new HashSet<int>();

            foreach (int id in map.data)
            {
                uniqueIds.Add(id);

                if (id == 0)
                {
                    empty++;
                }
                else if (id >= 48 && id <= 383)
                {
                    autotiles++;
                    int slot = id / 48 - 1;

                    if (slot >= 0 && slot < 7)
                        slotCounts[slot]++;
                }
                else if (id >= 384)
                {
                    regularTiles++;

                    // El metadato exportado tiene 6224 entradas.
                    if (id >= 6224)
                        invalid++;
                }
                else
                {
                    other++;
                    invalid++;
                }
            }

            StringBuilder report = new StringBuilder();

            report.AppendLine("====== ANÁLISIS MAP003 ======");
            report.AppendLine("Mapa: " + map.map_name);
            report.AppendLine("ID: " + map.map_id);
            report.AppendLine("Tileset ID: " + map.tileset_id);
            report.AppendLine("Dimensiones: " + map.width + " x " + map.height);
            report.AppendLine("Datos encontrados: " + map.data.Length);
            report.AppendLine("Datos esperados para 3 capas: " + expected);
            report.AppendLine("ID de tiles únicos: " + uniqueIds.Count);
            report.AppendLine();
            report.AppendLine("Casillas vacías: " + empty);
            report.AppendLine("Autotiles: " + autotiles);
            report.AppendLine("Tiles normales: " + regularTiles);
            report.AppendLine("Otros ID: " + other);
            report.AppendLine("ID fuera del rango esperado: " + invalid);
            report.AppendLine();
            report.AppendLine("--- AUTOTILES UTILIZADOS ---");

            for (int i = 0; i < 7; i++)
            {
                report.AppendLine(
                    "Slot " + i + " - " + AutotileNames[i] +
                    ": " + slotCounts[i]);
            }

            if (map.data.Length != expected)
                report.AppendLine("AVISO: la cantidad de datos no coincide con 3 capas.");
            else
                report.AppendLine("Correcto: cantidad de datos compatible con 3 capas.");

            Debug.Log(report.ToString(), json);
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al analizar Map003.json:\n" + ex);
        }
    }
}
