
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// ============================================================
// MODELOS
// ============================================================

[Serializable]
public class PSMUniversalRoot
{
    public PSMUniversalMapData mapData;
    public string[] nativeLayerNames;
}

[Serializable]
public class PSMUniversalMapData
{
    public int map_id;
    public string map_name;
    public int tileset_id;
    public int width;
    public int height;
    public int[] data;
}

[Serializable]
public class PSMUniversalConfigRoot
{
    public PSMUniversalTileset[] tilesets;
}

[Serializable]
public class PSMUniversalTileset
{
    public int id;
    public string name;
    public string tileset_name;
    public string[] autotile_names;

    // Maker Studio exporta estos arrays indexados por el ID bruto del tile.
    // Se conservan también terrain_tags para el futuro sistema de hierba/encuentros.
    public int[] passages;
    public int[] priorities;
    public int[] terrain_tags;
}

[Serializable]
public class PSMNpcManifest
{
    public int mapId;
    public string mapName;
    public int mapWidth;
    public int mapHeight;
    public List<PSMNpcRecord> npcs = new List<PSMNpcRecord>();
    public List<string> missingGraphics = new List<string>();
}

[Serializable]
public class PSMNpcRecord
{
    public int eventId;
    public string eventName;
    public int mapX;
    public int mapY;
    public string characterName;
    public int direction;
    public int pattern;
    public int sheetCols;
    public int sheetRows;
    public int sourceX;
    public int sourceY;
    public int sourceWidth;
    public int sourceHeight;
    public int initialPageIndex;
    public bool importedIntoScene;
    public string spriteAssetPath;

    public int moveType;
    public int moveSpeed;
    public int moveFrequency;
    public bool walkAnime;
    public bool stepAnime;
    public bool directionFix;
    public bool through;
    public int trigger;

    public List<PSMNpcPageRecord> pages =
        new List<PSMNpcPageRecord>();
}

[Serializable]
public class PSMNpcPageRecord
{
    public int pageIndex;
    public bool hasCharacterGraphic;
    public string characterName;
    public int direction;
    public int pattern;
    public int trigger;
    public int moveType;
    public int moveSpeed;
    public int moveFrequency;
    public bool walkAnime;
    public bool stepAnime;
    public bool directionFix;
    public bool through;
    public string conditionJson;
    public string commandsJson;
    public List<string> dialogueLines = new List<string>();
}

// ============================================================
// IMPORTADOR UNIVERSAL CON COLISIONES DIRECCIONALES - V3
// Corregido: páginas de tileset ordenadas de arriba hacia abajo.
// Limpia previews ya cargados sin borrar sus archivos .unity. 
// ============================================================

public class PocketSumoMapImporter : EditorWindow
{
    private const int TileSize = 32;
    private const int TilesPerRow = 8;

    private const string DefaultOutput =
        "Assets/External/PokemonAnil_Referencia/Generated";

    private const string DefaultCharacterPath =
        "Assets/External/PokemonAnil_Referencia/Graphics/Characters";

    [SerializeField] private TextAsset mapJson;
    [SerializeField] private TextAsset configJson;

    [SerializeField] private DefaultAsset tilesetFolder;
    [SerializeField] private DefaultAsset autotileFolder;
    [SerializeField] private DefaultAsset charactersFolder;

    [SerializeField] private string outputFolder = DefaultOutput;

    [Header("Colisiones")]
    [SerializeField] private bool generateMapCollisions = true;
    [SerializeField] private bool blockMapBorders = true;
    [SerializeField] private float mapCollisionThickness = 0.08f;
    [SerializeField] private bool generateNpcCollisions = true;
    [SerializeField] private Vector2 npcColliderSize =
        new Vector2(0.55f, 0.25f);
    [SerializeField] private float npcColliderOffsetY = 0.14f;

