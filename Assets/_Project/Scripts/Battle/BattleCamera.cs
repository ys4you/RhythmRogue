using UnityEngine;
using RhythmRogue.Core;
using RhythmRogue.Data;

namespace RhythmRogue.Battle
{
    /// <summary>
    /// FNF-style battle camera. Zooms toward whoever is singing and goes back to the full picture when
    /// both or nobody sing. It moves and scales a stage holding the background and characters instead of
    /// the camera, so the arrows, notes, UI and the Pixel Perfect Camera are never touched. Decides once
    /// per beat from the highways' notes, then eases one transform per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public class BattleCamera : MonoBehaviour
    {
        private enum Focus { Middle, Enemy, Player }

        [Tooltip("Zoom while focused on a singer. 1.2 keeps whole screen pixels per art pixel at 1080p.")]
        [SerializeField, Range(1f, 1.5f)] private float _focusZoom = 1.2f;

        [Tooltip("Beats before a side's first note that the camera starts moving to it.")]
        [SerializeField, Range(0f, 4f)] private float _leadBeats = 1f;

        [Tooltip("Beats a side must be silent before it stops counting as singing.")]
        [SerializeField, Range(0f, 8f)] private float _quietBeats = 2f;

        [Tooltip("About how many beats one move takes.")]
        [SerializeField, Range(0.25f, 4f)] private float _moveBeats = 1f;

        private const float PixelsPerUnit = 32f;
        // SmoothDamp is about 96% of the way after 2.5 smooth times, so a move lands in _moveBeats.
        private const float SmoothTimePerMove = 0.4f;
        private const float RestEpsilon = 0.0005f;
        private const int MiddleConfirmBeats = 2;

        private Transform _stage;
        private Conductor _conductor;
        private HighwayBase _enemyHighway, _playerHighway;
        private Vector2 _centre, _enemyPoint, _playerPoint, _halfView;
        private Focus _focus;
        private int _middleVotes;

        private Vector2 _look, _lookVelocity;
        private float _zoom = 1f, _zoomVelocity;
        private bool _atRest = true;

        /// <summary>The root that holds the scenery. Parent anything that should move with the background here.</summary>
        public Transform Stage => _stage;

        /// <summary>
        /// Puts the background and characters on a stage and starts following the song. Call once, after
        /// they are all placed. Any part may be null.
        /// </summary>
        public void Setup(Conductor conductor, HighwayBase enemyHighway, HighwayBase playerHighway,
                          Transform background, SpriteRenderer enemy, PlayerCharacter player)
        {
            _conductor = conductor;
            _enemyHighway = enemyHighway;
            _playerHighway = playerHighway;

            Camera cam = Camera.main;
            _centre = background != null ? (Vector2)background.position
                    : cam != null ? (Vector2)cam.transform.position : Vector2.zero;
            _halfView = new Vector2(BattleBackgroundTheme.Width, BattleBackgroundTheme.Height) * (0.5f / PixelsPerUnit);

            SpriteRenderer playerSprite = player != null ? player.GetComponentInChildren<SpriteRenderer>() : null;
            _enemyPoint = enemy != null && enemy.sprite != null ? (Vector2)enemy.bounds.center : _centre;
            _playerPoint = playerSprite != null && playerSprite.sprite != null ? (Vector2)playerSprite.bounds.center : _centre;

            // At the origin with scale 1, so every part keeps its world position as its local one.
            _stage = new GameObject("BattleStage").transform;
            if (background != null) background.SetParent(_stage, worldPositionStays: true);
            if (enemy != null) enemy.transform.SetParent(_stage, worldPositionStays: true);
            if (player != null) player.transform.SetParent(_stage, worldPositionStays: true);

            _look = _centre;
            _zoom = 1f;

            if (_conductor != null) _conductor.OnBeat += OnBeat;
        }

        private void OnDestroy()
        {
            if (_conductor != null) _conductor.OnBeat -= OnBeat;
        }

        /// <summary>
        /// Picks who to look at: a side sings when it has a note between quietBeats ago and leadBeats ahead.
        /// Going from a singer back to the middle needs two beats in a row, so a turn passing from one
        /// side to the other (a beat where both still count) goes straight across.
        /// </summary>
        private void OnBeat(int _)
        {
            float now = _conductor.SongPositionInBeats;
            bool enemy = _enemyHighway != null && _enemyHighway.HasNotesBetween(now - _quietBeats, now + _leadBeats);
            bool player = _playerHighway != null && _playerHighway.HasNotesBetween(now - _quietBeats, now + _leadBeats);
            Focus next = enemy == player ? Focus.Middle : enemy ? Focus.Enemy : Focus.Player;

            if (next == Focus.Middle && _focus != Focus.Middle && ++_middleVotes < MiddleConfirmBeats) return;
            _middleVotes = 0;
            _focus = next;
        }

        private void LateUpdate()
        {
            if (_stage == null) return;

            if (!CameraMovementSetting.Enabled)
            {
                SnapToMiddle();
                return;
            }

            if (_conductor != null && _conductor.IsPaused) return;
            if (_conductor == null || !_conductor.IsPlaying) _focus = Focus.Middle;

            float targetZoom = _focus == Focus.Middle ? 1f : _focusZoom;
            Vector2 targetLook = Clamp(_focus switch
            {
                Focus.Enemy => _enemyPoint,
                Focus.Player => _playerPoint,
                _ => _centre
            }, targetZoom);

            bool arrived = Mathf.Abs(_zoom - targetZoom) < RestEpsilon && (_look - targetLook).sqrMagnitude < RestEpsilon * RestEpsilon;
            if (arrived)
            {
                if (_atRest) return;
                _zoom = targetZoom;
                _look = targetLook;
                _zoomVelocity = 0f;
                _lookVelocity = Vector2.zero;
                _atRest = true;
            }
            else
            {
                float beatSeconds = _conductor != null && _conductor.SecPerBeat > 0f ? _conductor.SecPerBeat : 0.5f;
                float smoothTime = Mathf.Max(0.01f, _moveBeats * beatSeconds * SmoothTimePerMove);
                _zoom = Mathf.SmoothDamp(_zoom, targetZoom, ref _zoomVelocity, smoothTime);
                _look = Vector2.SmoothDamp(_look, targetLook, ref _lookVelocity, smoothTime);
                _atRest = false;
            }

            Apply();
        }

        /// <summary>Jumps straight back to the full picture (camera movement turned off).</summary>
        private void SnapToMiddle()
        {
            if (_atRest && Mathf.Approximately(_zoom, 1f) && _look == _centre) return;
            _zoom = 1f;
            _look = _centre;
            _zoomVelocity = 0f;
            _lookVelocity = Vector2.zero;
            _atRest = true;
            Apply();
        }

        /// <summary>Scales the stage by the zoom and shifts it so the look point lands on the screen centre.</summary>
        private void Apply()
        {
            Vector2 look = Clamp(_look, _zoom);
            Vector2 position = _centre - _zoom * look;
            _stage.localScale = new Vector3(_zoom, _zoom, 1f);
            _stage.position = new Vector3(position.x, position.y, 0f);
        }

        /// <summary>Keeps the view inside the background at this zoom, so its edge never shows.</summary>
        private Vector2 Clamp(Vector2 look, float zoom)
        {
            Vector2 room = _halfView * (1f - 1f / Mathf.Max(1f, zoom));
            return new Vector2(Mathf.Clamp(look.x, _centre.x - room.x, _centre.x + room.x),
                               Mathf.Clamp(look.y, _centre.y - room.y, _centre.y + room.y));
        }
    }
}
