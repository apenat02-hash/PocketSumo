using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;

[Serializable]
public class PSMNormalPreviewRoot
{
    public PSMNormalPreviewMap mapData;
}

[Serializable]
public class PSMNormalPreviewMap
{
    public int map_id;
    public string map_name;
    public int tileset_id;
    public int width;
    public int height;
    public int[] data;
}

public static class Map003NormalTilePreview
{
    private const string BasePath = "Assets/External/PokemonAnil_Referencia";
    private const string JsonPath = BasePath + "/Mapas/Map003.json";
    private const string TilesetPath = BasePath + "/Graphics/Tilesets/";
    private const string GeneratedPath = BasePath + "/Generated";
    private const string OutputPath = GeneratedPath + "/Ruta1_NormalPreview";
    private const int TileSize = 32;
    private const int TilesPerRow = 8;
    private const int RowsPerPage = 256; // 8192 / 32

    [MenuItem("PocketSumo/Crear preview Ruta 1 (solo tiles normales)")]
    public static void CreatePreview()
    {
        TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
        if (json == null)
        {
            Debug.LogError("No se encuentra Map003.json en: " + JsonPath);
            return;
        }

        PSMNormalPreviewRoot root;
        try
        {
            root = JsonUtility.FromJson<PSMNormalPreviewRoot>(json.text);
        }
        catch (Exception e)
        {
            Debug.LogError("No se pudo interpretar Map003.json: " + e.Message);
            return;
        }

        if (root == null || root.mapData == null || root.mapData.data == null)
        {
            Debug.LogError("Map003.json no contiene mapData.data válido.");
            return;
        }

        PSMNormalPreviewMap map = root.mapData;
        int layerSize = map.width * map.height;
        if (map.width <= 0 || map.height <= 0 || map.data.Length != layerSize * 3)
        {
            Debug.LogError("Las dimensiones o el número de datos no coinciden con 3 capas.");
            return;
        }

        if (!EnsureFolder("Assets/External" ) ||
            !EnsureFolder(BasePath) ||
            !EnsureFolder(GeneratedPath))
        {
            Debug.LogError("No se pudo preparar la carpeta Generated.");
            return;
        }

        string[] pagePaths =
        {
            TilesetPath + "Exterior1_part00.png",
            TilesetPath + "Exterior1_part01.png",
            TilesetPath + "Exterior1_part02.png"
        };

        Texture2D[] pages = new Texture2D[pagePaths.Length];
        for (int i = 0; i < pagePaths.Length; i++)
        {
            if (!PrepareTexture(pagePaths[i])) return;
            pages[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(pagePaths[i]);
            if (pages[i] == null || pages[i].width != 256)
            {
                Debug.LogError("No se pudo cargar la página del tileset o su ancho no es 256 px: " + pagePaths[i]);
                return;
            }
        }

        if (pages[0].height != 8192 || pages[1].height != 8192 || pages[2].height != 6986)
        {
            Debug.LogError("Las páginas no tienen los tamaños esperados (8192, 8192 y 6986 px de alto). Comprueba que has extraído el ZIP de partes de Exterior1.");
            return;
        }

        // Guardamos/preguntamos por cualquier escena abierta ANTES de borrar
        // la carpeta generada, por si el usuario está viendo el preview anterior.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.Log("Importación cancelada porque no se guardaron los cambios de la escena actual.");
            return;
        }

        if (AssetDatabase.IsValidFolder(OutputPath))
        {
            bool replace = EditorUtility.DisplayDialog(
                "Preview de Ruta 1 ya existe",
                "Se borrará únicamente la carpeta generada Ruta1_NormalPreview para crearla de nuevo. No se tocarán tus escenas originales.",
                "Regenerar", "Cancelar");
            if (!replace) return;
            AssetDatabase.DeleteAsset(OutputPath);
        }

        AssetDatabase.CreateFolder(GeneratedPath, "Ruta1_NormalPreview");
        string tilesFolder = OutputPath + "/Tiles";
        AssetDatabase.CreateFolder(OutputPath, "Tiles");

        Dictionary<int, Tile> tileAssets = new Dictionary<int, Tile>();
        HashSet<int> requiredIds = new HashSet<int>();
        int skippedAutotiles = 0;
        int emptyTiles = 0;

        foreach (int id in map.data)
        {
            if (id == 0) emptyTiles++;
            else if (id >= 48 && id <= 383) skippedAutotiles++;
            else if (id >= 384) requiredIds.Add(id);
            else
            {
                Debug.LogError("Se encontró un ID de tile no reconocido: " + id);
                return;
            }
        }

        foreach (int id in requiredIds)
        {
            int tileIndex = id - 384;
            int column = tileIndex % TilesPerRow;
            int row = tileIndex / TilesPerRow;
            int pageIndex = row / RowsPerPage;
            int rowInPage = row % RowsPerPage;

            if (pageIndex < 0 || pageIndex >= pages.Length)
            {
                Debug.LogError("El ID " + id + " apunta fuera de las páginas disponibles de Exterior1.");
                return;
            }

            Texture2D texture = pages[pageIndex];
            int pixelY = texture.height - ((rowInPage + 1) * TileSize);
            Rect rect = new Rect(column * TileSize, pixelY, TileSize, TileSize);

            if (pixelY < 0 || pixelY + TileSize > texture.height)
            {
                Debug.LogError("El ID " + id + " apunta a un recorte fuera de la imagen.");
                return;
            }

            Sprite sprite = Sprite.Create(
                texture, rect, new Vector2(0.5f, 0.5f), TileSize,
                0, SpriteMeshType.FullRect);
            sprite.name = "Exterior1_Tile_" + id;

            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = "Tile_" + id;
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;

            string assetPath = tilesFolder + "/Tile_" + id + ".asset";
            AssetDatabase.CreateAsset(tile, assetPath);
            AssetDatabase.AddObjectToAsset(sprite, assetPath);
            EditorUtility.SetDirty(tile);
            tileAssets.Add(id, tile);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // IMPORTANTE: tras Refresh no reutilizamos las referencias Tile creadas
        // antes. Volvemos a obtenerlas desde AssetDatabase para garantizar que
        // SetTile recibe los assets persistidos en el proyecto.
        Dictionary<int, Tile> reloadedTileAssets = new Dictionary<int, Tile>();
        foreach (int id in requiredIds)
        {
            string assetPath = tilesFolder + "/Tile_" + id + ".asset";
            Tile reloadedTile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            if (reloadedTile == null)
            {
                Debug.LogError("No se pudo volver a cargar el Tile " + id + " desde " + assetPath);
                return;
            }
            if (reloadedTile.sprite == null)
            {
                Debug.LogError("El Tile " + id + " se ha guardado sin Sprite asignado: " + assetPath);
                return;
            }
            reloadedTileAssets.Add(id, reloadedTile);
        }
        tileAssets = reloadedTileAssets;

        // Comprobación previa a cambiar de escena. Si falta algún recurso,
        // detenemos la importación sin dejar una escena nueva a medio crear.
        HashSet<int> unresolvedIds = new HashSet<int>();
        foreach (int id in map.data)
        {
            if (id < 384) continue; // Vacíos y autotiles.

            if (!tileAssets.TryGetValue(id, out Tile validTile) || validTile == null)
            {
                // Respaldo: cargar el asset directamente desde su ruta y,
                // si el tipo principal no se resuelve, inspeccionar subassets.
                string expectedPath = tilesFolder + "/Tile_" + id + ".asset";
                Tile directTile = AssetDatabase.LoadAssetAtPath<Tile>(expectedPath);
                if (directTile == null)
                {
                    UnityEngine.Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(expectedPath);
                    foreach (UnityEngine.Object candidate in allAssets)
                    {
                        if (candidate is Tile candidateTile)
                        {
                            directTile = candidateTile;
                            break;
                        }
                    }
                }

                if (directTile != null && directTile.sprite != null)
                    tileAssets[id] = directTile;
                else
                    unresolvedIds.Add(id);
            }
        }

        if (unresolvedIds.Count > 0)
        {
            List<int> missing = new List<int>(unresolvedIds);
            missing.Sort();
            Debug.LogError(
                "PREVIEW CANCELADO ANTES DE CAMBIAR DE ESCENA. Faltan " + missing.Count +
                " recursos Tile. Primeros ID ausentes: " + string.Join(", ", missing.GetRange(0, Math.Min(20, missing.Count))) +
                ". Carpeta comprobada: " + tilesFolder +
                ". Para el ID 753 se esperaba: " + tilesFolder + "/Tile_753.asset");
            return;
        }

        Debug.Log("Comprobación previa correcta: " + tileAssets.Count +
            " recursos Tile disponibles; ID 753 presente=" + tileAssets.ContainsKey(753));

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Ruta1_NormalPreview";
        SceneManager.SetActiveScene(scene);

        // Cambiar a una escena nueva puede invalidar referencias UnityEngine.Object
        // temporales mantenidas en memoria. Recuperamos los Tile desde sus assets
        // persistentes después del cambio de escena, justo antes de usarlos.
        foreach (int id in requiredIds)
        {
            Tile persistentTile = LoadPersistentTile(id, tilesFolder);
            if (persistentTile == null)
            {
                Debug.LogError("Tras abrir la escena nueva no se pudo recuperar el Tile " + id +
                    " desde " + tilesFolder + ". Se cancela antes de pintar.");
                return;
            }
            tileAssets[id] = persistentTile;
        }

        GameObject gridObject = new GameObject("Grid_Ruta1");
        Grid grid = gridObject.AddComponent<Grid>();
        grid.cellSize = Vector3.one;
        grid.cellLayout = GridLayout.CellLayout.Rectangle;

        int placedNormalTiles = 0;
        for (int layer = 0; layer < 3; layer++)
        {
            GameObject layerObject = new GameObject("Layer " + (layer + 1) + " - tiles normales");
            layerObject.transform.SetParent(gridObject.transform, false);

            Tilemap tilemap = layerObject.AddComponent<Tilemap>();
            TilemapRenderer renderer = layerObject.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = layer;
            tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);

            int start = layer * layerSize;
            int expectedThisLayer = 0;
            for (int y = 0; y < map.height; y++)
            {
                for (int x = 0; x < map.width; x++)
                {
                    int id = map.data[start + (y * map.width) + x];
                    if (id < 384) continue; // Los autotiles se añadirán en otra fase.

                    if (!tileAssets.TryGetValue(id, out Tile tile) || tile == null ||
                        !EditorUtility.IsPersistent(tile) || tile.sprite == null)
                    {
                        bool hadKey = tileAssets.ContainsKey(id);
                        string assetPath = tilesFolder + "/Tile_" + id + ".asset";
                        tile = LoadPersistentTile(id, tilesFolder);
                        if (tile == null)
                        {
                            Debug.LogError("No se pudo recuperar el Tile " + id +
                                " al pintar la capa " + (layer + 1) +
                                ". Clave previa=" + hadKey +
                                ". Ruta comprobada: " + assetPath +
                                ". No se guardará un mapa incompleto.");
                            return;
                        }
                        tileAssets[id] = tile;
                    }

                    Vector3Int cell = new Vector3Int(x, map.height - 1 - y, 0);
                    tilemap.SetTile(cell, tile);
                    if (tilemap.GetTile(cell) == null)
                    {
                        Debug.LogError("Unity no confirmó el Tile " + id + " en la celda " + cell +
                            " de la capa " + (layer + 1) + ". Se cancela el preview.");
                        return;
                    }
                    expectedThisLayer++;
                    placedNormalTiles++;
                }
            }

            tilemap.RefreshAllTiles();
            tilemap.CompressBounds();
            EditorUtility.SetDirty(tilemap);

            // Verificación inmediata: GetUsedTilesCount cuenta tipos de Tile distintos,
            // no el total de casillas pintadas.
            int usedTileTypes = tilemap.GetUsedTilesCount();
            if (expectedThisLayer > 0 && usedTileTypes == 0)
            {
                Debug.LogError("La capa " + (layer + 1) + " debía recibir " + expectedThisLayer +
                    " casillas, pero Unity informa de cero tipos de Tile usados. Se cancela el guardado para evitar una escena vacía.");
                return;
            }
            Debug.Log("Capa " + (layer + 1) + ": casillas colocadas=" + expectedThisLayer +
                ", tipos de Tile usados=" + usedTileTypes + ", límites=" + tilemap.cellBounds);
        }

        GameObject cameraObject = new GameObject("Main Camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = map.height * 0.5f + 1f;
        camera.transform.position = new Vector3((map.width - 1) * 0.5f, (map.height - 1) * 0.5f, -10f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.12f, 0.12f, 0.12f, 1f);

        string scenePath = OutputPath + "/Ruta1_NormalPreview.unity";
        EditorSceneManager.MarkSceneDirty(scene);
        bool sceneSaved = EditorSceneManager.SaveScene(scene, scenePath);
        if (!sceneSaved)
        {
            Debug.LogError("Unity no pudo guardar la escena del preview en: " + scenePath);
            return;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "PREVIEW DE RUTA 1 CREADO\n" +
            "Mapa: " + map.map_name + " (ID " + map.map_id + ")\n" +
            "Dimensiones: " + map.width + " x " + map.height + "\n" +
            "Tiles normales únicos creados: " + tileAssets.Count + "\n" +
            "Tiles normales colocados: " + placedNormalTiles + "\n" +
            "Las 3 capas han superado la comprobación de Tilemap.\n" +
            "Autotiles omitidos temporalmente: " + skippedAutotiles + "\n" +
            "Casillas vacías: " + emptyTiles + "\n" +
            "Escena guardada en: " + scenePath);
    }

    private static Tile LoadPersistentTile(int id, string tilesFolder)
    {
        string assetPath = tilesFolder + "/Tile_" + id + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);

        if (tile == null)
        {
            UnityEngine.Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            foreach (UnityEngine.Object candidate in allAssets)
            {
                if (candidate is Tile candidateTile)
                {
                    tile = candidateTile;
                    break;
                }
            }
        }

        if (tile == null || tile.sprite == null || !EditorUtility.IsPersistent(tile))
            return null;

        return tile;
    }

    private static bool PrepareTexture(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("No se encuentra la imagen: " + path + ". Copia las tres partes de Exterior1 en Graphics/Tilesets.");
            return false;
        }

        bool changed = false;
        if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
        if (!importer.isReadable) { importer.isReadable = true; changed = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
        if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (importer.maxTextureSize < 8192) { importer.maxTextureSize = 8192; changed = true; }
        if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }

        if (changed)
        {
            importer.SaveAndReimport();
        }
        return true;
    }

    private static bool EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return true;

        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string folderName = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) return false;
        AssetDatabase.CreateFolder(parent, folderName);
        return AssetDatabase.IsValidFolder(path);
    }
}
