using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using RhythmRogue.Data;
using RhythmRogue.Util;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RhythmRogue.Map
{
    /// <summary>
    /// Draws the run map as world-space GameObjects on the painted spiral: one SpiralNodeView per
    /// MapNode, one SpiralPathView per connection, the player figurine and the animated altar.
    /// It handles picking nodes with the mouse, keyboard or gamepad, opens the existing MapUI info
    /// panel, and plays the player's hop along the path before raising <see cref="OnNodeConfirmed"/>,
    /// which MapScreen uses to start the battle, shop, rest or event.
    ///
    /// The static pieces (map art, altar, containers) live in the scene and are made by
    /// RhythmRogue > Build Spiral Map. Nodes and paths are spawned at runtime from the run's map.
    /// </summary>
    public class SpiralMapView : MonoBehaviour
    {
        private const int PlayerOrder = 101;
        private const int ArrowOrder = 950;
        private const int ArrowGap = 3;

        [Header("Theme")]
        [Tooltip("The area's look: map art, altar frames, palette, tempo and optional drawn sprites.")]
        [SerializeField] private MapTheme _theme;

        [Header("Scene Pieces (made by Build Spiral Map)")]
        [SerializeField] private SpriteRenderer _mapArt;
        [SerializeField] private SpriteRenderer _altar;
        [SerializeField] private Transform _pathRoot;
        [SerializeField] private Transform _nodeRoot;

        [Header("Player Hop")]
        [Tooltip("How fast the player travels along a path, in pixels per second. The hop time is clamped below.")]
        [SerializeField] private float _hopSpeed = 700f;
        [SerializeField] private float _hopMinSeconds = 0.35f;
        [SerializeField] private float _hopMaxSeconds = 0.8f;
        [Tooltip("How high the player jumps during the hop, in pixels.")]
        [SerializeField] private int _hopHeight = 8;

        /// <summary>Raised after the player has hopped to a confirmed node.</summary>
        public event Action<MapNode> OnNodeConfirmed;

        /// <summary>Raised when the player selects a node, by mouse, keys or gamepad. The camera goes back to following the player.</summary>
        public event Action<MapNode> OnNodeSelected;

        /// <summary>True once <see cref="Build"/> has run.</summary>
        public bool IsBuilt => _map != null;

        /// <summary>True when the run hasn't cleared a node yet, so the camera can show the whole map first.</summary>
        public bool IsNewRun { get; private set; }

        /// <summary>True while the player hops to a confirmed node.</summary>
        public bool IsHopping => _hopTarget != null;

        /// <summary>The pixel the player stands on.</summary>
        public Vector2Int PlayerPixel => _playerPixel;

        /// <summary>The player figure on the map, with its arrow. The area transition keeps it in its own colours.</summary>
        public Transform PlayerMarker => _player;

        private readonly List<SpiralNodeView> _nodes = new();
        private readonly Dictionary<int, SpiralNodeView> _nodesById = new();
        private readonly List<SpiralPathView> _paths = new();
        private readonly List<Vector2Int> _focus = new();

        private MapData _map;
        private MapUI _ui;
        private MapPixelArt _art;
        private Sprite[] _altarFrames;
        private Transform _player;
        private SpriteRenderer _playerSprite, _arrow;
        private Vector2Int _playerPixel;
        private int _arrowHeight;
        private SpiralNodeView _hovered, _selected, _hopTarget;
        private bool _inputLocked;
        private SpiralMapCamera _mapCamera;

        // The node whose candle last lit up, so it only ignites once per clear, not on every visit.
        private static string s_seed;
        private static int s_litNodeId = -1;

        /// <summary>
        /// Points the camera should keep in view: the player, plus the nodes they can pick next
        /// (or the node they're hopping to).
        /// </summary>
        public IReadOnlyList<Vector2Int> FocusPixels
        {
            get
            {
                _focus.Clear();
                _focus.Add(_playerPixel + new Vector2Int(0, -6));
                if (_hopTarget != null)
                {
                    _focus.Add(_hopTarget.AimPixel);
                    return _focus;
                }
                foreach (var view in _nodes)
                    if (view.NodeState == SpiralNodeView.State.Reachable) _focus.Add(view.AimPixel);
                return _focus;
            }
        }

        /// <summary>Use an area's look for the next <see cref="Build"/>. Null keeps the theme set in the scene.</summary>
        public void SetTheme(MapTheme theme)
        {
            if (theme != null) _theme = theme;
        }

        /// <summary>
        /// Spawn the map for a run and hook up the info panel. Call after MapUI.BuildMap, with
        /// MapUI in world-space mode so it only draws the HUD and the panel.
        /// </summary>
        public void Build(MapData map, MapUI ui)
        {
            Unhook();
            ClearSpawned();
            _map = map;
            _ui = ui;
            _inputLocked = false;
            _hopTarget = _hovered = _selected = null;

            if (map == null)
            {
                GameLog.Error("[SpiralMapView] No map to build.");
                return;
            }
            if (_theme == null)
                GameLog.Warn("[SpiralMapView] No MapTheme assigned. Using the Sanctum palette and no map art.");

            _art = _theme != null
                ? new MapPixelArt(_theme.Palette, _theme.iconColors?.ToArray())
                : new MapPixelArt(MapPixelArt.SanctumPalette);
            SetupStaticArt();

            var beat = GetComponent<MapBeat>();
            if (beat != null && _theme != null) beat.SetBpm(_theme.bpm);

            if (s_seed != map.Seed)
            {
                s_seed = map.Seed;
                s_litNodeId = -1;
            }
            bool ignite = map.CurrentNode != null && map.CurrentNode.Id != s_litNodeId;
            if (map.CurrentNode != null) s_litNodeId = map.CurrentNode.Id;
            IsNewRun = map.CurrentNode == null;

            foreach (var node in map.AllNodes) CreateNode(node);
            foreach (var node in map.AllNodes)
                foreach (var next in node.Connections)
                    CreatePath(node, next, SpiralLayout.PathPixels(node, next, map));
            if (map.Layers.Count > 0)
                foreach (var first in map.Layers[0])
                    CreatePath(null, first, SpiralLayout.Line(SpiralLayout.EntrancePixel, NodeView(first).Pixel));

            CreatePlayer();
            RefreshStates(ignite);

            if (_ui != null)
            {
                _ui.OnNodeConfirmed += HandleConfirmed;
                _ui.OnInfoPanelClosed += HandlePanelClosed;
            }
        }

        private void Update()
        {
            if (_map == null) return;
            AnimateAltar();
            AnimateArrow();
            if (_hopTarget != null || _inputLocked || AreaTransition.IsPlaying) return;
            HandlePointer();
            HandleButtons();
        }

        private void OnDestroy()
        {
            Unhook();
            _art?.Release();
        }

        // ------------------------------------------------------------
        // Building
        // ------------------------------------------------------------

        private void SetupStaticArt()
        {
            if (_mapArt != null && _theme != null && _theme.mapSprite != null)
            {
                _mapArt.sprite = _theme.mapSprite;
                _mapArt.sortingOrder = 0;
            }

            // The camera shows past the map's edge when zoomed out, so match the area's darkest colour.
            Camera cam = Camera.main;
            if (cam != null && _theme != null) cam.backgroundColor = _theme.bgDeep;

            _altarFrames = _theme != null ? _theme.altarFrames : null;
            if (_altar != null && _theme != null)
            {
                _altar.transform.localPosition = new Vector3(_theme.altarOffset.x, -_theme.altarOffset.y, 0f) / SpiralLayout.PixelsPerUnit;
                _altar.sortingOrder = 100 + SpiralLayout.BossPixel.y + 6;
                if (_altarFrames != null && _altarFrames.Length > 0) _altar.sprite = _altarFrames[0];
            }
        }

        private void CreateNode(MapNode node)
        {
            var go = new GameObject();
            go.transform.SetParent(NodeRoot, false);
            var view = go.AddComponent<SpiralNodeView>();
            view.Init(node, SpiralLayout.NodePixel(node, _map), _art, _theme);
            _nodes.Add(view);
            _nodesById[node.Id] = view;
        }

        private void CreatePath(MapNode from, MapNode to, List<Vector2Int> pixels)
        {
            var go = new GameObject();
            go.transform.SetParent(PathRoot, false);
            var view = go.AddComponent<SpiralPathView>();
            view.Init(from, to, pixels, _art.Colors);
            _paths.Add(view);
        }

        private void CreatePlayer()
        {
            _player = new GameObject("Player").transform;
            _player.SetParent(NodeRoot, false);
            _playerSprite = _player.gameObject.AddComponent<SpriteRenderer>();

            // Same figure as in battle (PlayerVisual on MapUI) until the map gets its own player sprite.
            CharacterVisualConfig visual = _ui != null ? _ui.PlayerVisual : null;
            _playerSprite.sprite = visual != null ? visual.MapSprite : PlaceholderCharacterArt.PlaceholderSprite;
            _arrowHeight = Mathf.CeilToInt(_playerSprite.sprite.bounds.max.y * SpiralLayout.PixelsPerUnit) + ArrowGap;

            var arrow = new GameObject("Arrow");
            arrow.transform.SetParent(_player, false);
            _arrow = arrow.AddComponent<SpriteRenderer>();
            _arrow.sprite = _art.Arrow;
            _arrow.sortingOrder = ArrowOrder;
        }

        private void ClearSpawned()
        {
            foreach (var root in new[] { _nodeRoot, _pathRoot })
            {
                if (root == null) continue;
                for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
            }
            _nodes.Clear();
            _nodesById.Clear();
            _paths.Clear();
            _art?.Release();
            _player = null;
        }

        private Transform NodeRoot => _nodeRoot != null ? _nodeRoot : transform;
        private Transform PathRoot => _pathRoot != null ? _pathRoot : transform;

        private SpiralNodeView NodeView(MapNode node) =>
            node != null && _nodesById.TryGetValue(node.Id, out var view) ? view : null;

        // ------------------------------------------------------------
        // State
        // ------------------------------------------------------------

        private void RefreshStates(bool igniteCurrent)
        {
            MapNode current = _map.CurrentNode;
            foreach (var view in _nodes)
            {
                MapNode n = view.Node;
                var state = n == current ? SpiralNodeView.State.Current
                          : n.IsCompleted ? SpiralNodeView.State.Visited
                          : n.IsAccessible ? SpiralNodeView.State.Reachable
                          : SpiralNodeView.State.Locked;
                view.SetState(state, igniteCurrent && n == current);
            }

            foreach (var path in _paths) path.SetState(PathState(path));

            var currentView = NodeView(current);
            SetPlayerPixel(currentView != null ? currentView.Pixel : SpiralLayout.EntrancePixel, 0);
            RefreshHighlights();
        }

        private SpiralPathView.State PathState(SpiralPathView path)
        {
            MapNode from = path.From, to = path.To;
            bool toReachable = to.IsAccessible && !to.IsCompleted;
            if (from == null)
                return to.IsCompleted ? SpiralPathView.State.Visited
                     : _map.CurrentNode == null && toReachable ? SpiralPathView.State.Reachable
                     : SpiralPathView.State.Locked;
            if (from.IsCompleted && to.IsCompleted) return SpiralPathView.State.Visited;
            if (from == _map.CurrentNode && toReachable) return SpiralPathView.State.Reachable;
            return SpiralPathView.State.Locked;
        }

        private void RefreshHighlights()
        {
            foreach (var view in _nodes)
                view.SetHighlight(view == _hovered && view != _selected, view == _selected);
        }

        private void SetPlayerPixel(Vector2Int pixel, int lift)
        {
            _playerPixel = pixel;
            if (_player == null) return;
            _player.localPosition = SpiralLayout.PixelToWorld(pixel + new Vector2Int(0, -lift));
            _playerSprite.sortingOrder = PlayerOrder + pixel.y;
        }

        // ------------------------------------------------------------
        // Animation
        // ------------------------------------------------------------

        private void AnimateAltar()
        {
            if (_altar == null || _altarFrames == null || _altarFrames.Length == 0) return;
            int perBeat = _theme != null ? _theme.altarFramesPerBeat : 4;
            long frame = (long)(MapBeat.Beats * perBeat) % _altarFrames.Length;
            _altar.sprite = _altarFrames[frame];
        }

        private void AnimateArrow()
        {
            if (_arrow == null) return;
            _arrow.enabled = _hopTarget == null && !_inputLocked;
            int height = _arrowHeight + (MapBeat.OnBeat ? 1 : 0);
            _arrow.transform.localPosition = new Vector3(0f, height / (float)SpiralLayout.PixelsPerUnit, 0f);
        }

        // ------------------------------------------------------------
        // Input
        // ------------------------------------------------------------

        private void HandlePointer()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            var cam = Camera.main;
            if (mouse == null || cam == null) return;
            if (_mapCamera == null) _mapCamera = cam.GetComponent<SpiralMapCamera>();

            bool dragging = _mapCamera != null && _mapCamera.IsDragging;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            SpiralNodeView hit = null;
            if (!overUI && !dragging)
            {
                Vector2 screen = mouse.position.ReadValue();
                Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
                hit = HitTest(SpiralLayout.WorldToPoint(transform.InverseTransformPoint(world)));
            }

            if (hit != _hovered)
            {
                _hovered = hit;
                RefreshHighlights();
            }

            // A click lands on release, so a press that turns into a map drag picks nothing.
            bool clicked = _mapCamera != null ? _mapCamera.ClickedThisFrame : mouse.leftButton.wasPressedThisFrame;
            if (hit != null && clicked)
            {
                if (hit == _selected) _ui?.ConfirmSelected();
                else Select(hit);
            }
#endif
        }

        private void HandleButtons()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool next = (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame))
                     || (pad != null && (pad.dpad.right.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame));
            bool prev = (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
                     || (pad != null && (pad.dpad.left.wasPressedThisFrame || pad.dpad.up.wasPressedThisFrame));
            bool submit = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                       || (pad != null && pad.buttonSouth.wasPressedThisFrame);

            if (next || prev)
            {
                CycleSelection(next ? 1 : -1);
            }
            else if (submit)
            {
                if (_selected == null) CycleSelection(1);
                // When the Enter button has keyboard focus, the UI presses it itself.
                else if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null) _ui?.ConfirmSelected();
            }