    // Estos gráficos son elementos de mapa, no NPCs.
    private static readonly HashSet<string> ExcludedGraphics =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "objeto",
            "FlechaSalida",
            "chapoteo",
            "arbolito"
        };

    // RPG Maker XP: tabla de 48 variantes.
    private static readonly int[][] OldAutotiles =
    {
        new[]{27,28,33,34}, new[]{5,28,33,34},
        new[]{27,6,33,34}, new[]{5,6,33,34},
        new[]{27,28,33,12}, new[]{5,28,33,12},
        new[]{27,6,33,12}, new[]{5,6,33,12},

        new[]{27,28,11,34}, new[]{5,28,11,34},
        new[]{27,6,11,34}, new[]{5,6,11,34},
        new[]{27,28,11,12}, new[]{5,28,11,12},
        new[]{27,6,11,12}, new[]{5,6,11,12},

        new[]{25,26,31,32}, new[]{25,6,31,32},
        new[]{25,26,31,12}, new[]{25,6,31,12},
        new[]{15,16,21,22}, new[]{15,16,21,12},
        new[]{15,16,11,22}, new[]{15,16,11,12},

        new[]{29,30,35,36}, new[]{29,30,11,36},
        new[]{5,30,35,36}, new[]{5,30,11,36},
        new[]{39,40,45,46}, new[]{5,40,45,46},
        new[]{39,6,45,46}, new[]{5,6,45,46},

        new[]{25,30,31,36}, new[]{15,16,45,46},
        new[]{13,14,19,20}, new[]{13,14,19,12},
        new[]{17,18,23,24}, new[]{17,18,11,24},
        new[]{41,42,47,48}, new[]{5,42,47,48},

        new[]{37,38,43,44}, new[]{37,6,43,44},
        new[]{13,18,19,24}, new[]{13,14,43,44},
        new[]{37,42,43,48}, new[]{17,18,47,48},
        new[]{13,18,43,48}, new[]{1,2,7,8}
    };

    // Variante ampliada de 96 x 192.
    private static readonly int[][] NewAutotiles =
    {
        new[]{27,28,33,34}, new[]{49,50,55,56},
        new[]{51,52,57,58}, new[]{49,52,55,58},
        new[]{63,64,69,70}, new[]{65,66,71,72},
        new[]{51,52,69,70}, new[]{5,6,33,12},

        new[]{61,62,67,68}, new[]{49,50,67,68},
        new[]{53,54,59,60}, new[]{5,6,11,34},
        new[]{61,64,67,70}, new[]{5,28,11,12},
        new[]{27,6,11,12}, new[]{5,6,11,12},

        new[]{25,26,31,32}, new[]{25,6,31,32},
        new[]{25,26,31,12}, new[]{25,6,31,12},
        new[]{15,16,21,22}, new[]{15,16,21,12},
        new[]{15,16,11,22}, new[]{15,16,11,12},

        new[]{29,30,35,36}, new[]{29,30,11,36},
        new[]{5,30,35,36}, new[]{5,30,11,36},
        new[]{39,40,45,46}, new[]{5,40,45,46},
        new[]{39,6,45,46}, new[]{5,6,45,46},

        new[]{25,30,31,36}, new[]{15,16,45,46},
        new[]{13,14,19,20}, new[]{13,14,19,12},
        new[]{17,18,23,24}, new[]{17,18,11,24},
        new[]{41,42,47,48}, new[]{5,42,47,48},

        new[]{37,38,43,44}, new[]{37,6,43,44},
        new[]{13,18,19,24}, new[]{13,14,43,44},
        new[]{37,42,43,48}, new[]{17,18,47,48},
        new[]{13,18,43,48}, new[]{1,2,7,8}
    };

    [MenuItem("PocketSumo/Importador universal de mapas")]
    private static void OpenWindow()
    {
        GetWindow<PocketSumoMapImporter>("Importador PocketSumo");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField(
            "Importador universal PocketSumo",
            EditorStyles.boldLabel);

        EditorGUILayout.HelpBox(
            "Importa capas, tiles normales, autotiles y NPCs. " +
            "Genera colisiones direccionales del mapa usando passages y " +
            "priorities, y colisiones para NPCs que no atraviesan. " +
            "Guarda los datos de páginas, condiciones y diálogos.",
            MessageType.Info);

        mapJson = (TextAsset)EditorGUILayout.ObjectField(
            "JSON del mapa", mapJson, typeof(TextAsset), false);

        configJson = (TextAsset)EditorGUILayout.ObjectField(
            "Configuración de tilesets",
            configJson, typeof(TextAsset), false);

        tilesetFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Graphics/Tilesets",
            tilesetFolder, typeof(DefaultAsset), false);

        autotileFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Graphics/Autotiles",
            autotileFolder, typeof(DefaultAsset), false);

        charactersFolder = (DefaultAsset)EditorGUILayout.ObjectField(
            "Graphics/Characters",
            charactersFolder, typeof(DefaultAsset), false);

        outputFolder = EditorGUILayout.TextField(
            "Carpeta de salida", outputFolder);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Generación de colisiones",
            EditorStyles.boldLabel);

        generateMapCollisions = EditorGUILayout.Toggle(
            "Colisiones del mapa", generateMapCollisions);

        if (generateMapCollisions)
        {
            blockMapBorders = EditorGUILayout.Toggle(
                "Bloquear bordes del mapa", blockMapBorders);

            mapCollisionThickness = Mathf.Max(0.02f,
                EditorGUILayout.FloatField(
                    "Grosor de barreras", mapCollisionThickness));
        }

        generateNpcCollisions = EditorGUILayout.Toggle(
            "Colisiones de NPCs", generateNpcCollisions);

        if (generateNpcCollisions)
        {
            npcColliderSize = EditorGUILayout.Vector2Field(
                "Tamaño del collider NPC", npcColliderSize);

            npcColliderOffsetY = EditorGUILayout.FloatField(
                "Desplazamiento Y NPC", npcColliderOffsetY);
        }

        EditorGUILayout.Space(10);

        using (new EditorGUI.DisabledScope(
            mapJson == null ||
            configJson == null ||
            tilesetFolder == null ||
            autotileFolder == null ||
            charactersFolder == null))
        {
            if (GUILayout.Button(
                "Crear escena con NPCs", GUILayout.Height(35)))
            {
                CreatePreview();
            }
        }
    }

    // ========================================================
    // PROCESO PRINCIPAL
    // ========================================================

    private void CreatePreview()
    {
        Scene previousScene = SceneManager.GetActiveScene();
        Scene previewScene = default;
        bool previewCreated = false;
        bool sceneSaved = false;

        try
        {
            PSMUniversalRoot root =
                JsonUtility.FromJson<PSMUniversalRoot>(mapJson.text);

            PSMUniversalConfigRoot config =
                JsonUtility.FromJson<PSMUniversalConfigRoot>(
                    configJson.text);

            Dictionary<string, object> rawRoot =
                PSMMiniJson.Deserialize(mapJson.text)
                as Dictionary<string, object>;

            if (root == null || root.mapData == null ||
                root.mapData.data == null || rawRoot == null)
                throw new Exception("No se pudo leer el JSON del mapa.");

            PSMUniversalMapData map = root.mapData;

            if (map.width <= 0 || map.height <= 0)
                throw new Exception("Dimensiones del mapa no válidas.");

            int layerSize = checked(map.width * map.height);

            if (map.data.Length == 0 ||
                map.data.Length % layerSize != 0)
                throw new Exception(
                    "Los datos del mapa no coinciden con sus dimensiones.");

            int layerCount = map.data.Length / layerSize;

            if (layerCount < 1 || layerCount > 10)
                throw new Exception("Número de capas no válido.");

            if (config == null || config.tilesets == null)
                throw new Exception("Configuración de tilesets no válida.");

            PSMUniversalTileset tileset =
                config.tilesets.FirstOrDefault(
                    t => t != null && t.id == map.tileset_id);

            if (tileset == null)
                throw new Exception(
                    "No se encontró el tileset ID " + map.tileset_id);

            ValidateTilesetMetadata(tileset, map.data);

            string tilesetPath = AssetDatabase.GetAssetPath(tilesetFolder);
            string autotilesPath = AssetDatabase.GetAssetPath(autotileFolder);
            string charactersPath =
                AssetDatabase.GetAssetPath(charactersFolder);

            ValidateAssetFolder(tilesetPath, "Graphics/Tilesets");
            ValidateAssetFolder(autotilesPath, "Graphics/Autotiles");
            ValidateAssetFolder(charactersPath, "Graphics/Characters");

            List<string> pagePaths =
                FindTilesetPages(tilesetPath, tileset.tileset_name);

            if (pagePaths.Count == 0)
                throw new Exception(
                    "No se encontraron las imágenes del tileset " +
                    tileset.tileset_name +
                    ". Comprueba que has instalado todos los archivos " +
                    tileset.tileset_name + "_partXX.png en Graphics/Tilesets.");

            Debug.Log(
                "Orden de páginas de " + tileset.tileset_name + ": " +
                string.Join(" -> ", pagePaths.Select(
                    p => Path.GetFileName(p)).ToArray()));

            List<Texture2D> pages = LoadTilesetPages(pagePaths);

            HashSet<int> normalIds = new HashSet<int>();
            HashSet<int> autotileIds = new HashSet<int>();
            int emptyCount = 0;

            foreach (int id in map.data)
            {
                if (id == 0)
                    emptyCount++;
                else if (id >= 48 && id <= 383)
                    autotileIds.Add(id);
                else if (id >= 384)
                    normalIds.Add(id);
                else
                    throw new Exception("ID de tile desconocido: " + id);
            }

            foreach (int id in normalIds)
                ValidateNormalTileLocation(id, pages);

            // Buscar todos los autotiles utilizados.
            Dictionary<int, Texture2D> autotileTextures =
                new Dictionary<int, Texture2D>();

            foreach (int id in autotileIds)
            {
                int slot = id / 48 - 1;

                if (tileset.autotile_names == null ||
                    slot < 0 || slot >= tileset.autotile_names.Length)
                    throw new Exception(
                        "No existe el slot de autotile " + slot);

                string name = tileset.autotile_names[slot];

                if (!autotileTextures.ContainsKey(slot))
                {
                    string path = FindNamedTexture(autotilesPath, name);

                    if (string.IsNullOrEmpty(path))
                        throw new Exception(
                            "No se encontró el autotile " + name + ".png");

                    Texture2D texture = LoadPage(path);
                    ValidateAutotileFormat(texture, name);
                    autotileTextures.Add(slot, texture);
                }
            }

            // Leer eventos y preparar los datos de NPCs.
            Dictionary<string, object> mapDataRaw =
                PSMMiniJson.GetDictionary(rawRoot, "mapData");

            Dictionary<string, object> events =
                PSMMiniJson.GetDictionary(mapDataRaw, "events");

            List<PSMNpcRecord> npcRecords =
                ExtractNpcRecords(events);

            // Crear carpeta independiente. Nunca sobrescribe pruebas anteriores.
            EnsureFolder(outputFolder);

            string safeName = SanitizeName(map.map_name);

            string generatedPath = CreateUniqueFolder(
                outputFolder,
                "Map" + map.map_id + "_" +
                safeName + "_NPCPreview");

            string tilesPath = generatedPath + "/Tiles";
            string autotilesAssetPath = generatedPath + "/Autotiles";
            string npcSpritesPath = generatedPath + "/NPCSprites";
            string npcDataPath = generatedPath + "/NPCData";

            AssetDatabase.CreateFolder(generatedPath, "Tiles");
            AssetDatabase.CreateFolder(generatedPath, "Autotiles");
            AssetDatabase.CreateFolder(generatedPath, "NPCSprites");
            AssetDatabase.CreateFolder(generatedPath, "NPCData");

            // Tiles normales.
            Dictionary<int, Tile> normalTiles =
                CreateNormalTiles(
                    normalIds, pages, tilesPath,
                    tileset.tileset_name);

            // Variantes de autotiles.
            Dictionary<int, Tile> autotileAssets =
                new Dictionary<int, Tile>();

            foreach (int id in autotileIds.OrderBy(v => v))
            {
                int slot = id / 48 - 1;
                int pattern = id % 48;

                Tile tile = CreateAutotileTile(
                    id,
                    pattern,
                    autotileTextures[slot],
                    tileset.autotile_names[slot],
                    autotilesAssetPath);

                autotileAssets.Add(id, tile);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            ReloadTiles(
                normalTiles, normalIds, tilesPath, "Tile_");

            ReloadTiles(
                autotileAssets, autotileIds,
                autotilesAssetPath, "Autotile_");

            // Buscar texturas de personajes.
            Dictionary<string, string> characterImages =
                FindCharacterImages(charactersPath);

            Dictionary<string, Texture2D> loadedCharacterTextures =
                new Dictionary<string, Texture2D>(
                    StringComparer.OrdinalIgnoreCase);

            if (!EditorSceneManager
                .SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            previewScene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Additive);

            previewCreated = true;

            previewScene.name =
                "Map" + map.map_id + "_" + safeName + "_NPCPreview";

            SceneManager.SetActiveScene(previewScene);

            GameObject gridObject =
                new GameObject("Grid_Map" + map.map_id);

            Grid grid = gridObject.AddComponent<Grid>();
            grid.cellSize = Vector3.one;
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            int placedNormal = 0;
            int placedAutotiles = 0;
            int mapColliderCount = 0;
            int npcColliderCount = 0;

            // Crear las capas.
            for (int layer = 0; layer < layerCount; layer++)
            {
                string layerName =
                    GetLayerName(root.nativeLayerNames, layer);

                GameObject layerObject = new GameObject(
                    "Layer " + (layer + 1) + " - " + layerName);

                layerObject.transform.SetParent(
                    gridObject.transform, false);

                Tilemap tilemap = layerObject.AddComponent<Tilemap>();
                TilemapRenderer renderer =
                    layerObject.AddComponent<TilemapRenderer>();

                renderer.sortingOrder = layer;
                tilemap.tileAnchor =
                    new Vector3(0.5f, 0.5f, 0f);

                int start = layer * layerSize;

                for (int y = 0; y < map.height; y++)
                {
                    for (int x = 0; x < map.width; x++)
                    {
                        int id = map.data[
                            start + y * map.width + x];

                        if (id == 0)
                            continue;

                        Tile tile;

                        if (id >= 48 && id <= 383)
                        {
                            if (!autotileAssets.TryGetValue(
                                id, out tile))
                                throw new Exception(
                                    "Falta el autotile ID " + id);

                            placedAutotiles++;
                        }
                        else
                        {
                            if (!normalTiles.TryGetValue(
                                id, out tile))
                                throw new Exception(
                                    "Falta el tile normal ID " + id);

                            placedNormal++;
                        }

                        Vector3Int cell = new Vector3Int(
                            x, map.height - 1 - y, 0);

                        tilemap.SetTile(cell, tile);

                        if (tilemap.GetTile(cell) == null)
                            throw new Exception(
                                "Unity no confirmó el tile " + id +
                                " en " + cell);
                    }
                }

                tilemap.RefreshAllTiles();
                tilemap.CompressBounds();
                EditorUtility.SetDirty(tilemap);
            }

            // Barreras por bordes de celda: respetan las cuatro direcciones
            // y las prioridades de las capas de RPG Maker XP.
            if (generateMapCollisions)
            {
                mapColliderCount = CreateMapCollisionEdges(
                    gridObject.transform,
                    map.data,
                    map.width,
                    map.height,
                    layerCount,
                    tileset,
                    mapCollisionThickness,
                    blockMapBorders);
            }

            // Crear NPCs.
            GameObject npcRoot = new GameObject("NPCs_Map" + map.map_id);
            npcRoot.transform.SetParent(gridObject.transform, false);

            PSMNpcManifest manifest = new PSMNpcManifest();
            manifest.mapId = map.map_id;
            manifest.mapName = map.map_name;
            manifest.mapWidth = map.width;
            manifest.mapHeight = map.height;

            int npcImportedCount = 0;

            foreach (PSMNpcRecord npc in npcRecords)
            {
                string imagePath;

                if (!characterImages.TryGetValue(
                    npc.characterName, out imagePath))
                {
                    manifest.missingGraphics.Add(
                        npc.characterName + ".png (evento " +
                        npc.eventId + ")");

                    Debug.LogWarning(
                        "No se encontró el gráfico " +
                        npc.characterName + ".png del evento " +
                        npc.eventId);

                    manifest.npcs.Add(npc);
                    continue;
                }

                Texture2D characterTexture;

                if (!loadedCharacterTextures.TryGetValue(
                    imagePath, out characterTexture))
                {
                    characterTexture = LoadCharacterTexture(imagePath);
                    loadedCharacterTextures.Add(
                        imagePath, characterTexture);
                }

                Sprite npcSprite = CreateNpcSprite(
                    npc,
                    characterTexture,
                    npcSpritesPath);

                if (npcSprite == null)
                {
                    manifest.missingGraphics.Add(
                        npc.characterName +
                        ".png (formato de hoja no compatible)");

                    manifest.npcs.Add(npc);
                    continue;
                }

                npc.spriteAssetPath =
                    npcSpritesPath + "/" +
                    NpcSpriteFileName(npc) + ".asset";

                GameObject npcObject = new GameObject(
                    "NPC_" + npc.eventId + "_" +
                    SanitizeName(npc.eventName) + "_" +
                    SanitizeName(npc.characterName));

                npcObject.transform.SetParent(npcRoot.transform, false);

                // El pivot del sprite está en los pies.
                npcObject.transform.localPosition = new Vector3(
                    npc.mapX + 0.5f,
                    map.height - 1 - npc.mapY,
                    -0.1f);

                SpriteRenderer spriteRenderer =
                    npcObject.AddComponent<SpriteRenderer>();

                spriteRenderer.sprite = npcSprite;
                spriteRenderer.sortingOrder = 3;

                // El collider solo se crea cuando el evento no atraviesa objetos.
                if (generateNpcCollisions && !npc.through)
                {
                    BoxCollider2D npcCollider =
                        npcObject.AddComponent<BoxCollider2D>();

                    npcCollider.isTrigger = false;
                    npcCollider.size = new Vector2(
                        Mathf.Max(0.05f, npcColliderSize.x),
                        Mathf.Max(0.05f, npcColliderSize.y));

                    npcCollider.offset = new Vector2(
                        0f, npcColliderOffsetY);

                    npcColliderCount++;
                }

                npc.importedIntoScene = true;
                npcImportedCount++;

                manifest.npcs.Add(npc);
            }

            // Guardar todos los textos, páginas, condiciones y comandos.
            string manifestFileName =
                "Map" + map.map_id + "_" +
                safeName + "_NPCData.json";

            string manifestAssetPath =
                npcDataPath + "/" + manifestFileName;

            string manifestAbsolutePath =
                Path.Combine(
                    Directory.GetParent(Application.dataPath).FullName,
                    manifestAssetPath);

            File.WriteAllText(
                manifestAbsolutePath,
                JsonUtility.ToJson(manifest, true),
                new UTF8Encoding(false));

            AssetDatabase.ImportAsset(
                manifestAssetPath,
                ImportAssetOptions.ForceUpdate);

            CreateCamera(map.width, map.height);

            string scenePath =
                generatedPath + "/" +
                safeName + "_NPCPreview.unity";

            EditorSceneManager.MarkSceneDirty(previewScene);

            if (!EditorSceneManager.SaveScene(
                previewScene, scenePath))
                throw new Exception(
                    "No se pudo guardar la escena " + scenePath);

            sceneSaved = true;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Evitar que previsualizaciones importadas anteriormente
            // permanezcan cargadas y aparezcan repetidas en la Scene View.
            // Solo se cierran escenas *_NPCPreview dentro de Generated;
            // los archivos .unity anteriores permanecen guardados en disco.
            int closedPreviews = CloseOtherGeneratedPreviewScenes(
                previewScene, outputFolder);

            // Dejar activa la escena recién creada. Las escenas normales del
            // usuario permanecen abiertas y los previews antiguos se descargan.
            if (previewScene.IsValid() && previewScene.isLoaded)
                SceneManager.SetActiveScene(previewScene);

            Debug.Log(
                "PREVIEW CON NPCs CREADO\n" +
                "Mapa: " + map.map_name + " (ID " + map.map_id + ")\n" +
                "Previsualizaciones anteriores cerradas: " + closedPreviews + "\n" +
                "Tileset: " + tileset.name + "\n" +
                "Capas: " + layerCount + "\n" +
                "Tiles normales colocados: " + placedNormal + "\n" +
                "Autotiles colocados: " + placedAutotiles + "\n" +
                "NPCs encontrados en JSON: " + npcRecords.Count + "\n" +
                "NPCs creados en escena: " + npcImportedCount + "\n" +
                "Colliders del mapa: " + mapColliderCount + "\n" +
                "Colliders de NPCs: " + npcColliderCount + "\n" +
                "Gráficos pendientes: " + manifest.missingGraphics.Count + "\n" +
                "Datos de NPCs: " + manifestAssetPath + "\n" +
                "Escena: " + scenePath,
                mapJson);

            EditorUtility.DisplayDialog(
                "Preview con NPCs creado",
                "Mapa: " + map.map_name +
                "\nNPCs creados: " + npcImportedCount +
                "\nNPCs detectados: " + npcRecords.Count +
                "\nColliders del mapa: " + mapColliderCount +
                "\nColliders de NPCs: " + npcColliderCount +
                "\nGráficos pendientes: " +
                manifest.missingGraphics.Count +
                "\n\nLos datos de páginas y diálogos se han guardado en:\n" +
                manifestAssetPath +
                "\n\nTodavía no se generan zonas de encuentro de hierba, " +
                "transiciones entre mapas ni conversaciones jugables.",
                "Aceptar");
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "Error en PocketSumoMapImporter:\n" + ex);

            if (previewCreated && !sceneSaved &&
                previewScene.IsValid() && previewScene.isLoaded)
                EditorSceneManager.CloseScene(previewScene, true);

            if (previousScene.IsValid() && previousScene.isLoaded)
                SceneManager.SetActiveScene(previousScene);

            EditorUtility.DisplayDialog(
                "Error al importar",
                ex.Message +
                "\n\nLas escenas anteriores no se han sustituido.",
                "Aceptar");
        }
    }

    // Cierra otras previsualizaciones de este importador que sigan abiertas
    // en el editor. No elimina ni modifica los archivos de escena guardados.
    private static int CloseOtherGeneratedPreviewScenes(
        Scene keepScene,
        string generatedRoot)
    {
        if (string.IsNullOrEmpty(generatedRoot))
            return 0;

        string normalizedRoot = generatedRoot
            .Replace('\\', '/')
            .TrimEnd('/') + "/";

        int closedCount = 0;

        // Iterar de atrás hacia delante porque CloseScene cambia sceneCount.
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            Scene loadedScene = SceneManager.GetSceneAt(i);

            if (!loadedScene.IsValid() ||
                !loadedScene.isLoaded ||
                loadedScene == keepScene ||
                string.IsNullOrEmpty(loadedScene.path))
                continue;

            string scenePath = loadedScene.path.Replace('\\', '/');
            string fileName = Path.GetFileNameWithoutExtension(scenePath);

            bool previewNameMatches =
                fileName.EndsWith(
                    "_NPCPreview",
                    StringComparison.OrdinalIgnoreCase) ||
                loadedScene.name.EndsWith(
                    "_NPCPreview",
                    StringComparison.OrdinalIgnoreCase);

            bool pathIsInsideGeneratedRoot =
                scenePath.StartsWith(
                    normalizedRoot,
                    StringComparison.OrdinalIgnoreCase);

            // Normalmente se exige la carpeta Generated. También se admite
            // el nombre propio del preview porque algunos previews antiguos
            // pueden haber sido guardados en una carpeta de salida distinta.
            bool isGeneratedPreview =
                previewNameMatches &&
                (pathIsInsideGeneratedRoot ||
                 loadedScene.name.EndsWith(
                    "_NPCPreview",
                    StringComparison.OrdinalIgnoreCase));

            if (!isGeneratedPreview)
                continue;

            if (EditorSceneManager.CloseScene(loadedScene, true))
                closedCount++;
            else
                Debug.LogWarning(
                    "No se pudo cerrar la previsualización anterior: " +
                    loadedScene.path);
        }

        return closedCount;
    }

    // ========================================================
    // VALIDACION DE TILESETS Y COLISIONES DIRECCIONALES
    // ========================================================

    private static void ValidateTilesetMetadata(
        PSMUniversalTileset tileset,
        int[] mapData)
    {
        if (tileset.passages == null || tileset.passages.Length == 0)
            throw new Exception(
                "El tileset " + tileset.name +
                " (ID " + tileset.id + ") no contiene el array passages.");

        if (tileset.priorities == null ||
            tileset.priorities.Length != tileset.passages.Length)
            throw new Exception(
                "El tileset " + tileset.name +
                " tiene priorities ausente o con una longitud distinta de passages.");

        if (tileset.terrain_tags == null ||
            tileset.terrain_tags.Length != tileset.passages.Length)
            throw new Exception(
                "El tileset " + tileset.name +
                " tiene terrain_tags ausente o con una longitud distinta de passages.");

        int maxTileId = 0;
        foreach (int id in mapData)
        {
            if (id < 0)
                throw new Exception("El mapa contiene un ID de tile negativo: " + id);

            if (id > maxTileId)
                maxTileId = id;

            // El exportador Maker Studio indexa passages/priorities por el ID bruto.
            if (id > 0 && id >= tileset.passages.Length)
                throw new Exception(
                    "El mapa utiliza el tile ID " + id +
                    ", pero el tileset " + tileset.name +
                    " solo contiene datos hasta el índice " +
                    (tileset.passages.Length - 1) + ".");
        }

        Debug.Log(
            "Tileset validado: " + tileset.name +
            " (ID " + tileset.id + ")" +
            " | entradas de pasabilidad: " + tileset.passages.Length +
            " | tile ID máximo usado: " + maxTileId);
    }

    private static bool CellBlocksDirection(
        int[] mapData,
        int mapWidth,
        int mapHeight,
        int layerCount,
        int x,
        int mapY,
        int directionBit,
        PSMUniversalTileset tileset)
    {
        if (x < 0 || x >= mapWidth || mapY < 0 || mapY >= mapHeight)
            return true;

        int layerSize = mapWidth * mapHeight;
        int cellOffset = mapY * mapWidth + x;

        // Se resuelve desde la capa visual superior a la inferior.
        // Un tile con prioridad 0 define el suelo; uno con prioridad
        // superior puede aportar una barrera y dejar continuar la búsqueda.
        for (int layer = layerCount - 1; layer >= 0; layer--)
        {
            int tileId = mapData[layer * layerSize + cellOffset];

            if (tileId == 0)
                continue;

            int passage = tileset.passages[tileId];
            int priority = tileset.priorities[tileId];

            if ((passage & directionBit) != 0)
                return true;

            if (priority == 0)
                return false;
        }

        return false;
    }

    private static int CreateMapCollisionEdges(
        Transform parent,
        int[] mapData,
        int mapWidth,
        int mapHeight,
        int layerCount,
        PSMUniversalTileset tileset,
        float thickness,
        bool blockBorders)
    {
        GameObject collisionRoot =
            new GameObject("MapCollisionEdges");

        collisionRoot.transform.SetParent(parent, false);

        float safeThickness = Mathf.Max(0.02f, thickness);
        int colliderCount = 0;

        // Límites verticales: entre celda izquierda y derecha.
        for (int boundaryX = 0; boundaryX <= mapWidth; boundaryX++)
        {
            bool[] blockedRows = new bool[mapHeight];

            for (int mapY = 0; mapY < mapHeight; mapY++)
            {
                if (boundaryX == 0 || boundaryX == mapWidth)
                {
                    blockedRows[mapY] = blockBorders;
                }
                else
                {
                    bool leftBlocks = CellBlocksDirection(
                        mapData, mapWidth, mapHeight, layerCount,
                        boundaryX - 1, mapY, 4, tileset); // Right

                    bool rightBlocks = CellBlocksDirection(
                        mapData, mapWidth, mapHeight, layerCount,
                        boundaryX, mapY, 2, tileset); // Left

                    blockedRows[mapY] = leftBlocks || rightBlocks;
                }
            }

            colliderCount += AddVerticalColliderRuns(
                collisionRoot.transform,
                boundaryX,
                blockedRows,
                mapHeight,
                safeThickness);
        }

        // Límites horizontales: fila superior e inferior en coordenadas JSON.
        for (int boundaryY = 0; boundaryY <= mapHeight; boundaryY++)
        {
            bool[] blockedColumns = new bool[mapWidth];

            for (int x = 0; x < mapWidth; x++)
            {
                if (boundaryY == 0 || boundaryY == mapHeight)
                {
                    blockedColumns[x] = blockBorders;
                }
                else
                {
                    int upperMapY = boundaryY - 1;
                    int lowerMapY = boundaryY;

                    bool upperBlocks = CellBlocksDirection(
                        mapData, mapWidth, mapHeight, layerCount,
                        x, upperMapY, 1, tileset); // Down

                    bool lowerBlocks = CellBlocksDirection(
                        mapData, mapWidth, mapHeight, layerCount,
                        x, lowerMapY, 8, tileset); // Up

                    blockedColumns[x] = upperBlocks || lowerBlocks;
                }
            }

            colliderCount += AddHorizontalColliderRuns(
                collisionRoot.transform,
                boundaryY,
                blockedColumns,
                mapWidth,
                mapHeight,
                safeThickness);
        }

        EditorUtility.SetDirty(collisionRoot);
        return colliderCount;
    }

    private static int AddVerticalColliderRuns(
        Transform parent,
        int boundaryX,
        bool[] blockedRows,
        int mapHeight,
        float thickness)
    {
        int count = 0;
        int runStart = -1;

        for (int i = 0; i <= mapHeight; i++)
        {
            bool blocked = i < mapHeight && blockedRows[i];

            if (blocked && runStart < 0)
            {
                runStart = i;
            }
            else if (!blocked && runStart >= 0)
            {
                int runEnd = i - 1;
                float length = runEnd - runStart + 1;

                float centerY =
                    mapHeight - 0.5f - (runStart + runEnd) * 0.5f;

                CreateEdgeCollider(
                    parent,
                    "Wall_V_" + boundaryX + "_" + runStart,
                    new Vector2(boundaryX, centerY),
                    new Vector2(thickness, length));

                count++;
                runStart = -1;
            }
        }

        return count;
    }

    private static int AddHorizontalColliderRuns(
        Transform parent,
        int boundaryY,
        bool[] blockedColumns,
        int mapWidth,
        int mapHeight,
        float thickness)
    {
        int count = 0;
        int runStart = -1;

        for (int i = 0; i <= mapWidth; i++)
        {
            bool blocked = i < mapWidth && blockedColumns[i];

            if (blocked && runStart < 0)
            {
                runStart = i;
            }
            else if (!blocked && runStart >= 0)
            {
                int runEnd = i - 1;
                float length = runEnd - runStart + 1;

                float centerX = (runStart + runEnd + 1) * 0.5f;
                float centerY = mapHeight - boundaryY;

                CreateEdgeCollider(
                    parent,
                    "Wall_H_" + boundaryY + "_" + runStart,
                    new Vector2(centerX, centerY),
                    new Vector2(length, thickness));

                count++;
                runStart = -1;
            }
        }

        return count;
    }

    private static void CreateEdgeCollider(
        Transform parent,
        string objectName,
        Vector2 localPosition,
        Vector2 size)
    {
        GameObject edgeObject = new GameObject(objectName);
        edgeObject.transform.SetParent(parent, false);
        edgeObject.transform.localPosition =
            new Vector3(localPosition.x, localPosition.y, 0f);

        BoxCollider2D collider =
            edgeObject.AddComponent<BoxCollider2D>();

        collider.isTrigger = false;
        collider.size = size;
    }

    // ========================================================
    // LECTURA DE NPCs Y DIÁLOGOS
    // ========================================================

    private static List<PSMNpcRecord> ExtractNpcRecords(
        Dictionary<string, object> events)
    {
        List<PSMNpcRecord> result = new List<PSMNpcRecord>();

        if (events == null)
            return result;

        foreach (KeyValuePair<string, object> pair in events
            .OrderBy(p => SafeInt(p.Key)))
        {
            Dictionary<string, object> eventData =
                pair.Value as Dictionary<string, object>;

            if (eventData == null)
                continue;

            List<object> rawPages =
                PSMMiniJson.GetList(eventData, "pages");

            if (rawPages == null)
                continue;

            PSMNpcRecord npc = new PSMNpcRecord();

            npc.eventId = PSMMiniJson.GetInt(eventData, "id",
                SafeInt(pair.Key));

            npc.eventName = PSMMiniJson.GetString(
                eventData, "name", "EV" + pair.Key);

            npc.mapX = PSMMiniJson.GetInt(eventData, "x", 0);
            npc.mapY = PSMMiniJson.GetInt(eventData, "y", 0);

            int visualPage = -1;
            Dictionary<string, object> visualGraphic = null;

            for (int i = 0; i < rawPages.Count; i++)
            {
                Dictionary<string, object> page =
                    rawPages[i] as Dictionary<string, object>;

                if (page == null)
                    continue;

                Dictionary<string, object> graphic =
                    PSMMiniJson.GetDictionary(page, "graphic");

                string characterName =
                    PSMMiniJson.GetString(
                        graphic, "character_name", "");

                int tileId =
                    PSMMiniJson.GetInt(graphic, "tile_id", 0);

                if (string.IsNullOrWhiteSpace(characterName) ||
                    tileId != 0 ||
                    ExcludedGraphics.Contains(characterName))
                    continue;

                visualPage = i;
                visualGraphic = graphic;
                break;
            }

            // No importamos eventos que no tengan una imagen de personaje.
            if (visualPage < 0 || visualGraphic == null)
                continue;

            npc.initialPageIndex = visualPage;

            npc.characterName = PSMMiniJson.GetString(
                visualGraphic, "character_name", "");

            npc.direction = PSMMiniJson.GetInt(
                visualGraphic, "direction", 2);

            npc.pattern = PSMMiniJson.GetInt(
                visualGraphic, "pattern", 0);
            
            npc.sheetCols = Mathf.Max(1, PSMMiniJson.GetInt(
                visualGraphic, "sheet_cols", 4));

            npc.sheetRows = Mathf.Max(1, PSMMiniJson.GetInt(
                visualGraphic, "sheet_rows", 4));

            npc.sourceX = Mathf.Max(0, PSMMiniJson.GetInt(
                visualGraphic, "src_x", 0));

            npc.sourceY = Mathf.Max(0, PSMMiniJson.GetInt(
                visualGraphic, "src_y", 0));

            npc.sourceWidth = Mathf.Max(0, PSMMiniJson.GetInt(
                visualGraphic, "src_w", 0));

            npc.sourceHeight = Mathf.Max(0, PSMMiniJson.GetInt(
                visualGraphic, "src_h", 0));

            Dictionary<string, object> activePage =
                rawPages[visualPage] as Dictionary<string, object>;

            npc.moveType = PSMMiniJson.GetInt(
                activePage, "move_type", 0);

            npc.moveSpeed = PSMMiniJson.GetInt(
                activePage, "move_speed", 3);

            npc.moveFrequency = PSMMiniJson.GetInt(
                activePage, "move_frequency", 3);

            npc.walkAnime = PSMMiniJson.GetBool(
                activePage, "walk_anime", true);

            npc.stepAnime = PSMMiniJson.GetBool(
                activePage, "step_anime", false);

            npc.directionFix = PSMMiniJson.GetBool(
                activePage, "direction_fix", false);

            npc.through = PSMMiniJson.GetBool(
                activePage, "through", false);

            npc.trigger = PSMMiniJson.GetInt(
                activePage, "trigger", 0);

            // Guardar todas las páginas, no solamente la visual.
            for (int i = 0; i < rawPages.Count; i++)
            {
                Dictionary<string, object> page =
                    rawPages[i] as Dictionary<string, object>;

                if (page == null)
                    continue;

                npc.pages.Add(CreatePageRecord(page, i));
            }

            result.Add(npc);
        }

        return result;
    }

    private static PSMNpcPageRecord CreatePageRecord(
        Dictionary<string, object> page, int index)
    {
        PSMNpcPageRecord record = new PSMNpcPageRecord();

        record.pageIndex = index;

        Dictionary<string, object> graphic =
            PSMMiniJson.GetDictionary(page, "graphic");

        record.characterName = PSMMiniJson.GetString(
            graphic, "character_name", "");

        record.hasCharacterGraphic =
            !string.IsNullOrWhiteSpace(record.characterName);

        record.direction = PSMMiniJson.GetInt(
            graphic, "direction", 2);

        record.pattern = PSMMiniJson.GetInt(
            graphic, "pattern", 0);

        record.trigger = PSMMiniJson.GetInt(
            page, "trigger", 0);

        record.moveType = PSMMiniJson.GetInt(
            page, "move_type", 0);

        record.moveSpeed = PSMMiniJson.GetInt(
            page, "move_speed", 3);

        record.moveFrequency = PSMMiniJson.GetInt(
            page, "move_frequency", 3);

        record.walkAnime = PSMMiniJson.GetBool(
            page, "walk_anime", true);

        record.stepAnime = PSMMiniJson.GetBool(
            page, "step_anime", false);

        record.directionFix = PSMMiniJson.GetBool(
            page, "direction_fix", false);

        record.through = PSMMiniJson.GetBool(
            page, "through", false);

        Dictionary<string, object> condition =
            PSMMiniJson.GetDictionary(page, "condition");

        record.conditionJson =
            PSMMiniJson.Serialize(condition);

        List<object> commands =
            PSMMiniJson.GetList(page, "list");

        record.commandsJson =
            PSMMiniJson.Serialize(commands);

        if (commands != null)
        {
            foreach (object commandObject in commands)
            {
                Dictionary<string, object> command =
                    commandObject as Dictionary<string, object>;

                if (command == null)
                    continue;

                int code =
                    PSMMiniJson.GetInt(command, "code", -1);

                List<object> parameters =
                    PSMMiniJson.GetList(command, "parameters");

                if (parameters == null || parameters.Count == 0)
                    continue;

                // 101 = inicio de texto.
                // 401 = continuación de texto.
                if (code == 101 || code == 401)
                {
                    string line = parameters[0] as string;

                    if (!string.IsNullOrEmpty(line))
                        record.dialogueLines.Add(line);
                }

                // 102 = opciones de respuesta.
                // Se conservan también como líneas identificables.
                if (code == 102)
                {
                    List<object> choices =
                        parameters[0] as List<object>;

                    if (choices != null)
                    {
                        foreach (object choice in choices)
                        {
                            string value = choice as string;

                            if (!string.IsNullOrEmpty(value))
                                record.dialogueLines.Add(
                                    "[OPCIÓN] " + value);
                        }
                    }
                }
            }
        }

        return record;
    }

    private static int SafeInt(string value)
    {
        int result;
        return int.TryParse(value, out result) ? result : 0;
    }

    // ========================================================
    // GRÁFICOS DE PERSONAJES
    // ========================================================

    private static Dictionary<string, string> FindCharacterImages(
        string folder)
    {
        Dictionary<string, string> result =
            new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase);

        string[] guids = AssetDatabase.FindAssets(
            "t:Texture2D", new[] { folder });

        foreach (string guid in guids.OrderBy(g => g))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            string name =
                Path.GetFileNameWithoutExtension(path);

            if (!result.ContainsKey(name))
                result.Add(name, path);
            else
                Debug.LogWarning(
                    "Hay más de un gráfico llamado " + name +
                    ". Se utilizará: " + result[name]);
        }

        return result;
    }

    private static Texture2D LoadCharacterTexture(string path)
    {
        TextureImporter importer =
            AssetImporter.GetAtPath(path) as TextureImporter;

        if (importer == null)
            throw new Exception(
                "No se pudo preparar el gráfico de personaje: " + path);

        bool changed = false;

        if (!importer.isReadable)
        {
            importer.isReadable = true;
            changed = true;
        }

        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }

        if (importer.filterMode != FilterMode.Point)
        {
            importer.filterMode = FilterMode.Point;
            changed = true;
        }

        if (importer.textureCompression !=
            TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression =
                TextureImporterCompression.Uncompressed;
            changed = true;
        }

        if (changed)
            importer.SaveAndReimport();

        Texture2D texture =
            AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        if (texture == null)
            throw new Exception(
                "No se pudo cargar el gráfico " + path);

        return texture;
    }

    private static Sprite CreateNpcSprite(
        PSMNpcRecord npc,
        Texture2D texture,
        string spriteFolder)
    {
        int columns = Mathf.Max(1, npc.sheetCols);
        int rows = Mathf.Max(1, npc.sheetRows);

        int sourceX = npc.sourceX;
        int sourceY = npc.sourceY;

        int sourceWidth = npc.sourceWidth > 0
            ? npc.sourceWidth
            : texture.width - sourceX;

        int sourceHeight = npc.sourceHeight > 0
            ? npc.sourceHeight
            : texture.height - sourceY;

        if (sourceX < 0 || sourceY < 0 ||
            sourceWidth <= 0 || sourceHeight <= 0 ||
            sourceX + sourceWidth > texture.width ||
            sourceY + sourceHeight > texture.height)
            return null;

        int frameWidth = sourceWidth / columns;
        int frameHeight = sourceHeight / rows;

        if (frameWidth <= 0 || frameHeight <= 0)
            return null;

        int directionRow;

        switch (npc.direction)
        {
            case 2: directionRow = 0; break;
            case 4: directionRow = 1; break;
            case 6: directionRow = 2; break;
            case 8: directionRow = 3; break;
            default: directionRow = 0; break;
        }

        if (directionRow >= rows)
            return null;

        int frameColumn = Mathf.Clamp(
            npc.pattern, 0, columns - 1);

        int pixelX = sourceX + frameColumn * frameWidth;

        int pixelY = texture.height -
            (sourceY + (directionRow + 1) * frameHeight);

        Rect rect = new Rect(
            pixelX, pixelY, frameWidth, frameHeight);

        Sprite sprite = Sprite.Create(
            texture,
            rect,
            new Vector2(0.5f, 0f),
            TileSize,
            0,
            SpriteMeshType.FullRect);

        sprite.name = "NPC_" + npc.eventId +
            "_" + npc.characterName;

        string assetPath = spriteFolder + "/" +
            NpcSpriteFileName(npc) + ".asset";

        AssetDatabase.CreateAsset(sprite, assetPath);
        EditorUtility.SetDirty(sprite);

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static string NpcSpriteFileName(PSMNpcRecord npc)
    {
        return "NPC_" + npc.eventId + "_" +
            SanitizeName(npc.characterName) +
            "_D" + npc.direction +
            "_P" + npc.pattern;
    }

    // ========================================================
    // AUTOTILES
    // ========================================================

    private static Tile CreateAutotileTile(
        int id,
        int pattern,
        Texture2D source,
        string name,
        string folder)
    {
        Texture2D generated = new Texture2D(
            32, 32, TextureFormat.RGBA32, false);

        generated.filterMode = FilterMode.Point;
        generated.wrapMode = TextureWrapMode.Clamp;
        generated.name = "AutotileTexture_" + id;

        generated.SetPixels(new Color[32 * 32]);

        if (source.height == 32)
        {
            // Se utiliza el primer fotograma de los autotiles
            // de una sola fila.
            Color[] frame = source.GetPixels(0, 0, 32, 32);
            generated.SetPixels(frame);
        }
        else
        {
            int[][] table =
                source.height == 192
                    ? NewAutotiles
                    : OldAutotiles;

            if (pattern < 0 || pattern >= table.Length)
                throw new Exception(
                    "Patrón de autotile fuera de rango: " + pattern);

            int[] pieces = table[pattern];

            for (int quadrant = 0; quadrant < 4; quadrant++)
            {
                int sourceIndex = pieces[quadrant] - 1;

                int sourceX = (sourceIndex % 6) * 16;
                int sourceYTop = (sourceIndex / 6) * 16;

                int sourceY =
                    source.height - sourceYTop - 16;

                Color[] pixels =
                    source.GetPixels(sourceX, sourceY, 16, 16);

                // Posición correcta de cada cuadrante.
                int destinationX = (quadrant % 2) * 16;
                int destinationY =
                    quadrant < 2 ? 16 : 0;

                generated.SetPixels(
                    destinationX,
                    destinationY,
                    16,
                    16,
                    pixels);
            }
        }

        generated.Apply(false, false);

        Sprite sprite = Sprite.Create(
            generated,
            new Rect(0, 0, 32, 32),
            new Vector2(0.5f, 0.5f),
            TileSize,
            0,
            SpriteMeshType.FullRect);

        sprite.name = name + "_Pattern_" + pattern;

        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.name = "Autotile_" + id;
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.None;

        string assetPath =
            folder + "/Autotile_" + id + ".asset";

        AssetDatabase.CreateAsset(tile, assetPath);
        AssetDatabase.AddObjectToAsset(generated, assetPath);
        AssetDatabase.AddObjectToAsset(sprite, assetPath);

        EditorUtility.SetDirty(tile);

        return tile;
    }

    private static void ValidateAutotileFormat(
        Texture2D texture,
        string name)
    {
        if (texture.height == 32)
        {
            if (texture.width < 32 || texture.width % 32 != 0)
                throw new Exception(
                    "Ancho no válido para el autotile " + name);

            return;
        }

        if (texture.height != 128 && texture.height != 192)
            throw new Exception(
                "Formato no reconocido para " + name +
                ": " + texture.width + " x " + texture.height);

        if (texture.width < 96 || texture.width % 96 != 0)
            throw new Exception(
                "Ancho no válido para el autotile " + name);
    }

    // ========================================================
    // TILES NORMALES
    // ========================================================

    private static Dictionary<int, Tile> CreateNormalTiles(
        HashSet<int> ids,
        List<Texture2D> pages,
        string folder,
        string tilesetName)
    {
        Dictionary<int, Tile> result =
            new Dictionary<int, Tile>();

        foreach (int id in ids.OrderBy(v => v))
        {
            int index = id - 384;
            int row = index / TilesPerRow;
            int column = index % TilesPerRow;

            Texture2D texture = null;
            int rowInPage = row;

            foreach (Texture2D page in pages)
            {
                int pageRows = page.height / TileSize;

                if (rowInPage < pageRows)
                {
                    texture = page;
                    break;
                }

                rowInPage -= pageRows;
            }

            if (texture == null)
                throw new Exception(
                    "No se encontró la página para el tile " + id);

            int pixelY =
                texture.height - (rowInPage + 1) * TileSize;

            Rect rect = new Rect(
                column * TileSize,
                pixelY,
                TileSize,
                TileSize);

            Sprite sprite = Sprite.Create(
                texture,
                rect,
                new Vector2(0.5f, 0.5f),
                TileSize,
                0,
                SpriteMeshType.FullRect);

            sprite.name = tilesetName + "_Tile_" + id;

            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = "Tile_" + id;
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;

            string assetPath =
                folder + "/Tile_" + id + ".asset";

            AssetDatabase.CreateAsset(tile, assetPath);
            AssetDatabase.AddObjectToAsset(sprite, assetPath);
            EditorUtility.SetDirty(tile);

            result.Add(id, tile);
        }

        return result;
    }

    private static void ReloadTiles(
        Dictionary<int, Tile> tiles,
        HashSet<int> ids,
        string folder,
        string prefix)
    {
        foreach (int id in ids)
        {
            string assetPath =
                folder + "/" + prefix + id + ".asset";

            Tile loaded =
                AssetDatabase.LoadAssetAtPath<Tile>(assetPath);

            if (loaded == null || loaded.sprite == null ||
                !EditorUtility.IsPersistent(loaded))
                throw new Exception(
                    "No se pudo verificar el Tile " + assetPath);

            tiles[id] = loaded;
        }
    }

    // ========================================================
    // TEXTURAS Y BÚSQUEDA DE RECURSOS
    // ========================================================

    private static List<string> FindTilesetPages(
        string folder,
        string tilesetName)
    {
        string[] guids = AssetDatabase.FindAssets(
            "t:Texture2D", new[] { folder });

        List<string> parts = new List<string>();
        string fullImage = null;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            string name =
                Path.GetFileNameWithoutExtension(path);

            Match match = Regex.Match(
                name,
                "^" + Regex.Escape(tilesetName) + @"_part(\d+)$",
                RegexOptions.IgnoreCase);

            if (match.Success)
                parts.Add(path);
            else if (string.Equals(
                name, tilesetName,
                StringComparison.OrdinalIgnoreCase))
                fullImage = path;
        }

        if (parts.Count > 0)
        {
            // Las páginas de PocketSumo se generan desde abajo hacia arriba:
            // part00 contiene la zona inferior, part01 la central y part02
            // la superior. Para reconstruir el orden de filas del tileset,
            // debemos cargar la página con número más alto primero.
            List<string> orderedParts = parts
                .OrderByDescending(GetPartNumber)
                .ToList();

            // Evitar importaciones silenciosamente incompletas si falta una página.
            int maxPart = orderedParts.Max(GetPartNumber);
            HashSet<int> presentParts = new HashSet<int>(
                orderedParts.Select(GetPartNumber));

            for (int i = 0; i <= maxPart; i++)
            {
                if (!presentParts.Contains(i))
                    throw new Exception(
                        "Falta la página " + tilesetName + "_part" +
                        i.ToString("00") + ".png. Instala todas las páginas " +
                        "del paquete PocketSumo de tilesets.");
            }

            return orderedParts;
        }

        return fullImage == null
            ? new List<string>()
            : new List<string> { fullImage };
    }

    private static int GetPartNumber(string path)
    {
        Match match = Regex.Match(
            Path.GetFileNameWithoutExtension(path),
            @"_part(\d+)$",
            RegexOptions.IgnoreCase);

        return match.Success
            ? int.Parse(match.Groups[1].Value)
            : int.MaxValue;
    }

    private static string FindNamedTexture(
        string folder,
        string name)
    {
        string[] guids = AssetDatabase.FindAssets(
            "t:Texture2D", new[] { folder });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            string fileName =
                Path.GetFileNameWithoutExtension(path);

            if (string.Equals(
                fileName, name,
                StringComparison.OrdinalIgnoreCase))
                return path;
        }

        return null;
    }

    
    private static List<Texture2D> LoadTilesetPages(
        List<string> paths)
    {
        List<Texture2D> result = new List<Texture2D>();

        foreach (string path in paths)
        {
            Texture2D texture = LoadPage(path);

            if (texture.width != 256 || texture.height < 32)
                throw new Exception(
                    "Dimensiones no válidas en " + path +
                    ". Se esperaba una imagen de 256 px de ancho " +
                    "y al menos 32 px de alto.");

            int completeRows = texture.height / 32;
            int remainingPixels = texture.height % 32;

            if (completeRows <= 0)
                throw new Exception(
                    "La imagen no contiene filas completas de tiles: " + path);

            Debug.Log(
                "Tileset: " + Path.GetFileName(path) +
                " | Dimensiones: " + texture.width + "x" + texture.height +
                " | Filas aprovechables: " + completeRows +
                " | Píxeles sobrantes ignorados: " + remainingPixels);

            result.Add(texture);
        }

        return result;
    }


    private static Texture2D LoadPage(string path)
    {
        TextureImporter importer =
            AssetImporter.GetAtPath(path) as TextureImporter;

        if (importer == null)
            throw new Exception(
                "No se pudo preparar la textura " + path);

        bool changed = false;

        if (!importer.isReadable)
        {
            importer.isReadable = true;
            changed = true;
        }

        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }

        if (importer.filterMode != FilterMode.Point)
        {
            importer.filterMode = FilterMode.Point;
            changed = true;
        }

        if (importer.textureCompression !=
            TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression =
                TextureImporterCompression.Uncompressed;
            changed = true;
        }

        if (importer.maxTextureSize < 8192)
        {
            importer.maxTextureSize = 8192;
            changed = true;
        }

        if (changed)
            importer.SaveAndReimport();

        Texture2D texture =
            AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        if (texture == null)
            throw new Exception(
                "No se pudo cargar " + path);

        return texture;
    }

    private static void ValidateNormalTileLocation(
        int id, List<Texture2D> pages)
    {
        int row = (id - 384) / TilesPerRow;

        foreach (Texture2D page in pages)
        {
            int rows = page.height / TileSize;

            if (row < rows)
                return;

            row -= rows;
        }

        throw new Exception(
            "El tile " + id + " queda fuera de las páginas disponibles.");
    }

    // ========================================================
    // ESCENA, CARPETAS Y UTILIDADES
    // ========================================================

    private static void CreateCamera(int width, int height)
    {
        GameObject cameraObject =
            new GameObject("Main Camera");

        Camera camera = cameraObject.AddComponent<Camera>();

        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = height * 0.5f + 1f;

        camera.transform.position = new Vector3(
            (width - 1) * 0.5f,
            (height - 1) * 0.5f,
            -10f);

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor =
            new Color(0.12f, 0.12f, 0.12f, 1f);
    }

    private static string GetLayerName(
        string[] names, int index)
    {
        if (names != null &&
            index >= 0 &&
            index < names.Length &&
            !string.IsNullOrWhiteSpace(names[index]))
            return names[index];

        return "Layer " + (index + 1);
    }

    private static string SanitizeName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Mapa";

        string invalid =
            Regex.Escape(
                new string(Path.GetInvalidFileNameChars()));

        string cleaned = Regex.Replace(
            value.Trim(), "[" + invalid + "]+", "_");

        return Regex.Replace(cleaned, @"\s+", "_");
    }

    private static void ValidateAssetFolder(
        string path, string expected)
    {
        if (string.IsNullOrEmpty(path) ||
            !AssetDatabase.IsValidFolder(path) ||
            !path.StartsWith("Assets/"))
            throw new Exception(
                "Selecciona la carpeta " + expected +
                " dentro de Assets.");
    }

    private static void EnsureFolder(string path)
    {
        string normalized =
            path.Replace("\\", "/").TrimEnd('/');

        if (!normalized.StartsWith("Assets/"))
            throw new Exception(
                "La carpeta de salida debe estar dentro de Assets.");

        string[] parts = normalized.Split('/');
        string current = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];

            if (!AssetDatabase.IsValidFolder(next))
            {
                string guid = AssetDatabase.CreateFolder(
                    current, parts[i]);

                if (string.IsNullOrEmpty(guid))
                    throw new Exception(
                        "No se pudo crear " + next);
            }

            current = next;
        }
    }

    private static string CreateUniqueFolder(
        string parent, string name)
    {
        string candidate =
            parent.TrimEnd('/') + "/" + name;

        int suffix = 2;

        while (AssetDatabase.IsValidFolder(candidate))
        {
            candidate = parent.TrimEnd('/') + "/" +
                name + "_" + suffix.ToString("00");

            suffix++;
        }

        string guid = AssetDatabase.CreateFolder(
            parent, Path.GetFileName(candidate));

        if (string.IsNullOrEmpty(guid) ||
            !AssetDatabase.IsValidFolder(candidate))
            throw new Exception(
                "No se pudo crear " + candidate);

        return candidate;
    }
}

