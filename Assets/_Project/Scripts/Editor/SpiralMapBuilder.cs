using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using RhythmRogue.Map;

namespace RhythmRogue.Editor
{
    /// <summary>
    /// RhythmRogue > Build Spiral Map. Sets up the world-space spiral map in MapScene: imports the
    /// Sanctum map art and altar sheet as pixel sprites (the sheet is sliced into its frames),
    /// creates the Sanctum MapTheme, builds the SpiralMap hierarchy and wires it to MapScreen and
    /// the camera. Safe to run again: it reuses what already exists and keeps theme edits.
    /// </summary>
    public static class SpiralMapBuilder
    {
        private const string UndoName = "Build Spiral Map";
        private const string ScenePath = "Assets/_Project/Scenes/MapScene.unity";
        private const string MapArtPath = "Assets/_Project/Art/Map/sanctum-spiral-map.png";
        private const string AltarSheetPath = "Assets/_Project/Art/Map/sanctum-altar-fx.png";
        private const string ThemeFolder = "Assets/_Project/Data/MapThemes";
        private const string ThemePath = ThemeFolder + "/SanctumMapTheme.asset";
        private const string RootName = "SpiralMap";
        private const int AltarFrameWidth = 92;
        private const int AltarFrameHeight = 72;

        /// <summary>Builds or refreshes the spiral map in MapScene.</summary>
        [MenuItem("RhythmRogue/Build Spiral Map")]
        public static void Build()
        {
            if (!OpenMapScene()) return;

            var screen = Object.FindFirstObjectByType<MapScreen>(FindObjectsInactive.Include);
            if (screen == null)
            {
                EditorUtility.DisplayDialog(UndoName, "MapScene has no MapScreen object.", "OK");
                return;
            }

            Sprite mapSprite = ImportMapArt();
            Sprite[] altarFrames = ImportAltarFrames();
            MapTheme theme = LoadOrCreateTheme(mapSprite, altarFrames);

            SpiralMapView view = BuildHierarchy(theme);
            Assign(screen, "_spiralView", view);
            SetupCamera(view);

            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            Selection.activeGameObject = view.gameObject;
            Debug.Log($"[SpiralMapBuilder] Spiral map built: {altarFrames.Length} altar frames, theme at {ThemePath}. Save the scene to keep it.");
        }

        // ------------------------------------------------------------
        // Scene
        // ------------------------------------------------------------

        private static bool OpenMapScene()
        {
            if (EditorSceneManager.GetActiveScene().path == ScenePath) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return true;
        }

        private static SpiralMapView BuildHierarchy(MapTheme theme)
        {
            var view = Object.FindFirstObjectByType<SpiralMapView>(FindObjectsInactive.Include);
            if (view == null)
            {
                var go = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(go, UndoName);
                view = Undo.AddComponent<SpiralMapView>(go);
            }
            GameObject root = view.gameObject;
            GetOrAdd<MapBeat>(root);

            Undo.RecordObject(root.transform, UndoName);
            root.transform.position = Vector3.zero;

            var mapArt = GetOrAdd<SpriteRenderer>(Child(root.transform, "MapArt").gameObject);
            Undo.RecordObject(mapArt, UndoName);
            mapArt.sprite = theme.mapSprite;
            mapArt.sortingOrder = 0;

            // Same order and offset SpiralMapView uses at runtime, so the scene view matches Play mode.
            Transform altarTransform = Child(root.transform, "Altar");
            var altar = GetOrAdd<SpriteRenderer>(altarTransform.gameObject);
            Undo.RecordObject(altar, UndoName);
            Undo.RecordObject(altarTransform, UndoName);
            altar.sprite = theme.altarFrames != null && theme.altarFrames.Length > 0 ? theme.altarFrames[0] : null;
            altar.sortingOrder = 100 + SpiralLayout.BossPixel.y + 6;
            altarTransform.localPosition = new Vector3(theme.altarOffset.x, -theme.altarOffset.y, 0f) / SpiralLayout.PixelsPerUnit;

            Transform paths = Child(root.transform, "Paths");
            Transform nodes = Child(root.transform, "Nodes");

            var so = new SerializedObject(view);
            so.FindProperty("_theme").objectReferenceValue = theme;
            so.FindProperty("_mapArt").objectReferenceValue = mapArt;
            so.FindProperty("_altar").objectReferenceValue = altar;
            so.FindProperty("_pathRoot").objectReferenceValue = paths;
            so.FindProperty("_nodeRoot").objectReferenceValue = nodes;
            so.ApplyModifiedProperties();
            return view;
        }

