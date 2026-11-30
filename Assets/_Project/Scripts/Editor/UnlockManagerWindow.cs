using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using RhythmRogue.Core;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.EditorTools
{
    /// <summary>
    /// Dashboard for everything unlock-related: summary tiles, an overview of content and
    /// achievements side by side, a searchable content table, achievement cards, and the save on
    /// this PC. Built with UI Toolkit; styles live in UnlockManager.uss next to this script.
    /// Asset edits support undo. The save is only editable outside play mode, since the game owns it then.
    /// Open via RhythmRogue > Unlock Manager.
    /// </summary>
    public class UnlockManagerWindow : EditorWindow
    {
        private enum Tab { Overview, Content, Achievements, Save }
        private enum Filter { All, Locked, Open, Earned, Problems }
        private enum Status { Open, Locked, Earned, NoSource }

        private sealed class Item
        {
            public ScriptableObject Asset;
            public IUnlockable Unlock;
            public string Type;
            public AchievementData Source;
            public Status Status;
        }

        private readonly List<Item> _items = new();
        private readonly List<AchievementData> _achievements = new();
        private AchievementList _list;
        private ProfileData _profile;
        private int _problems;

        private Tab _tab = Tab.Overview;
        private Filter _filter = Filter.All;
        private string _search = "";
        private bool _rebuildQueued;

        private VisualElement _tiles, _tabBar, _body, _tableRows;
        private ScrollView _scroll;

        /// <summary>Opens the dashboard.</summary>
        [MenuItem("RhythmRogue/Unlock Manager")]
        public static void Open()
        {
            var window = GetWindow<UnlockManagerWindow>("Unlock Manager");
            window.minSize = new Vector2(720, 480);
        }

        private void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeChanged;
        private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        private void OnFocus() => RequestRebuild();
        private void OnProjectChange() => RequestRebuild();
        private void OnPlayModeChanged(PlayModeStateChange _) => RequestRebuild();

        /// <summary>Builds the fixed frame once; the tiles, tabs and body are rebuilt from data.</summary>
        public void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            StyleSheet sheet = LoadStyleSheet();
            if (sheet != null) root.styleSheets.Add(sheet);
            root.AddToClassList("um-root");

            root.Add(BuildHeader());
            _tiles = Row("um-tiles");
            root.Add(_tiles);
            _tabBar = Row("um-tabs");
            root.Add(_tabBar);

            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.style.flexGrow = 1;
            _body = new VisualElement();
            _body.AddToClassList("um-body");
            _scroll.Add(_body);
            root.Add(_scroll);

            Rebuild();
        }

        // ---- Data ----

        private void Gather()
        {
            _items.Clear();
            _achievements.Clear();
            _achievements.AddRange(Load<AchievementData>());
            _list = AchievementList.Load();
            _profile = EditorApplication.isPlaying ? null : ProfileStore.Load();

            var bySource = new Dictionary<string, AchievementData>();
            foreach (var a in _achievements)
            {
                IUnlockable reward = a.Reward;
                if (reward != null && !string.IsNullOrEmpty(reward.UnlockId) && !bySource.ContainsKey(reward.UnlockId))
                    bySource[reward.UnlockId] = a;
            }

            AddItems(Load<RelicData>(), "Relic", bySource);
            AddItems(Load<EventData>(), "Event", bySource);
            AddItems(Load<UnlockFlag>(), "Unlock", bySource);

            _problems = 0;
            var ids = new HashSet<string>();
            foreach (var it in _items)
            {
                if (it.Status == Status.NoSource) _problems++;
                if (string.IsNullOrWhiteSpace(it.Unlock.UnlockId) || !ids.Add(it.Unlock.UnlockId)) _problems++;
            }
            var achievementIds = new HashSet<string>();
            foreach (var a in _achievements)
            {
                if (string.IsNullOrWhiteSpace(a.id) || !achievementIds.Add(a.id)) _problems++;
                if (a.reward != null && (a.Reward == null || !a.Reward.StartsLocked)) _problems++;
                if (_list == null || !_list.achievements.Contains(a)) _problems++;
            }
        }

        private void AddItems<T>(List<T> assets, string type, Dictionary<string, AchievementData> bySource)
            where T : ScriptableObject, IUnlockable
        {
            foreach (var asset in assets)
            {
                bySource.TryGetValue(asset.UnlockId ?? "", out AchievementData source);
                Status status = !asset.StartsLocked ? Status.Open
                    : source == null ? Status.NoSource
                    : IsUnlockedHere(asset) ? Status.Earned
                    : Status.Locked;
                _items.Add(new Item { Asset = asset, Unlock = asset, Type = type, Source = source, Status = status });
            }
        }

        private bool IsUnlockedHere(IUnlockable item) => EditorApplication.isPlaying
            ? UnlockService.Instance.IsUnlocked(item)
            : _profile != null && _profile.unlockedIds.Contains(item.UnlockId);

        private bool IsDoneHere(AchievementData a) => EditorApplication.isPlaying
            ? AchievementService.Instance.IsCompleted(a)
            : _profile != null && _profile.completedAchievements.Contains(a.id);

        private ProfileStats CurrentStats() => EditorApplication.isPlaying
            ? AchievementService.Instance.Stats
            : _profile != null ? _profile.stats : new ProfileStats();

        private bool CanEditSave => !EditorApplication.isPlaying && _profile != null;

        // ---- Frame ----

        private void RequestRebuild()
        {
            if (_body == null || _rebuildQueued) return;
            _rebuildQueued = true;
            rootVisualElement.schedule.Execute(() =>
            {
                _rebuildQueued = false;
                Rebuild();
            });
        }

        private void Rebuild()
        {
            if (_body == null) return;
            Gather();
            float scrollY = _scroll.scrollOffset.y;

            BuildTiles();
            BuildTabs();
            _body.Clear();
            switch (_tab)
            {
                case Tab.Overview: BuildOverview(); break;
                case Tab.Content: BuildContent(); break;
                case Tab.Achievements: BuildAchievements(); break;
                case Tab.Save: BuildSave(); break;
            }

            _scroll.schedule.Execute(() => _scroll.scrollOffset = new Vector2(0, scrollY));
        }

        private VisualElement BuildHeader()
        {
            var header = Row("um-header");
            var titles = new VisualElement();
            titles.Add(Text("RHYTHMROGUE EDITOR TOOL", "um-eyebrow"));
            titles.Add(Text("Unlock Manager", "um-title"));
            header.Add(titles);

            var tools = Row("um-toolbar");
            tools.Add(Btn("Refresh", Rebuild));
            tools.Add(Btn("Validate", UnlockIdValidator.Validate));
            tools.Add(Btn("Create Starter Achievements", () =>
            {
                AchievementStarterGenerator.Generate();
                RequestRebuild();
            }));
            tools.Add(Btn("Open Save Folder", () => EditorUtility.RevealInFinder(Application.persistentDataPath), "um-btn--primary"));
            header.Add(tools);
            return header;
        }

        private void BuildTiles()
        {
            _tiles.Clear();
            int locked = _items.FindAll(i => i.Unlock.StartsLocked).Count;
            int rewarding = _achievements.FindAll(a => a.Reward != null).Count;
            int inGame = _list != null ? _list.achievements.Count : 0;
            int done = _achievements.FindAll(IsDoneHere).Count;

            _tiles.Add(Tile("START LOCKED", locked.ToString(), $"of {_items.Count} items"));
            _tiles.Add(Tile("ACHIEVEMENTS", inGame.ToString(), $"in the game, {rewarding} unlock something"));
            _tiles.Add(Tile("DONE ON THIS PC", done.ToString(), $"of {_achievements.Count} achievements", "um-gold"));
            _tiles.Add(Tile("PROBLEMS", _problems.ToString(),
                _problems == 0 ? "Every locked item can be earned" : "Click Validate for details",
                _problems == 0 ? "um-gold" : "um-warn"));
        }

        private void BuildTabs()
        {
            _tabBar.Clear();
            AddTab(Tab.Overview, "Overview");
            AddTab(Tab.Content, $"Content ({_items.Count})");
            AddTab(Tab.Achievements, $"Achievements ({_achievements.Count})");
            AddTab(Tab.Save, "Save on this PC");
        }

        private void AddTab(Tab tab, string label)
        {
            var button = new Button(() =>
            {
                _tab = tab;
                Rebuild();
            }) { text = label };
            button.AddToClassList("um-tab");
            if (_tab == tab) button.AddToClassList("um-tab--active");
            _tabBar.Add(button);
        }

        // ---- Overview: content and achievements side by side ----

        private void BuildOverview()
        {
            var columns = Row("um-columns");

            var content = Panel("Content", $"{_items.Count} items");
            foreach (var it in _items) content.Add(OverviewItemRow(it));
            columns.Add(content);

            int done = _achievements.FindAll(IsDoneHere).Count;
            var achievements = Panel("Achievements", $"{done} of {_achievements.Count} done on this PC");
            foreach (var a in _achievements) achievements.Add(OverviewAchievementRow(a));
            columns.Add(achievements);

            _body.Add(columns);
        }

        private VisualElement OverviewItemRow(Item it)
        {
            var row = Row("um-row", "um-link");
            var text = new VisualElement();
            text.style.flexShrink = 1;
            var name = Row("um-inline");
            name.Add(Text(it.Unlock.UnlockName, "um-strong"));
            name.Add(Text(it.Type, "um-muted", "um-small"));
            text.Add(name);
            text.Add(Text(SourceLine(it),
                it.Status == Status.NoSource ? "um-warn" : it.Source != null ? "um-amber" : "um-muted", "um-small"));
            row.Add(text);
            row.Add(Pill(it.Status));
            row.RegisterCallback<ClickEvent>(_ => Select(it.Asset));
            return row;
        }

        private VisualElement OverviewAchievementRow(AchievementData a)
        {
            bool done = IsDoneHere(a);
            var row = Row("um-row", "um-link");
            var text = new VisualElement();
            text.style.flexShrink = 1;
            text.Add(Text(a.title, "um-strong", done ? "um-gold" : null));
            text.Add(Text(a.description, "um-muted", "um-small"));
            IUnlockable reward = a.Reward;
            text.Add(Text(reward != null ? "Unlocks " + reward.UnlockName : "Challenge only",
                reward != null ? "um-amber" : "um-muted", "um-small"));
            row.Add(text);
            row.Add(done ? PillLabel("DONE", "um-pill--done") : Text(Progress(a), "um-muted", "um-small"));
            row.RegisterCallback<ClickEvent>(_ => Select(a));
            return row;
        }

        // ---- Content: searchable table ----

        private void BuildContent()
        {
            var controls = Row("um-controls");
            var search = new ToolbarSearchField { value = _search };
            search.AddToClassList("um-search");
            search.RegisterValueChangedCallback(e =>
            {
                _search = e.newValue ?? "";
                FillContentRows();
            });
            controls.Add(search);

            foreach (Filter f in Enum.GetValues(typeof(Filter)))
            {
                Filter captured = f;
                var chip = new Button(() =>
                {
                    _filter = captured;
                    Rebuild();
                }) { text = $"{f} {CountFor(f)}" };
                chip.AddToClassList("um-chip");
                if (_filter == f) chip.AddToClassList("um-chip--active");
                controls.Add(chip);
            }
            _body.Add(controls);

            var table = new VisualElement();
            table.AddToClassList("um-table");
            var head = Row("um-row", "um-table-head");
            head.Add(Text("NAME", "um-head-cell", "um-c-name"));
            head.Add(Text("TYPE", "um-head-cell", "um-c-type"));
            head.Add(Text("UNLOCK ID", "um-head-cell", "um-c-id"));
            head.Add(Text("STARTS LOCKED", "um-head-cell", "um-c-lock"));
            head.Add(Text("STATUS", "um-head-cell", "um-c-status"));
            head.Add(Text("UNLOCKED BY", "um-head-cell", "um-c-by"));
            head.Add(Text("ON THIS PC", "um-head-cell", "um-c-pc"));
            table.Add(head);

            _tableRows = new VisualElement();
            table.Add(_tableRows);
            _body.Add(table);
            FillContentRows();
        }

        private int CountFor(Filter f) => _items.FindAll(it => Matches(it, f)).Count;

        private static bool Matches(Item it, Filter f) => f switch
        {
            Filter.Locked => it.Status == Status.Locked,
            Filter.Open => it.Status == Status.Open,
            Filter.Earned => it.Status == Status.Earned,
            Filter.Problems => it.Status == Status.NoSource,
            _ => true
        };

        private void FillContentRows()
        {
            if (_tableRows == null) return;
            _tableRows.Clear();
            string query = _search.Trim();
            foreach (var it in _items)
            {
                if (!Matches(it, _filter)) continue;
                if (query.Length > 0
                    && it.Unlock.UnlockName.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && (it.Unlock.UnlockId ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                _tableRows.Add(ContentRow(it));
            }
            if (_tableRows.childCount > 0) return;
            var empty = Row("um-row");
            empty.Add(Text("Nothing matches.", "um-muted"));
            _tableRows.Add(empty);
        }

        private VisualElement ContentRow(Item it)
        {
            var row = Row("um-row", "um-table-row");

            var name = Text(it.Unlock.UnlockName, "um-strong", "um-c-name", "um-link");
            name.RegisterCallback<ClickEvent>(_ => Select(it.Asset));
            row.Add(name);
            row.Add(Text(it.Type, "um-muted", "um-c-type"));

            var id = new TextField { value = it.Unlock.UnlockId, isDelayed = true };
            id.AddToClassList("um-c-id");
            id.RegisterValueChangedCallback(e => SetProp(it.Asset, "_unlockId", p => p.stringValue = (e.newValue ?? "").Trim()));
            row.Add(id);

            var locked = new Toggle { value = it.Unlock.StartsLocked };
            locked.AddToClassList("um-c-lock");
            locked.RegisterValueChangedCallback(e => SetProp(it.Asset, "_startsLocked", p => p.boolValue = e.newValue));
            row.Add(locked);

            var statusCell = new VisualElement();
            statusCell.AddToClassList("um-c-status");
            statusCell.style.flexDirection = FlexDirection.Row;
            statusCell.Add(Pill(it.Status));
            row.Add(statusCell);

            var by = Text(it.Source != null ? it.Source.title : it.Status == Status.NoSource ? "Nothing" : "-",
                it.Status == Status.NoSource ? "um-warn" : "um-muted", "um-c-by");
            if (it.Source != null)
            {
                AchievementData source = it.Source;
                by.AddToClassList("um-link");
                by.RegisterCallback<ClickEvent>(_ => Select(source));
            }
            row.Add(by);

            if (!it.Unlock.StartsLocked)
            {
                row.Add(Text("Always open", "um-muted", "um-c-pc"));
            }
            else
            {
                bool unlocked = IsUnlockedHere(it.Unlock);
                var pc = new Toggle { value = unlocked, text = unlocked ? "unlocked" : "locked" };
                pc.AddToClassList("um-c-pc");
                pc.SetEnabled(CanEditSave);
                pc.RegisterValueChangedCallback(e =>
                {
                    SetUnlockedHere(it.Unlock.UnlockId, e.newValue);
                    ProfileStore.Save(_profile);
                    RequestRebuild();
                });
                row.Add(pc);
            }
            return row;
        }

        // ---- Achievements: cards ----

        private void BuildAchievements()
        {
            if (_list == null)
                _body.Add(new HelpBox("No AchievementList in Resources. Click Create Starter Achievements.", HelpBoxMessageType.Warning));

            var grid = Row("um-grid");
            foreach (var a in _achievements) grid.Add(Card(a));
            _body.Add(grid);
        }

        private VisualElement Card(AchievementData a)
        {
            bool done = IsDoneHere(a);
            var card = new VisualElement();
            card.AddToClassList("um-card");
            if (done) card.AddToClassList("um-card--done");

            var top = Row("um-card-top");
            var title = Text(a.title, "um-card-title", "um-link", done ? "um-gold" : null);
            title.RegisterCallback<ClickEvent>(_ => Select(a));
            top.Add(title);
            if (done) top.Add(PillLabel("DONE", "um-pill--done"));
            card.Add(top);
            card.Add(Text(a.description, "um-muted", "um-card-how"));

            if (!done && a.condition != null && a.condition.Kind == AchievementCondition.ConditionKind.Stat)
            {
                var bar = Row("um-progress");
                var track = new VisualElement();
                track.AddToClassList("um-bar-track");
                var fill = new VisualElement();
                fill.AddToClassList("um-bar-fill");
                fill.style.width = Length.Percent(ProgressPercent(a));
                track.Add(fill);
                bar.Add(track);
                bar.Add(Text(Progress(a), "um-muted", "um-small"));
                card.Add(bar);
            }

            var rewardRow = Row("um-card-foot");
            rewardRow.Add(Text("Unlocks", "um-muted", "um-small"));
            var reward = new ObjectField { objectType = typeof(ScriptableObject), allowSceneObjects = false, value = a.reward };
            reward.AddToClassList("um-reward");
            reward.RegisterValueChangedCallback(e =>
            {
                if (e.newValue != null && !(e.newValue is IUnlockable))
                {
                    reward.SetValueWithoutNotify(e.previousValue);
                    ShowNotification(new GUIContent("A reward must be a relic, an event or an unlock flag."));
                    return;
                }
                Undo.RecordObject(a, "Change achievement reward");
                a.reward = e.newValue as ScriptableObject;
                EditorUtility.SetDirty(a);
                RequestRebuild();
            });
            rewardRow.Add(reward);
            card.Add(rewardRow);

            var foot = Row("um-card-foot");
            var inGame = new Toggle { text = "In game", value = _list != null && _list.achievements.Contains(a) };
            inGame.SetEnabled(_list != null);
            inGame.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(_list, "Toggle achievement in list");
                if (e.newValue && !_list.achievements.Contains(a)) _list.achievements.Add(a);
                if (!e.newValue) _list.achievements.Remove(a);
                EditorUtility.SetDirty(_list);
                RequestRebuild();
            });
            foot.Add(inGame);

            var doneHere = new Toggle { text = "Done on this PC", value = done };
            doneHere.SetEnabled(CanEditSave && !string.IsNullOrEmpty(a.id));
            doneHere.RegisterValueChangedCallback(e => SetDoneHere(a, e.newValue));
            foot.Add(doneHere);
            card.Add(foot);

            IUnlockable r = a.Reward;
            if (r != null && !r.StartsLocked)
                card.Add(Text("Its reward doesn't start locked, so it unlocks nothing.", "um-warn", "um-small", "um-card-how"));
            return card;
        }

        // ---- Save on this PC ----

        private void BuildSave()
        {
            if (EditorApplication.isPlaying)
                _body.Add(new HelpBox("The game owns the save during play mode. Stop play mode to edit it here, " +
                                      "or use the 'unlock' and 'achievement' console commands.", HelpBoxMessageType.Info));

            ProfileStats s = CurrentStats();
            int unlocked = _items.FindAll(it => it.Unlock.StartsLocked && IsUnlockedHere(it.Unlock)).Count;
            int done = _achievements.FindAll(IsDoneHere).Count;

            var tiles = Row("um-tiles");
            tiles.Add(Tile("ITEMS UNLOCKED", unlocked.ToString(), "of the locked ones"));
            tiles.Add(Tile("ACHIEVEMENTS DONE", done.ToString(), $"of {_achievements.Count}", "um-gold"));
            tiles.Add(Tile("FIGHTS WON", s.fightsWon.ToString(), "lifetime"));
            tiles.Add(Tile("SHOP BUYS", s.shopPurchases.ToString(), "lifetime"));
            tiles.Add(Tile("GUARD BLOCKS", s.enemyNotesBlocked.ToString(), "lifetime"));
            tiles.Add(Tile("BEST COMBO", s.bestCombo.ToString(), "single fight"));
            tiles.Add(Tile("EVENTS SEEN", (s.eventsSeen != null ? s.eventsSeen.Count : 0).ToString(), "different events"));
            _body.Add(tiles);

            _body.Add(Text(System.IO.Path.Combine(Application.persistentDataPath, "profile.json"), "um-muted", "um-small", "um-path"));
            if (!CanEditSave) return;

            var actions = Row("um-toolbar");
            actions.Add(Btn("Unlock everything", () =>
            {
                foreach (var it in _items)
                    if (it.Unlock.StartsLocked) SetUnlockedHere(it.Unlock.UnlockId, true);
                ProfileStore.Save(_profile);
                RequestRebuild();
            }));
            actions.Add(Btn("Lock everything", () =>
            {
                _profile.unlockedIds.Clear();
                ProfileStore.Save(_profile);
                RequestRebuild();
            }));
            actions.Add(Btn("Fresh profile", () =>
            {
                if (!EditorUtility.DisplayDialog("Fresh profile", "Clear all unlocks, achievements and stats on this PC?", "Clear", "Cancel")) return;
                ProfileStore.Save(new ProfileData());
                RequestRebuild();
            }, "um-btn--danger"));
            _body.Add(actions);
        }

        // ---- Edits ----

        private void SetProp(ScriptableObject asset, string property, Action<SerializedProperty> set)
        {
            var so = new SerializedObject(asset);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null) return;
            set(prop);
            so.ApplyModifiedProperties();
            RequestRebuild();
        }

        private void SetUnlockedHere(string id, bool on)
        {
            if (_profile == null || string.IsNullOrEmpty(id)) return;
            if (on && !_profile.unlockedIds.Contains(id)) _profile.unlockedIds.Add(id);
            else if (!on) _profile.unlockedIds.Remove(id);
        }

        // Keeps the reward in step, so marking done behaves like earning it and unmarking relocks it.
        private void SetDoneHere(AchievementData a, bool on)
        {
            if (_profile == null || string.IsNullOrEmpty(a.id)) return;
            if (on && !_profile.completedAchievements.Contains(a.id)) _profile.completedAchievements.Add(a.id);
            else if (!on) _profile.completedAchievements.Remove(a.id);
            IUnlockable reward = a.Reward;
            if (reward != null) SetUnlockedHere(reward.UnlockId, on);
            ProfileStore.Save(_profile);
            RequestRebuild();
        }

        // ---- Small builders ----

        private static string SourceLine(Item it) => it.Status == Status.Open ? "Always in the pool"
            : it.Source != null ? "Unlocked by " + it.Source.title
            : "Nothing unlocks this";

        private string Progress(AchievementData a)
        {
            string p = a.condition != null ? a.condition.Progress(CurrentStats()) : "";
            return string.IsNullOrEmpty(p) ? "Not yet" : p;
        }

        private float ProgressPercent(AchievementData a)
        {
            string[] parts = Progress(a).Split('/');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int have) || !int.TryParse(parts[1], out int need) || need <= 0)
                return 0f;
            return Mathf.Clamp01(have / (float)need) * 100f;
        }

        private static VisualElement Pill(Status status) => status switch
        {
            Status.Locked => PillLabel("LOCKED", "um-pill--locked"),
            Status.Earned => PillLabel("EARNED", "um-pill--earned"),
            Status.NoSource => PillLabel("NO SOURCE", "um-pill--problem"),
            _ => PillLabel("OPEN", "um-pill--open")
        };

        private static Label PillLabel(string text, string variant) => Text(text, "um-pill", variant);

        private static VisualElement Tile(string label, string value, string sub, string valueClass = null)
        {
            var tile = new VisualElement();
            tile.AddToClassList("um-tile");
            tile.Add(Text(label, "um-tile-label"));
            tile.Add(Text(value, "um-tile-value", valueClass));
            tile.Add(Text(sub, "um-tile-sub"));
            return tile;
        }

        private static VisualElement Panel(string title, string meta)
        {
            var panel = new VisualElement();
            panel.AddToClassList("um-panel");
            var head = Row("um-panel-head");
            head.Add(Text(title, "um-h2"));
            head.Add(Text(meta, "um-muted", "um-small"));
            panel.Add(head);
            return panel;
        }

        private static VisualElement Row(params string[] classes)
        {
            var row = new VisualElement();
            row.AddToClassList("um-hrow");
            foreach (string c in classes) if (!string.IsNullOrEmpty(c)) row.AddToClassList(c);
            return row;
        }

        private static Label Text(string text, params string[] classes)
        {
            var label = new Label(text ?? "");
            foreach (string c in classes) if (!string.IsNullOrEmpty(c)) label.AddToClassList(c);
            return label;
        }

        private static Button Btn(string text, Action onClick, params string[] classes)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("um-btn");
            foreach (string c in classes) if (!string.IsNullOrEmpty(c)) button.AddToClassList(c);
            return button;
        }

        private static void Select(UnityEngine.Object asset)
        {
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        private static StyleSheet LoadStyleSheet()
        {
            foreach (string guid in AssetDatabase.FindAssets("UnlockManager t:StyleSheet"))
            {
                var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(AssetDatabase.GUIDToAssetPath(guid));
                if (sheet != null) return sheet;
            }
            GameLog.Warn("[UnlockManager] UnlockManager.uss not found, so the window is unstyled.");
            return null;
        }

        private static List<T> Load<T>() where T : ScriptableObject
        {
            var result = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) result.Add(asset);
            }
            result.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            return result;
        }
    }
}