// ============================================================
// MINI JSON
// Permite leer el objeto events de Maker Studio, cuyas claves
// son IDs variables y no se pueden leer con JsonUtility.
// ============================================================

public static class PSMMiniJson
{
    public static object Deserialize(string json)
    {
        return new Parser(json).ParseValueComplete();
    }

    public static Dictionary<string, object> GetDictionary(
        Dictionary<string, object> source,
        string key)
    {
        if (source == null || !source.ContainsKey(key))
            return null;

        return source[key] as Dictionary<string, object>;
    }

    public static List<object> GetList(
        Dictionary<string, object> source,
        string key)
    {
        if (source == null || !source.ContainsKey(key))
            return null;

        return source[key] as List<object>;
    }

    public static string GetString(
        Dictionary<string, object> source,
        string key,
        string fallback)
    {
        if (source == null || !source.ContainsKey(key) ||
            source[key] == null)
            return fallback;

        return Convert.ToString(
            source[key], CultureInfo.InvariantCulture);
    }

    public static int GetInt(
        Dictionary<string, object> source,
        string key,
        int fallback)
    {
        if (source == null || !source.ContainsKey(key) ||
            source[key] == null)
            return fallback;

        try
        {
            return Convert.ToInt32(
                source[key], CultureInfo.InvariantCulture);
        }
        catch
        {
            return fallback;
        }
    }

