using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using RhythmRogue.Data;
using RhythmRogue.Map;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// Clears the battle screen before the area transition. The HUD, lanes and everything else that
    /// isn't scenery fade out, while the receptors glide to where the transition draws its receptors
    /// (the enemy's fade as they go), so the transition takes over without a jump.
    /// </summary>
    public static class BattleTransitionHandoff
    {
        private const float PixelsPerUnit = 32f;

        /// <summary>Plays the hand-off over <paramref name="seconds"/>. Everything but the scenery and the player's receptors ends hidden.</summary>
        public static IEnumerator Run(float seconds)
        {
            Scene scene = SceneManager.GetActiveScene();
            Camera cam = Camera.main;
            HashSet<Renderer> scenery = Scenery();
            var exitSize = new Vector2Int(NoteHitsEffect.ExitWidth, NoteHitsEffect.ExitHeight);

            // The receptors glide; their animators and highways would fight the motion, so they stop.
            foreach (var animator in Object.FindObjectsByType<ReceptorAnimator>(FindObjectsSortMode.None)) animator.enabled = false;

            var glides = new List<Glide>();
            var gliding = new HashSet<Renderer>();
            foreach (var highway in Object.FindObjectsByType<HighwayBase>(FindObjectsSortMode.None))
            {
                highway.enabled = false;
                bool player = highway is NoteHighway;
                IReadOnlyList<SpriteRenderer> receptors = highway.Receptors;
                if (receptors == null || cam == null) continue;

                for (int lane = 0; lane < receptors.Count && lane < 4; lane++)
                {
                    SpriteRenderer sr = receptors[lane];
                    if (sr == null || !sr.enabled) continue;

                    Vector3 target = TransitionCapture.PixelToWorld(cam, exitSize, PixelsPerUnit, NoteHitsEffect.ExitReceptorPixel(lane));
                    target.z = sr.transform.position.z;
                    glides.Add(new Glide(sr, target, NoteHitsEffect.ArrowPixels / PixelsPerUnit, fade: !player));
                    gliding.Add(sr);
                }
            }

            // Everything else that isn't scenery fades: canvases as a group, sprites by their colour.
            var groups = new List<(CanvasGroup group, float alpha)>();
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.gameObject.scene != scene || !canvas.isActiveAndEnabled) continue;
                var group = canvas.GetComponent<CanvasGroup>();
                if (group == null) group = canvas.gameObject.AddComponent<CanvasGroup>();
                groups.Add((group, group.alpha));
            }

            var sprites = new List<(SpriteRenderer sr, Color color)>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != scene || scenery.Contains(r) || gliding.Contains(r) || !r.enabled) continue;
                if (r is SpriteRenderer sr) sprites.Add((sr, sr.color));
                else r.enabled = false; // Particles and other effects just stop.
            }

            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                Apply(Mathf.SmoothStep(0f, 1f, t / seconds), glides, groups, sprites);
                yield return null;
            }
            Apply(1f, glides, groups, sprites);
        }

        /// <summary>
        /// What the area transition takes its first picture of: the battle camera's view with only the
        /// scenery (background and characters). Everything else is left out, and the player is marked
        /// so he keeps his own colours.
        /// </summary>
        public static TransitionCaptureSource CaptureSource()
        {
            Camera cam = Camera.main;
            if (cam == null) return null;

            var source = new TransitionCaptureSource
            {
                Camera = cam,
                Size = new Vector2Int(BattleBackgroundTheme.Width, BattleBackgroundTheme.Height),
                PixelsPerUnit = PixelsPerUnit,
            };

            foreach (var character in Object.FindObjectsByType<PlayerCharacter>(FindObjectsSortMode.None))
                source.Player.AddRange(character.GetComponentsInChildren<Renderer>());

            HashSet<Renderer> scenery = Scenery();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (!scenery.Contains(r)) source.Hidden.Add(r);

            return source;
        }

        /// <summary>The battle background and the characters: the part of the battle the transition keeps.</summary>
        private static HashSet<Renderer> Scenery()
        {
            var scenery = new HashSet<Renderer>();
            foreach (var background in Object.FindObjectsByType<BattleBackground>(FindObjectsSortMode.None))
                scenery.UnionWith(background.GetComponentsInChildren<Renderer>());
            foreach (var character in Object.FindObjectsByType<PerformerCharacter>(FindObjectsSortMode.None))
                scenery.UnionWith(character.GetComponentsInChildren<Renderer>());
            return scenery;
        }

        private static void Apply(float k, List<Glide> glides, List<(CanvasGroup group, float alpha)> groups, List<(SpriteRenderer sr, Color color)> sprites)
        {
            foreach (Glide g in glides) g.Step(k);
            foreach (var (group, alpha) in groups)
                if (group != null) group.alpha = alpha * (1f - k);
            foreach (var (sr, color) in sprites)
            {
                if (sr == null) continue;
                Color c = color;
                c.a *= 1f - k;
                sr.color = c;
            }
        }

        /// <summary>One receptor moving to its transition spot and size, optionally fading out on the way.</summary>
        private sealed class Glide
        {
            private readonly SpriteRenderer _sr;
            private readonly Vector3 _from, _to, _fromScale, _toScale;
            private readonly Color _color;
            private readonly bool _fade;

            public Glide(SpriteRenderer sr, Vector3 target, float worldSize, bool fade)
            {
                _sr = sr;
                _from = sr.transform.position;
                _to = target;
                _fromScale = sr.transform.localScale;

                // Scale so the receptor ends as big as the transition's arrow.
                Vector3 size = sr.bounds.size;
                float current = Mathf.Max(size.x, size.y);
                _toScale = current > 0.0001f ? _fromScale * (worldSize / current) : _fromScale;

                _color = sr.color;
                _fade = fade;
            }

            public void Step(float k)
            {
                if (_sr == null) return;
                _sr.transform.position = Vector3.Lerp(_from, _to, k);
                _sr.transform.localScale = Vector3.Lerp(_fromScale, _toScale, k);
                if (!_fade) return;
                Color c = _color;
                c.a *= 1f - k;
                _sr.color = c;
            }
        }
    }
}
