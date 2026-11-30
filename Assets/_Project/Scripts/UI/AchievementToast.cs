using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RhythmRogue.Core.Audio;
using RhythmRogue.Util.Events;

namespace RhythmRogue.UI
{
    /// <summary>
    /// Pops a short banner in the top-right corner whenever an achievement is completed, on any
    /// screen. Self-bootstrapping and kept across scenes, so nothing needs wiring. Banners queue,
    /// so several completions at once show one after another.
    /// </summary>
    public class AchievementToast : MonoBehaviour
    {
        private const float ShowSeconds = 3f;
        private const float FadeSeconds = 0.25f;

        private readonly Queue<AchievementUnlockedEvent> _queue = new();
        private CanvasGroup _group;
        private Text _title, _reward;
        private bool _showing;
        private IEventBus _bus;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var go = new GameObject("[AchievementToast]");
            go.AddComponent<AchievementToast>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            Build();
            var provider = EventBusProvider.Instance;
            _bus = provider != null ? provider.Bus : null;
            _bus?.Subscribe<AchievementUnlockedEvent>(OnUnlocked);
        }

        private void OnDestroy() => _bus?.Unsubscribe<AchievementUnlockedEvent>(OnUnlocked);

        private void OnUnlocked(AchievementUnlockedEvent e)
        {
            _queue.Enqueue(e);
            if (!_showing) StartCoroutine(ShowQueue());
        }

        private IEnumerator ShowQueue()
        {
            _showing = true;
            while (_queue.Count > 0)
            {
                AchievementUnlockedEvent e = _queue.Dequeue();
                _title.text = e.Title;
                _reward.text = string.IsNullOrEmpty(e.RewardName) ? "Challenge complete" : $"Unlocked: {e.RewardName}";

                var audio = AudioManager.Instance;
                if (audio != null) audio.PlayIfRegistered(SfxId.UiSelectMajor);

                yield return Fade(0f, 1f);
                yield return new WaitForSecondsRealtime(ShowSeconds);
                yield return Fade(1f, 0f);
            }
            _showing = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                _group.alpha = Mathf.Lerp(from, to, t / FadeSeconds);
                yield return null;
            }
            _group.alpha = to;
        }

        private void Build()
        {
            // Below the CRT overlay (10000) so the banner gets the same screen look, above everything else.
            RectTransform canvas = UIHelpers.CreateCanvas(transform, "AchievementToastCanvas", 9000, ensureEventSystem: false);
            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null) raycaster.enabled = false;

            var panel = UIHelpers.MakePanel(canvas, "Toast", Vector2.one, Vector2.one, Vector2.one,
                new Vector2(-60f, -60f), new Vector2(560f, 130f),
                new Color(UIHelpers.BgSurface.r, UIHelpers.BgSurface.g, UIHelpers.BgSurface.b, 0.95f));
            var rt = panel.GetComponent<RectTransform>();
            UIHelpers.MakePanel(rt, "Accent", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(8f, 0f), UIHelpers.WarmGold);

            Vector2 topLeft = new Vector2(0f, 1f);
            var label = UIHelpers.MakeText(rt, "Label", topLeft, topLeft, topLeft, new Vector2(28f, -14f),
                new Vector2(500f, 28f), 20, TextAnchor.UpperLeft, UIHelpers.AmberOrange);
            label.text = "ACHIEVEMENT";

            _title = UIHelpers.MakeText(rt, "Title", topLeft, topLeft, topLeft, new Vector2(28f, -42f),
                new Vector2(500f, 40f), 32, TextAnchor.UpperLeft, UIHelpers.WarmGold);
            _title.fontStyle = FontStyle.Bold;

            _reward = UIHelpers.MakeText(rt, "Reward", topLeft, topLeft, topLeft, new Vector2(28f, -88f),
                new Vector2(500f, 30f), 22, TextAnchor.UpperLeft, UIHelpers.OffWhite);

            _group = panel.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }
    }
}
