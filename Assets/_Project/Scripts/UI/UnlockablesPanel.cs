using System;
using UnityEngine;
using UnityEngine.UI;
using RhythmRogue.Core;
using RhythmRogue.Data;
using RhythmRogue.UI.Navigation;

namespace RhythmRogue.UI
{
    /// <summary>
    /// Main-menu screen listing every achievement: done or not, how to earn it, what it unlocks
    /// and progress on counters. Built once, then opened and closed like <see cref="SettingsPanel"/>.
    /// Two columns of 7 fit the screen; more achievements will need paging.
    /// </summary>
    public class UnlockablesPanel : MonoBehaviour
    {
        private const int Columns = 2;
        private const float RowWidth = 760f, RowHeight = 96f, RowGap = 10f, ColumnGap = 30f;

        /// <summary>Raised after the panel closes, so the menu can restore focus.</summary>
        public event Action OnCloseRequested;

        private RectTransform _root;
        private RectTransform _list;
        private Text _summary;
        private Button _backBtn;
        private UIFocusSetter _focusSetter;
        private UICancelHandler _cancelHandler;
        private bool _built, _cancelPushed;

        /// <summary>True while the panel is on screen.</summary>
        public bool IsOpen => _built && _root != null && _root.gameObject.activeSelf;

        /// <summary>Builds the hidden panel under the given canvas. Call once.</summary>
        public void Build(RectTransform parent, UIFocusSetter focusSetter, UICancelHandler cancelHandler)
        {
            if (_built) return;
            _focusSetter = focusSetter;
            _cancelHandler = cancelHandler;

            var bg = UIHelpers.MakePanel(parent, "UnlockablesPanel", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, UIHelpers.BgDeep);
            _root = bg.GetComponent<RectTransform>();
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;

            Vector2 top = new Vector2(0.5f, 1f);
            var title = UIHelpers.MakeText(_root, "Title", top, top, top, new Vector2(0, -50),
                new Vector2(1200, 70), 52, TextAnchor.MiddleCenter, UIHelpers.WarmGold);
            title.fontStyle = FontStyle.Bold;
            title.text = "UNLOCKABLES";

            _summary = UIHelpers.MakeText(_root, "Summary", top, top, top, new Vector2(0, -122),
                new Vector2(1200, 36), 24, TextAnchor.MiddleCenter, UIHelpers.AmberOrange);

            var listGO = new GameObject("List", typeof(RectTransform));
            listGO.transform.SetParent(_root, false);
            _list = listGO.GetComponent<RectTransform>();
            _list.anchorMin = _list.anchorMax = top;
            _list.pivot = top;
            _list.anchoredPosition = new Vector2(0, -175);
            _list.sizeDelta = new Vector2(Columns * RowWidth + (Columns - 1) * ColumnGap, 760);

            _backBtn = UIHelpers.MakeButton(_root, "BackBtn", "Back", new Vector2(0.5f, 0f),
                new Vector2(0, 70), new Vector2(320, 70), UIHelpers.BgLight);
            _backBtn.onClick.AddListener(CloseFromButton);
            UISelectableStyle.Apply(_backBtn);
            // Back is the only control here; no navigation keeps focus from leaking to the menu behind.
            _backBtn.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

            _root.gameObject.SetActive(false);
            _built = true;
        }

        /// <summary>Shows the panel with fresh progress.</summary>
        public void Open()
        {
            if (!_built) return;
            Refresh();
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            if (_cancelHandler != null && !_cancelPushed)
            {
                _cancelHandler.Push(CloseFromCancel);
                _cancelPushed = true;
            }
            if (_focusSetter != null) _focusSetter.FocusOn(_backBtn.gameObject);
        }

        /// <summary>Hides the panel.</summary>
        public void Close()
        {
            if (!_built) return;
            _root.gameObject.SetActive(false);
        }

        private void CloseFromButton()
        {
            if (_cancelPushed && _cancelHandler != null)
            {
                _cancelHandler.Pop();
                _cancelPushed = false;
            }
            Close();
            OnCloseRequested?.Invoke();
        }

        private void CloseFromCancel()
        {
            _cancelPushed = false;
            Close();
            OnCloseRequested?.Invoke();
        }

        private void Refresh()
        {
            for (int i = _list.childCount - 1; i >= 0; i--) Destroy(_list.GetChild(i).gameObject);

            AchievementService service = AchievementService.Instance;
            var all = service.All;
            int perColumn = Mathf.Max(1, Mathf.CeilToInt(all.Count / (float)Columns));

            for (int i = 0; i < all.Count; i++)
            {
                int col = i / perColumn, row = i % perColumn;
                float x = -_list.sizeDelta.x * 0.5f + col * (RowWidth + ColumnGap) + RowWidth * 0.5f;
                float y = -row * (RowHeight + RowGap) - RowHeight * 0.5f;
                BuildRow(all[i], service.IsCompleted(all[i]), service.Stats, new Vector2(x, y));
            }

            _summary.text = all.Count > 0
                ? $"{service.CompletedCount} / {all.Count} complete"
                : "No achievements found.";
        }

        private void BuildRow(AchievementData a, bool complete, ProfileStats stats, Vector2 pos)
        {
            Color bg = complete ? UIHelpers.BgLight : UIHelpers.BgSurface;
            Vector2 top = new Vector2(0.5f, 1f);
            var row = UIHelpers.MakePanel(_list, $"Row_{a.id}", top, top, new Vector2(0.5f, 0.5f),
                pos, new Vector2(RowWidth, RowHeight), bg);
            var rt = row.GetComponent<RectTransform>();
            UIHelpers.MakePanel(rt, "Accent", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(6f, 0f), complete ? UIHelpers.WarmGold : UIHelpers.Shadow);

            Vector2 topLeft = new Vector2(0f, 1f), topRight = Vector2.one, bottomLeft = Vector2.zero;

            var title = UIHelpers.MakeText(rt, "Title", topLeft, topLeft, topLeft, new Vector2(22f, -8f),
                new Vector2(RowWidth - 200f, 32f), 26, TextAnchor.UpperLeft,
                complete ? UIHelpers.WarmGold : UIHelpers.OffWhite);
            title.fontStyle = FontStyle.Bold;
            title.text = a.title;

            var how = UIHelpers.MakeText(rt, "How", topLeft, topLeft, topLeft, new Vector2(22f, -40f),
                new Vector2(RowWidth - 44f, 24f), 20, TextAnchor.UpperLeft, UIHelpers.AmberOrange);
            how.text = a.description;

            var status = UIHelpers.MakeText(rt, "Status", topRight, topRight, topRight, new Vector2(-18f, -10f),
                new Vector2(180f, 28f), 20, TextAnchor.UpperRight,
                complete ? UIHelpers.WarmGold : new Color(1f, 1f, 1f, 0.6f));
            status.text = complete ? "DONE" : a.condition != null ? a.condition.Progress(stats) : "";

            IUnlockable reward = a.Reward;
            if (reward == null) return;
            var unlock = UIHelpers.MakeText(rt, "Reward", bottomLeft, bottomLeft, bottomLeft, new Vector2(22f, 6f),
                new Vector2(RowWidth - 44f, 22f), 18, TextAnchor.LowerLeft,
                complete ? UIHelpers.WarmGold : UIHelpers.OffWhite);
            unlock.text = complete ? $"Unlocked: {reward.UnlockName}" : $"Unlocks: {reward.UnlockName}";
        }
    }
}