    public static bool GetBool(
        Dictionary<string, object> source,
        string key,
        bool fallback)
    {
        if (source == null || !source.ContainsKey(key) ||
            source[key] == null)
            return fallback;

        try
        {
            return Convert.ToBoolean(source[key]);
        }
        catch
        {
            return fallback;
        }
    }

    public static string Serialize(object value)
    {
        StringBuilder output = new StringBuilder();
        WriteValue(output, value);
        return output.ToString();
    }

    private static void WriteValue(
        StringBuilder output, object value)
    {
        if (value == null)
        {
            output.Append("null");
            return;
        }

        if (value is string)
        {
            WriteString(output, (string)value);
            return;
        }

        if (value is bool)
        {
            output.Append((bool)value ? "true" : "false");
            return;
        }

        if (value is Dictionary<string, object>)
        {
            Dictionary<string, object> dict =
                (Dictionary<string, object>)value;

            output.Append('{');
            bool first = true;

            foreach (KeyValuePair<string, object> pair in dict)
            {
                if (!first) output.Append(',');
                first = false;

                WriteString(output, pair.Key);
                output.Append(':');
                WriteValue(output, pair.Value);
            }

            output.Append('}');
            return;
        }

        if (value is List<object>)
        {
            List<object> list = (List<object>)value;

            output.Append('[');

            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) output.Append(',');
                WriteValue(output, list[i]);
            }