#endif
        }

        private SpiralNodeView HitTest(Vector2 point)
        {
            SpiralNodeView best = null;
            float bestDistance = float.MaxValue;
            foreach (var view in _nodes)
            {
                if (view.NodeState != SpiralNodeView.State.Reachable) continue;
                Vector2 aim = view.AimPixel + new Vector2(0.5f, 0.5f);
                float d = Vector2.Distance(point, aim);
                if (d < view.PickRadius && d < bestDistance)
                {
                    best = view;
                    bestDistance = d;
                }
            }
            return best;
        }

        private void CycleSelection(int direction)
        {
            var options = new List<SpiralNodeView>();
            foreach (var view in _nodes)
                if (view.NodeState == SpiralNodeView.State.Reachable) options.Add(view);
            if (options.Count == 0) return;
            options.Sort((a, b) => a.Pixel.x.CompareTo(b.Pixel.x));

            int index = _selected != null ? options.IndexOf(_selected) : -1;
            index = index < 0
                ? (direction > 0 ? 0 : options.Count - 1)
                : (index + direction + options.Count) % options.Count;
            Select(options[index]);
        }

        private void Select(SpiralNodeView view)
        {
            _selected = view;
            RefreshHighlights();
            _ui?.ShowNodeInfo(view.Node);
            OnNodeSelected?.Invoke(view.Node);
        }

        private void HandlePanelClosed()
        {
            _selected = null;
            RefreshHighlights();
        }

        private void HandleConfirmed(MapNode node)
        {
            var target = NodeView(node);
            if (target == null || _hopTarget != null || _inputLocked) return;
            StartCoroutine(Hop(target));
        }

        // ------------------------------------------------------------
        // Hop
        // ------------------------------------------------------------

        private IEnumerator Hop(SpiralNodeView target)
        {
            _hopTarget = target;
            _selected = _hovered = null;
            RefreshHighlights();

            List<Vector2Int> route = RouteTo(target.Node);
            float seconds = Mathf.Clamp(route.Count / Mathf.Max(1f, _hopSpeed), _hopMinSeconds, _hopMaxSeconds);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                float eased = Mathf.SmoothStep(0f, 1f, t);
                int index = Mathf.Clamp(Mathf.RoundToInt(eased * (route.Count - 1)), 0, route.Count - 1);
                SetPlayerPixel(route[index], Mathf.RoundToInt(Mathf.Sin(Mathf.PI * t) * _hopHeight));
                yield return null;
            }

            SetPlayerPixel(target.Pixel, 0);
            _hopTarget = null;
            _inputLocked = true; // MapScreen now changes scene
            OnNodeConfirmed?.Invoke(target.Node);
        }

        private List<Vector2Int> RouteTo(MapNode node)
        {
            foreach (var path in _paths)
                if (path.From == _map.CurrentNode && path.To == node)
                    return new List<Vector2Int>(path.Pixels);
            return SpiralLayout.Line(_playerPixel, NodeView(node).Pixel);
        }

        private void Unhook()
        {
            if (_ui == null) return;
            _ui.OnNodeConfirmed -= HandleConfirmed;
            _ui.OnInfoPanelClosed -= HandlePanelClosed;
        }
    }
}
