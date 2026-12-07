using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Aseprite;
using UnityEngine;
using RhythmRogue.Battle;
using RhythmRogue.Data;

namespace RhythmRogue.Editor
{
    /// <summary>
    /// RhythmRogue > Build Sanctum Battle Background. Imports the Sanctum layers from Art/Battle/Sanctum
    /// (.aseprite or .png, 384x216), fills the Sanctum BattleBackgroundTheme, links it to the Sanctum
    /// Area and sets it as BattleScene's default. Safe to run again after redrawing: it refreshes the
    /// frames and keeps animation settings changed by hand on the theme.
    /// RhythmRogue > Use Ritual Chamber As Sanctum Background moves the Ritual Chamber from BattleScene
    /// into a prefab on the same theme, so the Sanctum background comes from its Area.
    /// </summary>
    public static class BattleBackgroundBuilder
    {
        private const string MenuName = "Build Sanctum Battle Background";
        private const string ArtFolder = "Assets/_Project/Art/Battle/Sanctum";
        private const string ThemeFolder = "Assets/_Project/Data/BattleBackgrounds";
        private const string ThemePath = ThemeFolder + "/SanctumBattleBackground.asset";
        private const string AreaPath = "Assets/_Project/SCO/Enemy/Area_Sanctum/Area_Sanctum.asset";
        private const string ScenePath = "Assets/_Project/Scenes/BattleScene.unity";
        private const string ChamberMenuName = "Use Ritual Chamber As Sanctum Background";
        private const string ChamberName = "RitualChamber";
        private const string ChamberPrefabPath = "Assets/RitualChamber/RitualChamber.prefab";
        private const int PixelsPerUnit = 32;

        /// <summary>A layer the builder knows: its file name and the animation it starts with.</summary>
        private readonly struct Preset
        {
            public readonly string Name;
            public readonly string File;
            public readonly BackgroundAnimation Animation;
            public readonly int BeatsPerFrame;
            public readonly float FrameSeconds;

            public Preset(string name, string file, BackgroundAnimation animation, int beatsPerFrame = 1, float frameSeconds = 0.15f)
            {
                Name = name;
                File = file;
                Animation = animation;
                BeatsPerFrame = beatsPerFrame;
                FrameSeconds = frameSeconds;
            }

            /// <summary>A new theme layer with this preset's starting settings.</summary>
            public BattleBackgroundTheme.Layer CreateLayer() => new()
            {
                name = Name,
                animation = Animation,
                beatsPerFrame = BeatsPerFrame,
                frameSeconds = FrameSeconds,
            };
        }

        /// <summary>The Sanctum layers, back to front, matching the files in the vault note.</summary>
        private static readonly Preset[] Presets =
        {
            new("Background", "sanctum-battle-bg", BackgroundAnimation.Static),
            new("Sigil", "sanctum-battle-sigil", BackgroundAnimation.BeatLoop, beatsPerFrame: 1),
            new("Crowd", "sanctum-battle-crowd", BackgroundAnimation.BeatLoop, beatsPerFrame: 2),
            new("Flames", "sanctum-battle-flames", BackgroundAnimation.TimeLoop, frameSeconds: 0.15f),
        };

        /// <summary>Builds or refreshes the Sanctum battle background and wires it up.</summary>
        [MenuItem("RhythmRogue/" + MenuName)]
        public static void Build()
        {
            EnsureFolder(ArtFolder);
            BattleBackgroundTheme theme = LoadOrCreateTheme();

            var layers = new List<BattleBackgroundTheme.Layer>(theme.layers ?? new BattleBackgroundTheme.Layer[0]);
            var missing = new List<string>();
            foreach (Preset preset in Presets)
            {
                BattleBackgroundTheme.Layer layer = layers.Find(l => l != null && l.name == preset.Name);
                if (layer == null)
                {
                    layer = preset.CreateLayer();
                    layers.Add(layer);
                }

                Sprite[] frames = ImportFrames(preset.File);
                if (frames.Length > 0) layer.frames = frames;
                else missing.Add(preset.File);
            }

            theme.layers = layers.ToArray();
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();

            LinkArea(theme);
            if (!LinkScene(theme)) return;

            string found = missing.Count == 0 ? "all layers found" : $"not found in {ArtFolder}: {string.Join(", ", missing)}";
            Debug.Log($"[BattleBackgroundBuilder] Sanctum battle background built ({found}). Save BattleScene to keep it.");
        }

        /// <summary>
        /// Saves the RitualChamber in BattleScene as a prefab, puts it on the Sanctum theme and removes it
        /// from the scene. Run it again after Tools > Ritual Chamber > Build In Scene to refresh the prefab.
        /// </summary>
        [MenuItem("RhythmRogue/" + ChamberMenuName)]
        public static void UseRitualChamber()
        {
            if (!OpenBattleScene()) return;

            var scene = EditorSceneManager.GetActiveScene();
            GameObject chamber = scene.GetRootGameObjects().FirstOrDefault(go => go.name == ChamberName);
            if (chamber != null)
            {
                if (PrefabUtility.SaveAsPrefabAsset(chamber, ChamberPrefabPath) == null)
                {
                    Debug.LogError($"[BattleBackgroundBuilder] Could not save {ChamberName} to {ChamberPrefabPath}. BattleScene was not changed.");
                    return;
                }
                Object.DestroyImmediate(chamber);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChamberPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[BattleBackgroundBuilder] No {ChamberName} in BattleScene and no prefab at {ChamberPrefabPath}. " +
                               "Run Tools > Ritual Chamber > Build In Scene first.");
                return;
            }