        private static void SetupCamera(SpiralMapView view)
        {
            Camera cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                Debug.LogWarning("[SpiralMapBuilder] No camera in MapScene. Add SpiralMapCamera to it by hand.");
                return;
            }
            var follow = GetOrAdd<SpiralMapCamera>(cam.gameObject);
            Assign(follow, "_view", view);
        }

        // ------------------------------------------------------------
        // Assets
        // ------------------------------------------------------------

        private static Sprite ImportMapArt()
        {
            var importer = AssetImporter.GetAtPath(MapArtPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SpiralMapBuilder] Map art not found at {MapArtPath}.");
                return null;
            }

            ConfigurePixelSprite(importer, SpriteImportMode.Single);
            importer.SaveAndReimport();

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(MapArtPath);
            if (texture != null && (texture.width != SpiralLayout.MapWidth || texture.height != SpiralLayout.MapHeight))
                Debug.LogWarning($"[SpiralMapBuilder] Map art is {texture.width}x{texture.height}, expected " +
                                 $"{SpiralLayout.MapWidth}x{SpiralLayout.MapHeight}. Nodes won't line up with the track.");
            return AssetDatabase.LoadAssetAtPath<Sprite>(MapArtPath);
        }

        /// <summary>Slices the altar sheet into 92 x 72 frames, read left to right, top to bottom.</summary>
        private static Sprite[] ImportAltarFrames()
        {
            var importer = AssetImporter.GetAtPath(AltarSheetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SpiralMapBuilder] Altar sheet not found at {AltarSheetPath}.");
                return new Sprite[0];
            }

            ConfigurePixelSprite(importer, SpriteImportMode.Multiple);
            importer.SaveAndReimport();

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AltarSheetPath);
            int columns = texture.width / AltarFrameWidth;
            int rows = texture.height / AltarFrameHeight;
            if (columns * rows == 0 || texture.width % AltarFrameWidth != 0 || texture.height % AltarFrameHeight != 0)
                Debug.LogWarning($"[SpiralMapBuilder] Altar sheet is {texture.width}x{texture.height}, which isn't a grid of " +
                                 $"{AltarFrameWidth}x{AltarFrameHeight} frames. Only whole frames are used.");

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            // Keep the ids of frames that already exist, so references to them survive a rebuild.
            var existing = new Dictionary<string, GUID>();
            foreach (SpriteRect old in provider.GetSpriteRects()) existing[old.name] = old.spriteID;
            string baseName = System.IO.Path.GetFileNameWithoutExtension(AltarSheetPath);
            var rects = new List<SpriteRect>();
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    string frameName = $"{baseName}_{rects.Count}";
                    rects.Add(new SpriteRect
                    {
                        name = frameName,
                        rect = new Rect(column * AltarFrameWidth, texture.height - (row + 1) * AltarFrameHeight, AltarFrameWidth, AltarFrameHeight),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        spriteID = existing.TryGetValue(frameName, out GUID id) ? id : GUID.Generate(),
                    });
                }
            }

            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?
                .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            provider.Apply();
            importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(AltarSheetPath)
                .OfType<Sprite>()
                .OrderByDescending(s => s.rect.y)
                .ThenBy(s => s.rect.x)
                .ToArray();
        }

        private static void ConfigurePixelSprite(TextureImporter importer, SpriteImportMode mode)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
            importer.spritePixelsPerUnit = SpiralLayout.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        private static MapTheme LoadOrCreateTheme(Sprite mapSprite, Sprite[] altarFrames)
        {
            var theme = AssetDatabase.LoadAssetAtPath<MapTheme>(ThemePath);
            if (theme == null)
            {
                EnsureFolder(ThemeFolder);
                theme = ScriptableObject.CreateInstance<MapTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }

            // Only fill empty slots, so art swapped in by hand isn't overwritten on a rebuild.
            if (theme.mapSprite == null) theme.mapSprite = mapSprite;
            if (theme.altarFrames == null || theme.altarFrames.Length == 0 || theme.altarFrames.Any(f => f == null))
                theme.altarFrames = altarFrames;

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return theme;
        }

        private static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string part in path.Split('/').Skip(1))
            {
                string next = $"{current}/{part}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, part);
                current = next;
            }
        }

        // ------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var component = go.GetComponent<T>();
            return component != null ? component : Undo.AddComponent<T>(go);
        }

        private static Transform Child(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null) return child;

            var go = new GameObject(childName);
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            Undo.SetTransformParent(go.transform, parent, UndoName);
            go.transform.localPosition = Vector3.zero;
            return go.transform;
        }

        private static void Assign(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
            {
                Debug.LogError($"[SpiralMapBuilder] {target.GetType().Name} has no field '{property}'.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
    }
}
