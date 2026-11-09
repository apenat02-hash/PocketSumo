
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class MapLayerInspector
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

    [MenuItem("PocketSumo/Analizar capas de Map003")]
    public static void AnalyzeLayers()
    {
        TextAsset json =
            AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);

        if (json == null)
        {
            Debug.LogError("No se encuentra Map003.json: " + JsonPath);
            return;
        }

        PocketSumoMapJsonRoot root =
            JsonUtility.FromJson<PocketSumoMapJsonRoot>(json.text);

        if (root == null || root.mapData == null ||
            root.mapData.data == null)
        {
            Debug.LogError("No se han podido leer los datos del mapa.");
            return;
        }

        var map = root.mapData;
        int layerSize = map.width * map.height;

        if (map.data.Length != layerSize * 3)
        {
            Debug.LogError(
                "El número de datos no coincide con tres capas.");
            return;
        }

        StringBuilder report = new StringBuilder();

        report.AppendLine("====== CAPAS DE MAP003 ======");
        report.AppendLine("Mapa: " + map.map_name);
        report.AppendLine("Dimensiones: " + map.width + " x " + map.height);

        for (int layer = 0; layer < 3; layer++)
        {
            int empty = 0;
            int autotiles = 0;
            int regular = 0;

            int[] slots = new int[7];

            HashSet<int> uniqueIds = new HashSet<int>();
            HashSet<int> regularIds = new HashSet<int>();

            int start = layer * layerSize;

            for (int i = 0; i < layerSize; i++)
            {
                int id = map.data[start + i];

                uniqueIds.Add(id);

                if (id == 0)
                {
                    empty++;
                }
                else if (id >= 48 && id <= 383)
                {
                    autotiles++;

                    int slot = (id - 48) / 48;

                    if (slot >= 0 && slot < 7)
                        slots[slot]++;
                }
                else if (id >= 384)
                {
                    regular++;
                    regularIds.Add(id);
                }
            }

            report.AppendLine("");
            report.AppendLine("--- LAYER " + (layer + 1) + " ---");
            report.AppendLine("Vacíos: " + empty);
            report.AppendLine("Tiles normales: " + regular);
            report.AppendLine("Autotiles: " + autotiles);
            report.AppendLine("ID diferentes: " + uniqueIds.Count);
            report.AppendLine("Tiles normales diferentes: " + regularIds.Count);

            for (int s = 0; s < 7; s++)
            {
                if (slots[s] > 0)
                {
                    report.AppendLine(
                        AutotileNames[s] + ": " + slots[s]);
                }
            }

            List<int> ids = new List<int>(regularIds);
            ids.Sort();

            int limit = Mathf.Min(ids.Count, 20);

            report.Append("Primeros ID normales: ");

            for (int i = 0; i < limit; i++)
            {
                report.Append(ids[i]);

                if (i < limit - 1)
                    report.Append(", ");
            }

            report.AppendLine();
        }

        Debug.Log(report.ToString(), json);
    }
}