            output.Append(']');
            return;
        }

        if (value is double || value is float ||
            value is int || value is long)
        {
            output.Append(Convert.ToString(
                value, CultureInfo.InvariantCulture));
            return;
        }

        WriteString(output, value.ToString());
    }

    private static void WriteString(
        StringBuilder output, string value)
    {
        output.Append('"');

        foreach (char c in value)
        {
            switch (c)
            {
                case '"': output.Append("\\\""); break;
                case '\\': output.Append("\\\\"); break;
                case '\b': output.Append("\\b"); break;
                case '\f': output.Append("\\f"); break;
                case '\n': output.Append("\\n"); break;
                case '\r': output.Append("\\r"); break;
                case '\t': output.Append("\\t"); break;

                default:
                    if (c < 32)
                        output.Append("\\u" +
                            ((int)c).ToString("x4"));
                    else
                        output.Append(c);
                    break;
            }
        }

        output.Append('"');
    }

    private sealed class Parser
    {
        private readonly string json;
        private int index;

        public Parser(string source)
        {
            json = source ?? "";
            index = 0;
        }

        public object ParseValueComplete()
        {
            SkipWhitespace();
            object value = ParseValue();
            SkipWhitespace();

            if (index < json.Length)
                throw new FormatException(
                    "Hay contenido inesperado al final del JSON.");

            return value;
        }

        public object ParseValue()
        {
            SkipWhitespace();

            if (index >= json.Length)
                throw new FormatException("JSON incompleto.");

            char c = json[index];

            if (c == '{') return ParseObject();
            if (c == '[') return ParseArray();
            if (c == '"') return ParseString();

            if (c == 't')
            {
                ReadLiteral("true");
                return true;
            }

            if (c == 'f')
            {
                ReadLiteral("false");
                return false;
            }

            if (c == 'n')
            {
                ReadLiteral("null");
                return null;
            }

            if (c == '-' || char.IsDigit(c))
                return ParseNumber();

            throw new FormatException(
                "Carácter JSON inesperado: " + c);
        }

        private Dictionary<string, object> ParseObject()
        {
            Dictionary<string, object> result =
                new Dictionary<string, object>();

            Expect('{');
            SkipWhitespace();

            if (Peek() == '}')
            {
                index++;
                return result;
            }

            while (true)
            {
                SkipWhitespace();
                string key = ParseString();

                SkipWhitespace();
                Expect(':');

                object value = ParseValue();
                result[key] = value;

                SkipWhitespace();

                char next = Peek();

                if (next == '}')
                {
                    index++;
                    break;
                }

                Expect(',');
            }

            return result;
        }

        private List<object> ParseArray()
        {
            List<object> result = new List<object>();

            Expect('[');
            SkipWhitespace();

            if (Peek() == ']')
            {
                index++;
                return result;
            }

            while (true)
            {
                result.Add(ParseValue());
                SkipWhitespace();

                char next = Peek();

                if (next == ']')
                {
                    index++;
                    break;
                }

                Expect(',');
            }

            return result;
        }

        private string ParseString()
        {
            Expect('"');
            StringBuilder result = new StringBuilder();

            while (index < json.Length)
            {
                char c = json[index++];

                if (c == '"')
                    return result.ToString();

                if (c != '\\')
                {
                    result.Append(c);
                    continue;
                }

                if (index >= json.Length)
                    throw new FormatException(
                        "Cadena JSON incompleta.");

                char escaped = json[index++];

                switch (escaped)
                {
                    case '"': result.Append('"'); break;
                    case '\\': result.Append('\\'); break;
                    case '/': result.Append('/'); break;
                    case 'b': result.Append('\b'); break;
                    case 'f': result.Append('\f'); break;
                    case 'n': result.Append('\n'); break;
                    case 'r': result.Append('\r'); break;
                    case 't': result.Append('\t'); break;

                    case 'u':
                        if (index + 4 > json.Length)
                            throw new FormatException(
                                "Escape Unicode incompleto.");

                        string hex = json.Substring(index, 4);
                        result.Append((char)int.Parse(
                            hex, NumberStyles.HexNumber,
                            CultureInfo.InvariantCulture));

                        index += 4;
                        break;

                    default:
                        throw new FormatException(
                            "Escape JSON no reconocido: " + escaped);
                }
            }

            throw new FormatException(
                "Cadena JSON sin cerrar.");
        }

        private double ParseNumber()
        {
            int start = index;

            while (index < json.Length)
            {
                char c = json[index];

                if (char.IsDigit(c) ||
                    c == '-' || c == '+' ||
                    c == '.' || c == 'e' || c == 'E')
                    index++;
                else
                    break;
            }

            string number = json.Substring(start, index - start);

            double result;

            if (!double.TryParse(
                number,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out result))
                throw new FormatException(
                    "Número JSON no válido: " + number);

            return result;
        }

        private void ReadLiteral(string literal)
        {
            if (index + literal.Length > json.Length ||
                json.Substring(index, literal.Length) != literal)
                throw new FormatException(
                    "Literal JSON no válido.");

            index += literal.Length;
        }

        private void SkipWhitespace()
        {
            while (index < json.Length &&
                char.IsWhiteSpace(json[index]))
                index++;
        }

        private char Peek()
        {
            return index < json.Length ? json[index] : '\0';
        }

        private void Expect(char expected)
        {
            SkipWhitespace();

            if (index >= json.Length ||
                json[index] != expected)
                throw new FormatException(
                    "Se esperaba el carácter '" + expected + "'.");

            index++;
        }
    }
}
