using UnityEngine;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// A pool of light on the battle background behind the enemy, so a dark enemy stands out. Inside an oval,
    /// every background pixel swaps to the next lighter colour of the area's palette (the theme's Spot Light
    /// table), with a short dithered edge. Only for enemies with Spot Light on, in areas with a table. It works on
    /// every background layer, animated ones included, and stays on the same art pixels while the stage zooms.
    /// The layers draw unlit with it, the same as under the battle's plain white global light.
    /// </summary>
    [DefaultExecutionOrder(1000)] // After BattleCamera moves the stage, so the light never lags a frame behind.
    [DisallowMultipleComponent]
    public class BattleSpotLight : MonoBehaviour
    {
        private const string ShaderResource = "Shaders/SpotLightSprite";
        private const int MaxSteps = 16;
        private const float EdgePixels = 4f;
        private const float PixelsPerUnit = 32f;

        private static readonly int WorldToLocalId = Shader.PropertyToID("_SpotBgWorldToLocal");
        private static readonly int EllipseId = Shader.PropertyToID("_SpotEllipse");
        private static readonly int EdgeId = Shader.PropertyToID("_SpotEdge");
        private static readonly int OnId = Shader.PropertyToID("_SpotOn");
        private static readonly int StepCountId = Shader.PropertyToID("_SpotStepCount");
        private static readonly int FromId = Shader.PropertyToID("_SpotFrom");
        private static readonly int ToId = Shader.PropertyToID("_SpotTo");

        private Material _material;

        /// <summary>
        /// Lights the background behind the enemy when both the enemy and the area use the spot light.
        /// Call after the enemy is placed. Returns null when there is nothing to light.
        /// </summary>
        public static BattleSpotLight Attach(BattleBackground background, BattleBackgroundTheme theme, EnemyData enemy,
                                             SpriteRenderer enemyRenderer)
        {
            if (background == null || theme == null || enemy == null || !enemy.spotLight || !theme.HasSpotLight) return null;
            if (!theme.HasEnemyFeet && enemyRenderer == null) return null;

            Shader shader = Resources.Load<Shader>(ShaderResource);
            if (shader == null)
            {
                GameLog.Warn($"[BattleSpotLight] Shader not found at Resources/{ShaderResource}; no spot light.");
                return null;
            }

            var light = background.gameObject.AddComponent<BattleSpotLight>();
            light.Build(shader, theme, enemy, FeetPixel(background.transform, theme, enemyRenderer));
            return light;
        }

        /// <summary>The enemy's feet in background pixels: the theme's spot, or else the bottom centre of its sprite.</summary>
        private static Vector2 FeetPixel(Transform background, BattleBackgroundTheme theme, SpriteRenderer enemyRenderer)
        {
            if (theme.HasEnemyFeet) return theme.enemyFeet;

            Bounds b = enemyRenderer.bounds;
            Vector3 local = background.InverseTransformPoint(new Vector3(b.center.x, b.min.y, 0f)) * PixelsPerUnit;
            return new Vector2(local.x + BattleBackgroundTheme.Width * 0.5f,
                               BattleBackgroundTheme.Height * 0.5f - local.y - 1f);
        }

        /// <summary>Makes the light's material and puts it on every plain sprite layer of the background.</summary>
        private void Build(Shader shader, BattleBackgroundTheme theme, EnemyData enemy, Vector2 feet)
        {
            _material = new Material(shader) { name = $"SpotLight_{theme.name}" };

            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int count = Mathf.Min(theme.spotLightSteps.Length, MaxSteps);
            if (theme.spotLightSteps.Length > MaxSteps)
                GameLog.Warn($"[BattleSpotLight] {theme.name}: only the first {MaxSteps} spot light steps are used.");

            var from = new Vector4[MaxSteps];
            var to = new Vector4[MaxSteps];
            for (int i = 0; i < count; i++)
            {
                BattleBackgroundTheme.ColorStep step = theme.spotLightSteps[i];
                from[i] = linear ? step.from.linear : step.from;
                to[i] = linear ? step.to.linear : step.to;
            }

            _material.SetVectorArray(FromId, from);
            _material.SetVectorArray(ToId, to);
            _material.SetFloat(StepCountId, count);
            _material.SetVector(EllipseId, new Vector4(feet.x, feet.y - enemy.spotLightRise,
                                                       enemy.spotLightRadius.x, enemy.spotLightRadius.y));
            _material.SetFloat(EdgeId, EdgePixels);
            _material.SetFloat(OnId, 1f);
            _material.SetMatrix(WorldToLocalId, transform.worldToLocalMatrix);

            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
                if (IsPlainSprite(sr.sharedMaterial)) sr.sharedMaterial = _material;
        }

        /// <summary>True for the default sprite materials. Layers with their own material keep it.</summary>
        private static bool IsPlainSprite(Material material)
        {
            if (material == null) return true;
            string name = material.shader != null ? material.shader.name : "";
            return name == "Universal Render Pipeline/2D/Sprite-Lit-Default"
                || name == "Universal Render Pipeline/2D/Sprite-Unlit-Default"
                || name == "Sprites/Default";
        }

        private void LateUpdate()
        {
            if (_material != null) _material.SetMatrix(WorldToLocalId, transform.worldToLocalMatrix);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
