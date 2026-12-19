using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.EditorTools
{
    /// <summary>
    /// Event Builder: create an event from a template in one click (asset, unlock id and pool entry
    /// are done for you), edit its text, choices and effects in one form, and watch a live in-game
    /// preview with a problem list. Edits support undo. Open via RhythmRogue > Event Builder.
    /// </summary>
    public class EventBuilderWindow : EditorWindow
    {
        private const string EventFolder = "Assets/_Project/SCO/Events";
        private static readonly Color Gold = new(0.941f, 0.808f, 0.431f);

        private enum Template { Blank, RiskForReward, PayToHeal }

        private readonly List<EventData> _events = new();
        private EventData _selected;
        private SerializedObject _so;
        private Template _template = Template.Blank;
        private string _newTitle = "";

        private TextField _newTitleField;
        private VisualElement _list, _form, _preview, _problems;

        /// <summary>Opens the builder.</summary>
        [MenuItem("RhythmRogue/Event Builder")]
        public static void Open()
        {
            var window = GetWindow<EventBuilderWindow>("Event Builder");
            window.minSize = new Vector2(900, 560);
        }

        private void OnFocus() => RefreshList();
        private void OnProjectChange() => RefreshList();

        /// <summary>Builds the three columns: event list, form, preview.</summary>
        public void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            foreach (string name in new[] { "UnlockManager", "EventBuilder" })
            {
                StyleSheet sheet = LoadSheet(name);
                if (sheet != null) root.styleSheets.Add(sheet);
            }
            root.AddToClassList("um-root");

            var header = Row("um-header");
            var titles = new VisualElement();
            titles.Add(Text("RHYTHMROGUE EDITOR TOOL", "um-eyebrow"));
            titles.Add(Text("Event Builder", "um-title"));
            header.Add(titles);
            root.Add(header);

            var layout = Row("eb-layout");

            var sidebar = new VisualElement();
            sidebar.AddToClassList("eb-sidebar");
            sidebar.Add(Text("NEW EVENT", "um-tile-label"));
            sidebar.Add(Text("Title", "um-muted", "um-small"));
            _newTitleField = new TextField { value = _newTitle };
            _newTitleField.RegisterValueChangedCallback(e => _newTitle = e.newValue);
            sidebar.Add(_newTitleField);
            sidebar.Add(Text("Start from", "um-muted", "um-small"));
            var template = new EnumField(_template);
            template.RegisterValueChangedCallback(e => _template = (Template)e.newValue);
            sidebar.Add(template);
            var create = new Button(CreateEvent) { text = "Create event" };
            create.AddToClassList("um-btn");
            create.AddToClassList("um-btn--primary");
            create.AddToClassList("eb-create");
            sidebar.Add(create);
            sidebar.Add(Text("EVENTS", "um-tile-label", "eb-list-head"));
            var listScroll = new ScrollView();
            listScroll.AddToClassList("eb-list");
            _list = new VisualElement();
            listScroll.Add(_list);
            sidebar.Add(listScroll);
            layout.Add(sidebar);

            var main = new ScrollView();
            main.AddToClassList("eb-main");
            _form = new VisualElement();
            main.Add(_form);
            layout.Add(main);

            var side = new ScrollView();
            side.AddToClassList("eb-side");
            side.Add(Text("IN-GAME PREVIEW", "um-tile-label"));
            _preview = new VisualElement();
            _preview.AddToClassList("eb-preview");
            side.Add(_preview);
            side.Add(Text("CHECKS", "um-tile-label"));
            _problems = new VisualElement();
            side.Add(_problems);
            layout.Add(side);

            root.Add(layout);

            RefreshList();
            if (_selected == null && _events.Count > 0) Select(_events[0]);
            else BuildForm();
        }

        // ---- Event list ----

        private void RefreshList()
        {
            if (_list == null) return;
            _events.Clear();
            _events.AddRange(Load<EventData>());
            if (_selected != null && !_events.Contains(_selected))
            {
                _selected = null;
                _so = null;
                BuildForm();
            }

            _list.Clear();
            List<EventPool> pools = Load<EventPool>();
            foreach (var e in _events)
            {
                EventData captured = e;
                var row = Row("um-row", "um-link", "eb-list-row", e == _selected ? "eb-list-row--active" : null);
                row.Add(Text(DisplayTitle(e), "um-strong"));
                if (e.StartsLocked) row.Add(Text("LOCKED", "um-pill", "um-pill--locked"));
                else if (pools.Count > 0 && !InAnyPool(pools, e)) row.Add(Text("NOT IN POOL", "um-pill", "um-pill--problem"));
                row.RegisterCallback<ClickEvent>(_ => Select(captured));
                _list.Add(row);
            }
        }

        private void Select(EventData e)
        {
            _selected = e;
            _so = e != null ? new SerializedObject(e) : null;
            RefreshList();
            BuildForm();
        }

        // ---- Form ----

        private void BuildForm()
        {
            if (_form == null) return;
            _form.Unbind();
            _form.Clear();
            if (_selected == null || _so == null)
            {
                _form.Add(Text("Pick an event on the left, or create one.", "um-muted"));
                RefreshPreview();
                return;
            }
            _so.Update();

            var basics = Section("Basics");
            basics.Add(Bind(new TextField("Title"), _so.FindProperty("eventTitle")));
            basics.Add(Bind(Multiline("Flavor text"), _so.FindProperty("flavorText")));
            basics.Add(Bind(new ColorField("Title colour"), _so.FindProperty("accentColor")));
            basics.Add(Text("Leave it white to use the default gold.", "um-muted", "um-small"));
            _form.Add(basics);

            var unlock = Section("Unlock and pool");
            var idRow = Row("eb-inline");
            var id = Bind(new TextField("Unlock id"), _so.FindProperty("_unlockId"));
            id.style.flexGrow = 1;
            idRow.Add(id);
            idRow.Add(SmallBtn("From title", () => SetString("_unlockId", MakeId(_selected.eventTitle))));
            unlock.Add(idRow);
            unlock.Add(Bind(new Toggle("Starts locked"), _so.FindProperty("_startsLocked")));
            // One toggle per pool: each area points at its own pool (Area.events).
            foreach (EventPool pool in Load<EventPool>())
            {
                EventPool captured = pool;
                var inPool = new Toggle($"In {pool.name}") { value = InPool(pool, _selected) };
                inPool.AddToClassList("eb-field");
                inPool.RegisterValueChangedCallback(e =>
                {
                    SetInPool(captured, _selected, e.newValue);
                    RefreshList();
                    RefreshPreview();
                });
                unlock.Add(inPool);
            }
            _form.Add(unlock);

            SerializedProperty choices = _so.FindProperty("choices");
            var choiceSection = Section($"Choices ({choices.arraySize})");
            for (int i = 0; i < choices.arraySize; i++) choiceSection.Add(ChoiceCard(choices, i));
            choiceSection.Add(SmallBtn("+ Add choice", AddChoice, "um-btn--primary"));
            _form.Add(choiceSection);

            // Fresh tracker each build, removed with the form, so trackers never pile up.
            var tracker = new VisualElement();
            _form.Add(tracker);
            tracker.TrackSerializedObjectValue(_so, _ =>
            {
                RefreshPreview();
                RefreshList();
            });

            RefreshPreview();
        }

        private VisualElement ChoiceCard(SerializedProperty choices, int index)
        {
            SerializedProperty choice = choices.GetArrayElementAtIndex(index);
            var card = new VisualElement();
            card.AddToClassList("um-card");
            card.AddToClassList("eb-choice");

            var top = Row("um-card-top");
            top.Add(Text($"Choice {index + 1}", "um-h2"));
            top.Add(SmallBtn("Remove", () => RemoveChoice(index), "um-btn--danger"));
            card.Add(top);

            card.Add(Bind(new TextField("Button label"), choice.FindPropertyRelative("Label")));
            card.Add(Bind(Multiline("Result text"), choice.FindPropertyRelative("ResultText")));

            SerializedProperty effects = choice.FindPropertyRelative("Effects");
            card.Add(Text("EFFECTS", "um-tile-label", "eb-effects-head"));
            if (effects.arraySize == 0)
                card.Add(Text("No effects: the choice only shows its result text.", "um-muted", "um-small"));
            for (int e = 0; e < effects.arraySize; e++) card.Add(EffectRow(effects, index, e));
            card.Add(SmallBtn("+ Add effect", () => AddEffect(index)));
            return card;
        }

        private VisualElement EffectRow(SerializedProperty effects, int choiceIndex, int effectIndex)
        {
            SerializedProperty effect = effects.GetArrayElementAtIndex(effectIndex);
            var row = Row("eb-effect");

            var kind = new EnumField(EventEffect.EffectKind.Currency);
            kind.AddToClassList("eb-kind");
            kind.BindProperty(effect.FindPropertyRelative("Kind"));

            var amount = new IntegerField();
            amount.AddToClassList("eb-amount");
            amount.BindProperty(effect.FindPropertyRelative("Amount"));

            var relic = new ObjectField { objectType = typeof(RelicData), allowSceneObjects = false };
            relic.AddToClassList("eb-relic");
            relic.BindProperty(effect.FindPropertyRelative("SpecificRelic"));

            var hint = Text("", "um-muted", "um-small", "eb-hint");

            void Sync(EventEffect.EffectKind k)
            {
                bool specific = k == EventEffect.EffectKind.GrantSpecificRelic;
                relic.style.display = specific ? DisplayStyle.Flex : DisplayStyle.None;
                amount.style.display = specific ? DisplayStyle.None : DisplayStyle.Flex;
                hint.text = AmountHint(k);
            }
            kind.RegisterValueChangedCallback(e => { if (e.newValue != null) Sync((EventEffect.EffectKind)e.newValue); });
            Sync((EventEffect.EffectKind)effect.FindPropertyRelative("Kind").enumValueIndex);

            row.Add(kind);
            row.Add(amount);
            row.Add(relic);
            row.Add(hint);
            row.Add(SmallBtn("Remove", () => RemoveEffect(choiceIndex, effectIndex)));
            return row;
        }

        private static string AmountHint(EventEffect.EffectKind k) => k switch
        {
            EventEffect.EffectKind.Currency => "Beats. Negative costs Beats",
            EventEffect.EffectKind.HealthFlat => "HP. Negative hurts",
            EventEffect.EffectKind.HealthPercent => "% of max HP. Negative hurts",
            EventEffect.EffectKind.GrantRandomRelic => "How many random relics",
            EventEffect.EffectKind.EncoreTokens => "How many Encore tokens",
            _ => "Pick the relic to grant"
        };

        // ---- Edits ----

        private void AddChoice()
        {
            _so.Update();
            SerializedProperty choices = _so.FindProperty("choices");
            int i = choices.arraySize;
            choices.arraySize++;
            SerializedProperty c = choices.GetArrayElementAtIndex(i);
            c.FindPropertyRelative("Label").stringValue = "Walk away";
            c.FindPropertyRelative("ResultText").stringValue = "";
            c.FindPropertyRelative("Effects").arraySize = 0;
            _so.ApplyModifiedProperties();
            Later(BuildForm);
        }

        private void RemoveChoice(int index)
        {
            _so.Update();
            _so.FindProperty("choices").DeleteArrayElementAtIndex(index);
            _so.ApplyModifiedProperties();
            Later(BuildForm);
        }

        private void AddEffect(int choiceIndex)
        {
            _so.Update();
            SerializedProperty effects = _so.FindProperty("choices").GetArrayElementAtIndex(choiceIndex).FindPropertyRelative("Effects");
            int i = effects.arraySize;
            effects.arraySize++;
            SerializedProperty e = effects.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("Kind").enumValueIndex = 0;
            e.FindPropertyRelative("Amount").intValue = 0;
            e.FindPropertyRelative("SpecificRelic").objectReferenceValue = null;
            _so.ApplyModifiedProperties();
            Later(BuildForm);
        }

        private void RemoveEffect(int choiceIndex, int effectIndex)
        {
            _so.Update();
            _so.FindProperty("choices").GetArrayElementAtIndex(choiceIndex).FindPropertyRelative("Effects").DeleteArrayElementAtIndex(effectIndex);
            _so.ApplyModifiedProperties();
            Later(BuildForm);
        }

        private void SetString(string property, string value)
        {
            _so.Update();
            _so.FindProperty(property).stringValue = value;
            _so.ApplyModifiedProperties();
        }

        private void CreateEvent()
        {
            string title = (_newTitle ?? "").Trim();
            if (title.Length == 0)
            {
                ShowNotification(new GUIContent("Give the event a title first."));
                return;
            }
            string id = MakeId(title);
            foreach (var e in _events)
            {
                if (e.UnlockId != id) continue;
                ShowNotification(new GUIContent($"An event with id {id} already exists."));
                return;
            }

            if (!AssetDatabase.IsValidFolder(EventFolder)) AssetDatabase.CreateFolder("Assets/_Project/SCO", "Events");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{EventFolder}/{SafeFileName(title)}.asset");

            var evt = CreateInstance<EventData>();
            evt.eventTitle = title;
            evt.choices = TemplateChoices(_template);
            AssetDatabase.CreateAsset(evt, path);

            var so = new SerializedObject(evt);
            so.FindProperty("_unlockId").stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            SetInPool(FindPool(), evt, true);
            AssetDatabase.SaveAssets();
            GameLog.Info($"[EventBuilder] Created {path} ({id}).");

            _newTitle = "";
            _newTitleField.SetValueWithoutNotify("");
            RefreshList();
            Select(evt);
        }

        private static EventChoice[] TemplateChoices(Template t) => t switch
        {
            Template.RiskForReward => new[]
            {
                Choice("Take it", "[Write what happens]",
                    Effect(EventEffect.EffectKind.HealthPercent, -20), Effect(EventEffect.EffectKind.GrantRandomRelic, 1)),
                Choice("Leave it", "[Write what happens]")
            },
            Template.PayToHeal => new[]
            {
                Choice("Pay 40 Beats", "[Write what happens]",
                    Effect(EventEffect.EffectKind.Currency, -40), Effect(EventEffect.EffectKind.HealthPercent, 30)),
                Choice("Walk away", "[Write what happens]")
            },
            _ => new[] { Choice("Walk away", "[Write what happens]") }
        };

        private static EventChoice Choice(string label, string result, params EventEffect[] effects) =>
            new() { Label = label, ResultText = result, Effects = effects };

        private static EventEffect Effect(EventEffect.EffectKind kind, int amount) => new() { Kind = kind, Amount = amount };

        // ---- Preview and checks ----

        private void RefreshPreview()
        {
            if (_preview == null) return;
            _preview.Clear();
            _problems.Clear();
            if (_selected == null) return;

            Color accent = _selected.accentColor;
            bool nearWhite = accent.r > 0.9f && accent.g > 0.9f && accent.b > 0.9f;
            var title = Text(string.IsNullOrWhiteSpace(_selected.eventTitle) ? "[Title]" : _selected.eventTitle.Trim(), "eb-p-title");
            title.style.color = nearWhite ? Gold : accent;
            _preview.Add(title);
            _preview.Add(Text(string.IsNullOrWhiteSpace(_selected.flavorText) ? "[Set the scene in the flavor text]" : _selected.flavorText, "eb-p-flavor"));

            foreach (var c in _selected.choices ?? Array.Empty<EventChoice>())
            {
                if (c == null) continue;
                var button = new VisualElement();
                button.AddToClassList("eb-p-choice");
                button.Add(Text(string.IsNullOrWhiteSpace(c.Label) ? "[Button label]" : c.Label, "eb-p-choice-label"));
                string summary = Summary(c);
                if (summary.Length > 0) button.Add(Text(summary, "eb-p-choice-sum"));
                _preview.Add(button);
            }

            List<string> problems = Problems(_selected);
            foreach (string p in problems) _problems.Add(Text(p, "um-warn", "um-small", "eb-problem"));
            if (problems.Count == 0) _problems.Add(Text("Ready to play.", "um-gold", "um-small", "eb-problem"));
        }

        private static string Summary(EventChoice c)
        {
            if (c.Effects == null) return "";
            var parts = new List<string>();
            foreach (var e in c.Effects)
            {
                if (e == null) continue;
                switch (e.Kind)
                {
                    case EventEffect.EffectKind.Currency when e.Amount != 0:
                        parts.Add($"{Signed(e.Amount)} Beats"); break;
                    case EventEffect.EffectKind.HealthFlat when e.Amount != 0:
                        parts.Add($"{Signed(e.Amount)} HP"); break;
                    case EventEffect.EffectKind.HealthPercent when e.Amount != 0:
                        parts.Add($"{Signed(e.Amount)}% HP"); break;
                    case EventEffect.EffectKind.GrantRandomRelic:
                        int n = Mathf.Max(1, e.Amount);
                        parts.Add(n == 1 ? "a random relic" : $"{n} random relics"); break;
                    case EventEffect.EffectKind.GrantSpecificRelic:
                        parts.Add(e.SpecificRelic != null ? "Relic: " + e.SpecificRelic.relicName : "Relic: [pick one]"); break;
                    case EventEffect.EffectKind.EncoreTokens:
                        int t = Mathf.Max(1, e.Amount);
                        parts.Add(t == 1 ? "an Encore token" : $"{t} Encore tokens"); break;
                }
            }
            return string.Join(", ", parts);
        }

        private static string Signed(int v) => v > 0 ? "+" + v : v.ToString();

        private List<string> Problems(EventData e)
        {
            var problems = new List<string>();
            if (string.IsNullOrWhiteSpace(e.eventTitle)) problems.Add("Add a title.");
            else if (e.eventTitle != e.eventTitle.Trim()) problems.Add("The title has a space at the start or end.");
            if (string.IsNullOrWhiteSpace(e.flavorText)) problems.Add("Add flavor text to set the scene.");

            int count = e.choices != null ? e.choices.Length : 0;
            if (count == 0) problems.Add("Add at least one choice.");
            if (count > 3) problems.Add("More than 3 choices may not fit on screen.");
            for (int i = 0; i < count; i++)
            {
                EventChoice c = e.choices[i];
                if (c == null) continue;
                if (string.IsNullOrWhiteSpace(c.Label)) problems.Add($"Choice {i + 1} needs a button label.");
                if (c.ResultText != null && c.ResultText.Contains("[Write")) problems.Add($"Choice {i + 1} still has placeholder result text.");
                if (c.Effects == null) continue;
                foreach (var effect in c.Effects)
                {
                    if (effect == null || effect.Kind != EventEffect.EffectKind.GrantSpecificRelic) continue;
                    if (effect.SpecificRelic == null) problems.Add($"Choice {i + 1} grants a specific relic, but none is picked.");
                    else if (effect.SpecificRelic.StartsLocked) problems.Add($"Choice {i + 1} grants a locked relic directly, skipping its unlock.");
                }
            }

            if (string.IsNullOrWhiteSpace(e.UnlockId)) problems.Add("No unlock id. Click From title.");
            else foreach (var other in _events)
                if (other != e && other.UnlockId == e.UnlockId) { problems.Add("Another event uses this unlock id."); break; }

            List<EventPool> pools = Load<EventPool>();
            if (pools.Count == 0) problems.Add("No EventPool asset found.");
            else if (!InAnyPool(pools, e)) problems.Add("Not in any event pool, so it never appears.");

            if (e.StartsLocked)
            {
                bool earned = false;
                foreach (var a in Load<AchievementData>()) if (a.reward == e) { earned = true; break; }
                if (!earned) problems.Add("Starts locked, but no achievement unlocks it.");
            }
            return problems;
        }

        // ---- Pool ----

        /// <summary>The pool new events go into: the first by name (DefaultEventPool). Move them with the pool toggles.</summary>
        private static EventPool FindPool()
        {
            List<EventPool> pools = Load<EventPool>();
            return pools.Count > 0 ? pools[0] : null;
        }

        private static bool InAnyPool(List<EventPool> pools, EventData e)
        {
            foreach (var pool in pools) if (InPool(pool, e)) return true;
            return false;
        }

        private static bool InPool(EventPool pool, EventData e)
        {
            foreach (var x in pool.AllEvents) if (x == e) return true;
            return false;
        }

        private static void SetInPool(EventPool pool, EventData e, bool on)
        {
            if (pool == null || e == null) return;
            var so = new SerializedObject(pool);
            SerializedProperty list = so.FindProperty("_allEvents");
            int at = -1;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == e) { at = i; break; }

            if (on && at < 0)
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = e;
            }
            else if (!on && at >= 0)
            {
                // Clear the reference first: on object lists the first delete only nulls the slot.
                list.GetArrayElementAtIndex(at).objectReferenceValue = null;
                list.DeleteArrayElementAtIndex(at);
            }
            so.ApplyModifiedProperties();
        }

        // ---- Small builders ----

        private void Later(Action action) => rootVisualElement.schedule.Execute(action);

        private static string DisplayTitle(EventData e) =>
            string.IsNullOrWhiteSpace(e.eventTitle) ? e.name : e.eventTitle.Trim();

        private static string MakeId(string title)
        {
            var sb = new StringBuilder();
            foreach (char ch in (title ?? "").Trim().ToLowerInvariant())
            {
                if (ch == '\'') continue;
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
            }
            return "event." + sb.ToString().Trim('_');
        }

        private static string SafeFileName(string title)
        {
            foreach (char bad in Path.GetInvalidFileNameChars()) title = title.Replace(bad.ToString(), "");
            return title;
        }

        private static TextField Multiline(string label)
        {
            var field = new TextField(label) { multiline = true };
            field.AddToClassList("eb-multiline");
            return field;
        }

        private static T Bind<T>(T field, SerializedProperty property) where T : VisualElement, IBindable
        {
            field.BindProperty(property);
            field.AddToClassList("eb-field");
            return field;
        }

        private static VisualElement Section(string title)
        {
            var section = new VisualElement();
            section.AddToClassList("eb-section");
            section.Add(Text(title, "um-h2"));
            return section;
        }

        private static Button SmallBtn(string text, Action onClick, params string[] classes)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("um-btn");
            button.AddToClassList("eb-small-btn");
            foreach (string c in classes) if (!string.IsNullOrEmpty(c)) button.AddToClassList(c);
            return button;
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

        private static StyleSheet LoadSheet(string fileName)
        {
            foreach (string guid in AssetDatabase.FindAssets(fileName + " t:StyleSheet"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != fileName) continue;
                var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
                if (sheet != null) return sheet;
            }
            GameLog.Warn($"[EventBuilder] {fileName}.uss not found, so part of the window is unstyled.");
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