            BattleBackgroundTheme theme = LoadOrCreateTheme();
            theme.prefab = prefab;
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();

            LinkArea(theme);
            LinkScene(theme);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[BattleBackgroundBuilder] Ritual Chamber is now the Sanctum battle background ({ChamberPrefabPath}). BattleScene saved.");
        }

        // ------------------------------------------------------------
        // Art
        // ------------------------------------------------------------

        /// <summary>Finds file.aseprite (or file.png) in the art folder, fixes its import settings and returns its frames in order.</summary>
        private static Sprite[] ImportFrames(string file)
        {
            string path = $"{ArtFolder}/{file}.aseprite";
            if (AssetImporter.GetAtPath(path) is AsepriteImporter aseprite)
            {
                ConfigureAseprite(aseprite, path);
            }
            else
            {
                path = $"{ArtFolder}/{file}.png";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter)) return new Sprite[0];
                CheckPngSize(path);
            }

            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(FrameNumber).ToArray();
        }

        /// <summary>Sets what every background layer needs (32 PPU, one sprite per frame, centre pivot on the full canvas) and reimports if anything was off.</summary>
        private static void ConfigureAseprite(AsepriteImporter importer, string path)
        {
            bool wrong = !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)
                         || importer.importMode != FileImportModes.AnimatedSprite
                         || importer.layerImportMode != LayerImportModes.MergeFrame
                         || importer.pivotSpace != PivotSpaces.Canvas
                         || importer.pivotAlignment != SpriteAlignment.Center
                         || importer.filterMode != FilterMode.Point;
            if (wrong)
            {
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.importMode = FileImportModes.AnimatedSprite;
                importer.layerImportMode = LayerImportModes.MergeFrame;
                // Canvas space keeps trimmed frames lined up with the full 384x216 canvas.
                importer.pivotSpace = PivotSpaces.Canvas;
                importer.pivotAlignment = SpriteAlignment.Center;
                importer.filterMode = FilterMode.Point;
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }

            Vector2 canvas = importer.canvasSize;
            if ((int)canvas.x != BattleBackgroundTheme.Width || (int)canvas.y != BattleBackgroundTheme.Height)
                Debug.LogWarning($"[BattleBackgroundBuilder] {path} is {canvas.x}x{canvas.y}, expected " +
                                 $"{BattleBackgroundTheme.Width}x{BattleBackgroundTheme.Height}. It won't fill the screen.");
        }

        /// <summary>Warns when a PNG layer isn't the full 384x216 screen.</summary>
        private static void CheckPngSize(string path)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null && (texture.width != BattleBackgroundTheme.Width || texture.height != BattleBackgroundTheme.Height))
                Debug.LogWarning($"[BattleBackgroundBuilder] {path} is {texture.width}x{texture.height}, expected " +
                                 $"{BattleBackgroundTheme.Width}x{BattleBackgroundTheme.Height}. It won't fill the screen.");
        }

        /// <summary>The number at the end of a sprite's name ("Frame_3" is 3), so frames play in order.</summary>
        private static int FrameNumber(Sprite sprite)
        {
            Match match = Regex.Match(sprite.name, @"(\d+)$");
            return match.Success ? int.Parse(match.Groups[1].Value) : 0;
        }

        // ------------------------------------------------------------
        // Wiring
        // ------------------------------------------------------------

        /// <summary>Loads the Sanctum theme, or creates an empty one.</summary>
        private static BattleBackgroundTheme LoadOrCreateTheme()
        {
            var theme = AssetDatabase.LoadAssetAtPath<BattleBackgroundTheme>(ThemePath);
            if (theme != null) return theme;

            EnsureFolder(ThemeFolder);
            theme = ScriptableObject.CreateInstance<BattleBackgroundTheme>();
            AssetDatabase.CreateAsset(theme, ThemePath);
            return theme;
        }

        /// <summary>Gives the Sanctum Area this background, unless it already has one.</summary>
        private static void LinkArea(BattleBackgroundTheme theme)
        {
            var area = AssetDatabase.LoadAssetAtPath<Area>(AreaPath);
            if (area == null)
            {
                Debug.LogWarning($"[BattleBackgroundBuilder] Sanctum Area not found at {AreaPath}. Assign the background on the Area by hand.");
                return;
            }
            if (area.battleBackground != null) return;

            area.battleBackground = theme;
            EditorUtility.SetDirty(area);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Sets the background as BattleScene's default, so playing the scene directly shows it. False if the user cancelled the scene switch.</summary>
        private static bool LinkScene(BattleBackgroundTheme theme)
        {
            if (!OpenBattleScene()) return false;

            var manager = Object.FindFirstObjectByType<BattleManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                Debug.LogWarning("[BattleBackgroundBuilder] BattleScene has no BattleManager. Assign the default background by hand.");
                return true;
            }

            var so = new SerializedObject(manager);
            SerializedProperty prop = so.FindProperty("_defaultBackground");
            if (prop.objectReferenceValue != null) return true;

            prop.objectReferenceValue = theme;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            return true;
        }

        /// <summary>Makes BattleScene the open scene. False if the user cancelled the switch.</summary>
        private static bool OpenBattleScene()
        {
            if (EditorSceneManager.GetActiveScene().path == ScenePath) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return true;
        }

        /// <summary>Creates every missing folder in an Assets path.</summary>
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
    }
}
