using System.Collections.Generic;
using RhythmRogue.Intro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RhythmRogue.EditorTools
{
    /// <summary>
    /// Builds the arcade intro blockout from primitives: the hall with its counter and machines,
    /// lights, post effects and the intro camera. Running it again rebuilds the scene from scratch.
    /// The scene renders with its own 3D renderer, so the 2D game scenes are not affected.
    /// </summary>
    public static class ArcadeIntroBlockoutBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/ArcadeIntroBlockout.unity";
        private const string ArtFolder = "Assets/_Project/Art/Intro/Blockout";
        private const string RendererPath = "Assets/Settings/IntroUniversalRenderer.asset";
        private const string PipelinePath = "Assets/Settings/UniversalRP.asset";
        private const string DefaultPostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
        private const string MenuSnapshotPath = ArtFolder + "/MainMenuSnapshot.png";
        private const string ScreenBackPath = "Assets/_Project/Art/Shop/Village/village-shop-back.png";
        private const string ScreenFrontPath = "Assets/_Project/Art/Shop/Village/village-shop-front.png";
        private const float ScreenWidth = 0.6f;

        /// <summary>16:9, like the game, so the screen fills the view exactly when the push-in ends.</summary>
        private const float ScreenHeight = ScreenWidth * 9f / 16f;

        private static readonly string[][] HallColours =
        {
            new[] { "#8a1e2c", "#f2c230", "#ff6a3d" },
            new[] { "#1f3f8a", "#f25f9c", "#38e1ff" },
            new[] { "#1b1b22", "#7a2ee0", "#7bff6a" },
            new[] { "#3a1a5c", "#38e1ff", "#ff3fa4" },
            new[] { "#a04a12", "#2a1f45", "#f5c542" },
            new[] { "#0f5a4a", "#f5f0e0", "#9be7ff" },
        };

        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static int colourIndex;

        /// <summary>Builds and saves the blockout scene, then leaves it open.</summary>
        [MenuItem("RhythmRogue/Arcade Intro/Build Blockout Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(ArtFolder);
            Cache.Clear();
            colourIndex = 0;
            int rendererIndex = EnsureIntroRenderer();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Hex("#1c1530");

            Transform hall = new GameObject("ArcadeHall").transform;
            BuildRoom(Group("Room", hall));
            BuildCounter(Group("PrizeCounter", hall));
            BuildClawMachines(Group("ClawMachines", hall));
            BuildDanceMachine(Group("DanceMachine", hall));
            BuildRacing(Group("Racing", hall));
            BuildAirHockey(Group("AirHockey", hall));
            Transform screen = BuildCabinets(Group("Cabinets", hall));
            BuildNeon(Group("Neon", hall));
            BuildPosters(Group("Posters", hall));
            Volume postEffects = BuildVolume();
            BuildCamera(rendererIndex, screen, postEffects);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[ArcadeIntro] Blockout built at " + ScenePath + ". Press Play: Space restarts, Tab switches resolution.");
        }

        /// <summary>Adds a Forward+ 3D renderer to the pipeline asset once and returns its index.</summary>
        private static int EnsureIntroRenderer()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                data.renderingMode = UnityEngine.Rendering.Universal.RenderingMode.ForwardPlus;
                AssetDatabase.CreateAsset(data, RendererPath);
            }
            if (data.postProcessData == null)
            {
                data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(DefaultPostProcessDataPath);
                EditorUtility.SetDirty(data);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            var serialized = new SerializedObject(pipeline);
            SerializedProperty list = serialized.FindProperty("m_RendererDataList");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == data) return i;
            }
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = data;
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            return list.arraySize - 1;
        }

        private static void BuildRoom(Transform room)
        {
            Material wall = Lit("#2a1f45");
            Material trim = Lit("#8a8fa0");
            Box("Floor", room, new Vector3(6f, -0.01f, 4f), new Vector3(12f, 0.02f, 8f), Carpet());
            Box("Ceiling", room, new Vector3(6f, 3.45f, 4f), new Vector3(12.2f, 0.1f, 8.2f), Lit("#120c22"));
            Box("WallLeft", room, new Vector3(-0.05f, 1.7f, 4f), new Vector3(0.1f, 3.4f, 8f), wall);
            Box("WallRight", room, new Vector3(12.05f, 1.7f, 4f), new Vector3(0.1f, 3.4f, 8f), wall);
            Box("WallBack", room, new Vector3(6f, 1.7f, 8.05f), new Vector3(12.2f, 3.4f, 0.1f), wall);
            Box("WallFrontLeft", room, new Vector3(0.5f, 1.7f, -0.05f), new Vector3(1f, 3.4f, 0.1f), wall);
            Box("WallFrontRight", room, new Vector3(7.1f, 1.7f, -0.05f), new Vector3(9.8f, 3.4f, 0.1f), wall);
            Box("WallAboveDoor", room, new Vector3(1.6f, 2.9f, -0.05f), new Vector3(1.2f, 1f, 0.1f), wall);
            Box("DoorPostLeft", room, new Vector3(1.0f, 1.2f, -0.05f), new Vector3(0.08f, 2.4f, 0.14f), trim);
            Box("DoorPostRight", room, new Vector3(2.2f, 1.2f, -0.05f), new Vector3(0.08f, 2.4f, 0.14f), trim);
            Box("DoorTop", room, new Vector3(1.6f, 2.4f, -0.05f), new Vector3(1.28f, 0.08f, 0.14f), trim);
            Box("Doormat", room, new Vector3(1.6f, 0.005f, 0.5f), new Vector3(1f, 0.01f, 0.7f), Lit("#3a3a44"));
            Box("Pavement", room, new Vector3(1.6f, -0.01f, -1.5f), new Vector3(4f, 0.02f, 3f), Lit("#26262e"));
            Box("ChangeMachine", room, new Vector3(0.3f, 0.8f, 1.0f), new Vector3(0.5f, 1.6f, 0.45f), Lit("#c0c4cc"));
            Box("ChangeMachinePanel", room, new Vector3(0.556f, 1.1f, 1.0f), new Vector3(0.01f, 0.3f, 0.3f), Glow("#7bff6a", 1.5f));
        }

        private static void BuildCounter(Transform counter)
        {
            Box("Base", counter, new Vector3(4.75f, 0.5f, 0.75f), new Vector3(3.5f, 1f, 0.6f), Lit("#7a2335"));
            Box("Top", counter, new Vector3(4.75f, 1.02f, 0.75f), new Vector3(3.6f, 0.04f, 0.66f), Lit("#d8d0c0"));
            Box("FrontStrip", counter, new Vector3(4.75f, 0.9f, 1.055f), new Vector3(3.4f, 0.06f, 0.01f), Glow("#ffd23f", 2f));
            Box("Register", counter, new Vector3(3.6f, 1.17f, 0.7f), new Vector3(0.4f, 0.26f, 0.35f), Lit("#2b2b2b"));
            Box("RegisterScreen", counter, new Vector3(3.6f, 1.24f, 0.88f), new Vector3(0.2f, 0.08f, 0.01f), Glow("#7bff6a", 1.5f));
            Box("TokenMachine", counter, new Vector3(6.85f, 0.8f, 0.3f), new Vector3(0.5f, 1.6f, 0.4f), Lit("#c8263a"));
            Box("TokenMachinePanel", counter, new Vector3(6.85f, 1.15f, 0.505f), new Vector3(0.3f, 0.3f, 0.01f), Glow("#f5c542", 1.8f));
            Box("ShelfBack", counter, new Vector3(4.75f, 1.75f, 0.04f), new Vector3(3.5f, 2.3f, 0.06f), Lit("#2a1f45"));
            Box("PrizeSign", counter, new Vector3(4.75f, 3.05f, 0.06f), new Vector3(2.0f, 0.35f, 0.05f), Glow("#ff3fa4", 2.5f));

            string[] prizeColours = { "#ff6a9a", "#7fd8ff", "#ffe066", "#9b6bff", "#7bff6a", "#ff9f43" };
            var random = new System.Random(3);
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float y = 1.2f + shelf * 0.55f;
                Box("Shelf" + shelf, counter, new Vector3(4.75f, y, 0.2f), new Vector3(3.4f, 0.03f, 0.26f), Lit("#d8d0c0"));
                for (int i = 0; i < 12; i++)
                {
                    float size = 0.14f + (float)random.NextDouble() * 0.1f;
                    float x = 3.2f + i * 0.28f + (float)random.NextDouble() * 0.05f;
                    Box("Prize", counter, new Vector3(x, y + 0.015f + size * 0.5f, 0.2f), Vector3.one * size, Lit(prizeColours[random.Next(prizeColours.Length)]));
                }
            }
            PointLight("CounterLight", counter, new Vector3(4.75f, 2.6f, 1.1f), "#ffd9a0", 1.6f, 4f);
        }

        private static void BuildClawMachines(Transform claws)
        {
            string[] bodies = { "#e0367a", "#2f6fe0", "#e0367a" };
            for (int i = 0; i < 3; i++)
            {
                Transform machine = Group("ClawMachine" + i, claws, new Vector3(7.6f + i * 1.1f, 0f, 0.55f));
                Material body = Lit(bodies[i]);
                Box("Base", machine, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.9f), body);
                Box("Glass", machine, new Vector3(0f, 1.35f, 0f), new Vector3(0.86f, 0.9f, 0.86f), Glow("#9fd8ff", 0.6f));
                Box("Top", machine, new Vector3(0f, 1.9f, 0f), new Vector3(0.9f, 0.2f, 0.9f), body);
                Box("Sign", machine, new Vector3(0f, 1.9f, 0.455f), new Vector3(0.7f, 0.12f, 0.01f), Glow("#fff3b0", 2f));
                PointLight("Light", machine, new Vector3(0f, 1.4f, 0.8f), "#ff9fd8", 0.8f, 2f);
            }
        }

        private static void BuildDanceMachine(Transform dance)
        {
            Box("Tower", dance, new Vector3(1.3f, 1.3f, 7.75f), new Vector3(1.6f, 2.6f, 0.5f), Lit("#1d1240"));
            Box("Screen", dance, new Vector3(1.3f, 1.7f, 7.495f), new Vector3(1.0f, 0.6f, 0.01f), Glow("#ff3fa4", 2f));
            Box("Rail", dance, new Vector3(1.3f, 1.0f, 7.35f), new Vector3(1.8f, 0.05f, 0.05f), Lit("#c0c4cc"));
            for (int i = 0; i < 2; i++)
            {
                float x = 0.85f + i * 0.9f;
                Box("Pad" + i, dance, new Vector3(x, 0.1f, 6.9f), new Vector3(0.85f, 0.2f, 0.85f), Lit("#2b2b33"));
                Box("PadLights" + i, dance, new Vector3(x, 0.205f, 6.9f), new Vector3(0.75f, 0.01f, 0.75f), Glow(i == 0 ? "#38e1ff" : "#ff3fa4", 1.2f));
            }
            PointLight("Light", dance, new Vector3(1.3f, 1.5f, 6.9f), "#ff3fa4", 1f, 3f);
        }

        private static void BuildRacing(Transform racing)
        {
            string[] screens = { "#38e1ff", "#ff6a3d" };
            for (int i = 0; i < 2; i++)
            {
                Transform machine = Group("RacingSeat" + i, racing, new Vector3(11.3f, 0f, 3.2f + i * 1.8f), -90f);
                Material body = Lit(i == 0 ? "#1f3f8a" : "#8a1e2c");
                Material seat = Lit("#3a0f14");
                Box("Housing", machine, new Vector3(0f, 1.1f, -0.45f), new Vector3(1.0f, 2.2f, 0.6f), body);
                Box("Screen", machine, new Vector3(0f, 1.3f, -0.145f), new Vector3(0.8f, 0.45f, 0.01f), Glow(screens[i], 2f));
                Box("Marquee", machine, new Vector3(0f, 2.05f, -0.145f), new Vector3(0.9f, 0.2f, 0.01f), Glow("#f5c542", 1.8f));
                Box("Dash", machine, new Vector3(0f, 0.95f, 0.05f), new Vector3(0.8f, 0.15f, 0.4f), body);
                Box("Wheel", machine, new Vector3(0f, 1.08f, 0.2f), new Vector3(0.32f, 0.32f, 0.04f), Lit("#202020"), 20f);
                Box("Seat", machine, new Vector3(0f, 0.35f, 0.75f), new Vector3(0.6f, 0.7f, 0.6f), seat);
                Box("Backrest", machine, new Vector3(0f, 0.85f, 1.02f), new Vector3(0.6f, 0.9f, 0.12f), seat, -10f);
                PointLight("Light", machine, new Vector3(0f, 1.3f, 0.4f), screens[i], 0.7f, 2f);
            }
        }

        private static void BuildAirHockey(Transform table)
        {
            Vector3 c = new Vector3(5.2f, 0f, 2.85f);
            Material rail = Lit("#c8263a");
            Box("Body", table, c + new Vector3(0f, 0.35f, 0f), new Vector3(1.9f, 0.7f, 1.0f), Lit("#1f3f8a"));
            Box("Surface", table, c + new Vector3(0f, 0.705f, 0f), new Vector3(1.8f, 0.01f, 0.9f), Lit("#dfefff"));
            Box("RailNear", table, c + new Vector3(0f, 0.76f, -0.47f), new Vector3(1.9f, 0.1f, 0.06f), rail);
            Box("RailFar", table, c + new Vector3(0f, 0.76f, 0.47f), new Vector3(1.9f, 0.1f, 0.06f), rail);
            Box("RailLeft", table, c + new Vector3(-0.93f, 0.76f, 0f), new Vector3(0.06f, 0.1f, 1.0f), rail);
            Box("RailRight", table, c + new Vector3(0.93f, 0.76f, 0f), new Vector3(0.06f, 0.1f, 1.0f), rail);
            Box("ScoreRod", table, c + new Vector3(0f, 2.9f, 0f), new Vector3(0.04f, 1.0f, 0.04f), Lit("#c0c4cc"));
            Box("Scoreboard", table, c + new Vector3(0f, 2.3f, 0f), new Vector3(1.0f, 0.3f, 0.12f), Glow("#ff3030", 1.6f));
            PointLight("Light", table, c + new Vector3(0f, 1.6f, 0f), "#cfe8ff", 0.8f, 2.5f);
        }

        /// <summary>Places every arcade cabinet and returns the screen of the player's cabinet.</summary>
        private static Transform BuildCabinets(Transform cabinets)
        {
            Transform target = null;
            for (int i = 0; i < 5; i++) HallCabinet(cabinets, "Left" + i, new Vector3(0.4f, 0f, 2.6f + i * 0.8f), 90f);
            for (int i = 0; i < 10; i++) HallCabinet(cabinets, "Back" + i, new Vector3(3.0f + i * 0.8f, 0f, 7.6f), 180f);
            for (int i = 0; i < 7; i++)
            {
                float x = 2.8f + i * 0.8f;
                HallCabinet(cabinets, "GroupFront" + i, new Vector3(x, 0f, 4.2f), 180f);
                if (i == 3)
                    target = AddScreenImage(Cabinet(cabinets, "PlayerCabinet", new Vector3(x, 0f, 4.95f), 0f, "#423d4d", "#4d5966", "#88985b", "#d8ceae", 1.3f).parent);
                else
                    HallCabinet(cabinets, "GroupBack" + i, new Vector3(x, 0f, 4.95f), 0f);
            }
            return target;
        }

        private static void HallCabinet(Transform parent, string name, Vector3 position, float yaw)
        {
            string[] colours = HallColours[(colourIndex++ * 5) % HallColours.Length];
            Cabinet(parent, name, position, yaw, colours[0], colours[1], colours[2], colours[1], 1.6f);
        }

        /// <summary>Builds one upright cabinet facing its local +Z and returns its screen.</summary>
        private static Transform Cabinet(Transform parent, string name, Vector3 position, float yaw, string body, string side, string screen, string marquee, float screenStrength)
        {
            Transform cabinet = Group(name, parent, position, yaw);
            Material bodyMaterial = Lit(body);
            Material sideMaterial = Lit(side);
            Box("Base", cabinet, new Vector3(0f, 0.475f, 0f), new Vector3(0.7f, 0.95f, 0.75f), bodyMaterial);
            Box("ControlPanel", cabinet, new Vector3(0f, 1.0f, 0.25f), new Vector3(0.7f, 0.1f, 0.35f), bodyMaterial, 15f);
            Box("Upper", cabinet, new Vector3(0f, 1.45f, -0.1f), new Vector3(0.7f, 1.0f, 0.55f), bodyMaterial);
            Box("SideLeft", cabinet, new Vector3(-0.37f, 1.1f, 0f), new Vector3(0.04f, 2.2f, 0.8f), sideMaterial);
            Box("SideRight", cabinet, new Vector3(0.37f, 1.1f, 0f), new Vector3(0.04f, 2.2f, 0.8f), sideMaterial);
            Box("MarqueeBox", cabinet, new Vector3(0f, 2.05f, -0.07f), new Vector3(0.7f, 0.25f, 0.6f), bodyMaterial);
            Box("Marquee", cabinet, new Vector3(0f, 2.05f, 0.235f), new Vector3(0.62f, 0.18f, 0.01f), Glow(marquee, 1.6f));
            Box("ScreenEdge", cabinet, new Vector3(0f, 1.5f, 0.177f), new Vector3(ScreenWidth + 0.08f, ScreenHeight + 0.08f, 0.006f), Lit("#0a0a0a"));
            Transform screenBox = Box("Screen", cabinet, new Vector3(0f, 1.5f, 0.18f), new Vector3(ScreenWidth, ScreenHeight, 0.01f), Glow(screen, screenStrength));
            Box("CoinDoor", cabinet, new Vector3(0f, 0.55f, 0.38f), new Vector3(0.24f, 0.3f, 0.01f), Lit("#1a1a1a"));
            Box("CoinLight", cabinet, new Vector3(-0.05f, 0.62f, 0.386f), new Vector3(0.03f, 0.05f, 0.005f), Glow("#ff3030", 2f));
            PointLight("ScreenGlow", cabinet, new Vector3(0f, 1.5f, 0.55f), screen, 0.6f, 1.8f);
            return screenBox;
        }

        /// <summary>
        /// Puts the game image on the player's cabinet: a quad showing the main menu snapshot, taken with
        /// the CRT overlay on (or a 384x216 stand-in), with sharp pixels. The last frame of the push-in
        /// fills the view with it, so it lines up with the real menu and its CRT overlay.
        /// Returns an anchor on the image surface whose forward points out of the screen.
        /// </summary>
        private static Transform AddScreenImage(Transform cabinet)
        {
            Material material = GetMaterial("PlayerScreen", "Universal Render Pipeline/Unlit", Color.white);
            Texture2D menu = AssetDatabase.LoadAssetAtPath<Texture2D>(MenuSnapshotPath);
            material.SetTexture("_BaseMap", menu != null ? menu : ScreenPlaceholder());
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ScreenImage";
            Object.DestroyImmediate(quad.GetComponent<MeshCollider>());
            quad.transform.SetParent(cabinet, false);
            quad.transform.localPosition = new Vector3(0f, 1.5f, 0.1855f);
            quad.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            quad.transform.localScale = new Vector3(ScreenWidth, ScreenHeight, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = material;
            return Group("ScreenAnchor", cabinet, quad.transform.localPosition);
        }

        /// <summary>Stand-in for the menu: the village shop's back and front layers flattened into one 384x216 image.</summary>
        private static Texture2D ScreenPlaceholder()
        {
            string path = ArtFolder + "/ScreenPlaceholder.asset";
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            Color32[] back = CopyPixels(AssetDatabase.LoadAssetAtPath<Texture2D>(ScreenBackPath));
            Color32[] front = CopyPixels(AssetDatabase.LoadAssetAtPath<Texture2D>(ScreenFrontPath));
            for (int i = 0; i < back.Length; i++)
            {
                back[i] = Color32.Lerp(back[i], front[i], front[i].a / 255f);
                back[i].a = 255;
            }

            var texture = new Texture2D(384, 216, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(back);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        /// <summary>Reads a texture's pixels through the GPU, so it works without Read/Write enabled on the import.</summary>
        private static Color32[] CopyPixels(Texture2D source)
        {
            RenderTexture target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, target);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Color32[] pixels = copy.GetPixels32();
            Object.DestroyImmediate(copy);
            return pixels;
        }

        private static void BuildNeon(Transform neon)
        {
            Box("TubeLeft", neon, new Vector3(0.15f, 3.3f, 4f), new Vector3(0.06f, 0.06f, 7.6f), Glow("#ff3fa4", 3f));
            Box("TubeRight", neon, new Vector3(11.85f, 3.3f, 4f), new Vector3(0.06f, 0.06f, 7.6f), Glow("#38e1ff", 3f));
            Box("TubeBack", neon, new Vector3(6f, 3.3f, 7.9f), new Vector3(11.4f, 0.06f, 0.06f), Glow("#ffd23f", 3f));
            foreach (float z in new[] { 1.5f, 4f, 6.5f })
            {
                PointLight("Pink", neon, new Vector3(0.6f, 2.9f, z), "#ff3fa4", 1.2f, 5f);
                PointLight("Cyan", neon, new Vector3(11.4f, 2.9f, z), "#38e1ff", 1.2f, 5f);
            }
            PointLight("YellowLeft", neon, new Vector3(4f, 2.9f, 7.3f), "#ffd23f", 0.8f, 4f);
            PointLight("YellowRight", neon, new Vector3(8f, 2.9f, 7.3f), "#ffd23f", 0.8f, 4f);
        }

        private static void BuildPosters(Transform posters)
        {
            string[] colours = { "#ff6a3d", "#38e1ff", "#f5c542", "#7a2ee0", "#7bff6a", "#ff3fa4" };
            int next = 0;
            Material NextPoster() => Lit(colours[next++ % colours.Length]);
            for (int i = 0; i < 4; i++) Box("PosterLeft" + i, posters, new Vector3(0.006f, 2.6f, 2.6f + i * 1.0f), new Vector3(0.01f, 0.8f, 0.6f), NextPoster());
            for (int i = 0; i < 3; i++) Box("PosterFront" + i, posters, new Vector3(7.6f + i * 1.1f, 2.55f, 0.006f), new Vector3(0.6f, 0.8f, 0.01f), NextPoster());
            for (int i = 0; i < 2; i++) Box("PosterRight" + i, posters, new Vector3(11.994f, 2.6f, 3.2f + i * 1.8f), new Vector3(0.01f, 0.8f, 0.6f), NextPoster());
            for (int i = 0; i < 4; i++) Box("PosterBack" + i, posters, new Vector3(3.6f + i * 1.9f, 2.7f, 7.994f), new Vector3(0.6f, 0.8f, 0.01f), NextPoster());
        }

        private static Volume BuildVolume()
        {
            string path = ArtFolder + "/IntroVolumeProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.9f);
                bloom.intensity.Override(1.2f);
                bloom.scatter.Override(0.6f);
                Vignette vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.25f);
                foreach (VolumeComponent component in profile.components)
                {
                    component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                    AssetDatabase.AddObjectToAsset(component, profile);
                }
                EditorUtility.SetDirty(profile);
            }
            Volume volume = new GameObject("PostFX").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            return volume;
        }

        private static void BuildCamera(int rendererIndex, Transform screen, Volume postEffects)
        {
            var go = new GameObject("IntroCamera") { tag = "MainCamera" };
            Camera cam = go.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.SetRenderer(rendererIndex);
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            go.AddComponent<AudioListener>();

            Vector3 hold = new Vector3(5.2f, 1.6f, 6.35f);
            var keys = new[]
            {
                new ArcadeIntroCamera.PathKey(new Vector3(1.6f, 1.6f, -0.7f), new Vector3(0f, -0.05f, 1f), 0f),
                new ArcadeIntroCamera.PathKey(new Vector3(1.7f, 1.6f, 1.2f), new Vector3(0.6f, -0.08f, 1f), 1.4f),
                new ArcadeIntroCamera.PathKey(new Vector3(4.3f, 1.6f, 1.85f), new Vector3(1f, -0.1f, -0.3f), 2.0f),
                new ArcadeIntroCamera.PathKey(new Vector3(8.3f, 1.6f, 1.95f), new Vector3(0.5f, 0f, 1f), 2.0f),
                new ArcadeIntroCamera.PathKey(new Vector3(8.9f, 1.6f, 4.4f), new Vector3(-0.2f, 0f, 1f), 1.6f),
                new ArcadeIntroCamera.PathKey(new Vector3(7.8f, 1.6f, 6.3f), new Vector3(-1f, -0.05f, -0.1f), 1.5f),
                new ArcadeIntroCamera.PathKey(hold, screen.position - hold, 1.6f),
            };
            ArcadeIntroCamera intro = go.AddComponent<ArcadeIntroCamera>();
            intro.Configure(keys, screen, ScreenHeight, postEffects);
            go.AddComponent<ArcadeIntroSequence>().Configure(intro, screen);
            go.transform.SetPositionAndRotation(keys[0].position, Quaternion.LookRotation(keys[0].lookDirection));
        }

        private static Transform Group(string name, Transform parent, Vector3 position = default, float yaw = 0f)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            group.localEulerAngles = new Vector3(0f, yaw, 0f);
            return group;
        }

        private static Transform Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, float tiltX = 0f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localEulerAngles = new Vector3(tiltX, 0f, 0f);
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.isStatic = true;
            return go.transform;
        }

        private static void PointLight(string name, Transform parent, Vector3 position, string colour, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Hex(colour);
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static Material Lit(string colour) =>
            GetMaterial("Lit_" + colour.TrimStart('#'), "Universal Render Pipeline/Lit", Hex(colour));

        /// <summary>Unlit material brighter than white, so bloom picks it up as a light source.</summary>
        private static Material Glow(string colour, float strength)
        {
            Color c = Hex(colour);
            return GetMaterial("Glow_" + colour.TrimStart('#') + "_" + Mathf.RoundToInt(strength * 10f), "Universal Render Pipeline/Unlit",
                new Color(c.r * strength, c.g * strength, c.b * strength, 1f));
        }

        private static Material GetMaterial(string name, string shader, Color colour)
        {
            if (Cache.TryGetValue(name, out Material cached)) return cached;
            string path = ArtFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", colour);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(material);
            Cache[name] = material;
            return material;
        }

        /// <summary>Confetti carpet: a 32x32 point-filtered tile, repeated once per metre.</summary>
        private static Material Carpet()
        {
            string texturePath = ArtFolder + "/CarpetConfetti.asset";
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                var random = new System.Random(7);
                string[] confetti = { "#e0367a", "#2fd3c9", "#f5c542", "#7b3fe4" };
                var pixels = new Color[32 * 32];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Hex("#1d1240");
                for (int n = 0; n < 26; n++)
                {
                    Color c = Hex(confetti[random.Next(confetti.Length)]);
                    int x = random.Next(32), y = random.Next(32), w = 1 + random.Next(3), h = 1 + random.Next(2);
                    if (random.Next(2) == 0) (w, h) = (h, w);
                    for (int dy = 0; dy < h; dy++)
                        for (int dx = 0; dx < w; dx++)
                            pixels[((y + dy) % 32) * 32 + (x + dx) % 32] = c;
                }
                texture.SetPixels(pixels);
                texture.Apply();
                AssetDatabase.CreateAsset(texture, texturePath);
            }
            Material material = GetMaterial("Carpet", "Universal Render Pipeline/Lit", Color.white);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", new Vector2(12f, 8f));
            return material;
        }

        private static Color Hex(string colour) => ColorUtility.TryParseHtmlString(colour, out Color c) ? c : Color.magenta;

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
