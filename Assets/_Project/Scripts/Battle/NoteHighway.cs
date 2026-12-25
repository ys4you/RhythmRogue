using System;
using System.Collections.Generic;
using UnityEngine;
using RhythmRogue.Core;
using RhythmRogue.Data;
using RhythmRogue.Util;

namespace RhythmRogue.Battle
{
    [DisallowMultipleComponent]
    public class NoteHighway : HighwayBase
    {
        [Header("Miss Timing")]
        [Tooltip("How long after a note's beat it stays hittable, in milliseconds. Should match the " +
                 "NoteMatcher hit window (110). Once a note is older than this without being hit it is " +
                 "judged a Miss immediately, so the combo break and damage land at the hit line instead " +
                 "of when the note finishes scrolling off (which read as misses registering too late).")]
        [SerializeField] private float _missWindowMs = 110f;

        private LoadedChart _chart;
        private List<NoteData> _assembledNotes;
        private bool _useAssembledNotes;
        private int _nextSpawnIndex;
        private Material _ghostMaterial;
        private float _ghostFadeStart;
        private readonly List<NoteView> _activeNotes = new();
        private readonly List<NoteView> _pendingDespawn = new();
        private readonly List<NoteView> _newlyMissed = new();

        // Stretches of a lane a boss rule has made off-limits ("No left!"). Beats are [From, To).
        private struct ForbiddenWindow { public int Lane; public float From; public float To; public Color Tint; }
        private readonly List<ForbiddenWindow> _forbidden = new(2);
        private Color[] _receptorBaseColors;
        private float _lastBeatHeight;

        public event Action<NoteView> OnNoteMissedEvent;
        public IReadOnlyList<NoteView> ActiveNotes => _activeNotes;
        public float HitLineY => _receptorY;
        public float BeatHeight => _beatHeight;

        // Hit window in beats at the current BPM. The ms window is a BPM-independent reaction time;
        // converting it each frame keeps the miss point a constant time past the line at any tempo.
        private float MissWindowBeats => (_conductor != null && _conductor.SecPerBeat > 0f)
            ? (_missWindowMs / 1000f) / _conductor.SecPerBeat
            : 0f;

        protected override string GetReceptorPrefix() => "Receptor";

        private void Update()
        {
            SyncScrollDirection();
            UpdateGhostMaterial();
            if (!_conductor.IsPlaying || _conductor.IsPaused) return;
            if (_chart == null && !_useAssembledNotes) return;

            float currentBeat = _conductor.SongPositionInBeats;
            SpawnUpcomingNotes(currentBeat);
            ScrollActiveNotes(currentBeat);
            DespawnPassedNotes(currentBeat);
            if (_forbidden.Count > 0) UpdateForbiddenReceptors(currentBeat);
        }

        public void LoadChart(LoadedChart chart)
        {
            if (chart == null) { GameLog.Error("[NoteHighway] Cannot load null chart."); return; }
            ClearAllNotes();
            _chart = chart;
            _assembledNotes = null;
            _useAssembledNotes = false;
            _nextSpawnIndex = 0;
            GameLog.Info($"[NoteHighway] Chart loaded: {chart.SongName} - {chart.NoteCount} notes");
        }

        public void LoadNotes(IReadOnlyList<StampedNote> stampedNotes)
        {
            if (stampedNotes == null || stampedNotes.Count == 0)
            {
                GameLog.Warn("[NoteHighway] LoadNotes called with empty note list.");
                ClearAllNotes();
                return;
            }

            ClearAllNotes();
            _chart = null;
            _assembledNotes = new List<NoteData>(stampedNotes.Count);

            for (int i = 0; i < stampedNotes.Count; i++)
            {
                StampedNote s = stampedNotes[i];
                NoteType type = s.IsTap ? NoteType.Tap : NoteType.Hold;
                _assembledNotes.Add(new NoteData(s.Beat, s.Lane, type, s.HoldBeats));
            }

            _useAssembledNotes = true;
            _nextSpawnIndex = 0;
            GameLog.Info($"[NoteHighway] Assembled notes loaded: {_assembledNotes.Count} notes");
        }

        /// <summary>
        /// Replace the not-yet-spawned tail of the chart with a different set of notes, from
        /// <paramref name="fromBeat"/> onward. Used for a mid-song difficulty phase: the fight
        /// assembles a denser chart for the same song up front and splices it in here.
        ///
        /// Seamless by construction. Notes before <see cref="SpawnLeadBeats"/> have already spawned
        /// and are never touched, so pass a <paramref name="fromBeat"/> beyond the spawn horizon and
        /// nothing on screen moves, disappears, or pops in. The player's in-flight notes play out and
        /// the new chart simply arrives behind them.
        ///
        /// Returns how many notes were spliced in, 0 if the new chart had nothing past the seam
        /// (in which case nothing is changed), or -1 if this highway is on the legacy authored-chart
        /// path, which does not support splicing.
        /// </summary>
        public int SpliceNotesFrom(IReadOnlyList<StampedNote> notes, float fromBeat)
        {
            if (!_useAssembledNotes || _assembledNotes == null)
            {
                GameLog.Warn("[NoteHighway] SpliceNotesFrom needs the assembled-note path; " +
                             "an authored (legacy) chart cannot be spliced. Ignoring.");
                return -1;
            }
            if (notes == null || notes.Count == 0) return 0;

            // Count the incoming notes past the seam first. If there are none, leave the existing
            // tail alone rather than silently deleting the rest of the fight.
            int incoming = 0;
            for (int i = 0; i < notes.Count; i++)
                if (notes[i].Beat >= fromBeat) incoming++;

            if (incoming == 0)
            {
                GameLog.Warn($"[NoteHighway] Splice at beat {fromBeat:F1} found no replacement notes; " +
                             "keeping the current chart.");
                return 0;
            }

            // Everything below _nextSpawnIndex has already spawned. Rebuild only the tail:
            // keep the queued notes that land BEFORE the seam, then add the new ones after it.
            var tail = new List<NoteData>(_assembledNotes.Count - _nextSpawnIndex + incoming);

            for (int i = _nextSpawnIndex; i < _assembledNotes.Count; i++)
                if (_assembledNotes[i].BeatPosition < fromBeat) tail.Add(_assembledNotes[i]);

            for (int i = 0; i < notes.Count; i++)
            {
                StampedNote s = notes[i];
                if (s.Beat < fromBeat) continue;
                tail.Add(new NoteData(s.Beat, s.Lane, s.IsTap ? NoteType.Tap : NoteType.Hold, s.HoldBeats));
            }

            tail.Sort((a, b) => a.BeatPosition.CompareTo(b.BeatPosition));

            // Swap the tail in place. _nextSpawnIndex stays valid because the spawned prefix is
            // untouched and keeps its length.
            _assembledNotes.RemoveRange(_nextSpawnIndex, _assembledNotes.Count - _nextSpawnIndex);
            _assembledNotes.AddRange(tail);

            GameLog.Info($"[NoteHighway] Spliced {incoming} notes from beat {fromBeat:F1}; " +
                         $"{_assembledNotes.Count} total, {_assembledNotes.Count - _nextSpawnIndex} still queued.");
            return incoming;
        }

        /// <summary>
        /// Make notes dither away before the receptor (Ghost Notes relic). Distances are world units
        /// above the receptor; a start of 0 turns it off. Affects notes spawned after the call.
        /// </summary>
        public void SetGhostFade(float startUnits, float endUnits)
        {
            _ghostFadeStart = 0f;
            if (startUnits <= 0f) return;

            if (_ghostMaterial == null)
            {
                Shader shader = Resources.Load<Shader>("Shaders/GhostNote");
                if (shader == null) { GameLog.Error("[NoteHighway] Ghost note shader missing."); return; }
                _ghostMaterial = new Material(shader);
            }

            _ghostFadeStart = startUnits;
            _ghostMaterial.SetFloat("_FadeStart", startUnits);
            _ghostMaterial.SetFloat("_FadeEnd", Mathf.Min(endUnits, startUnits - 0.01f));
            UpdateGhostMaterial();
        }

        /// <summary>Keep the fade lined up with the receptor, which moves when the scroll direction flips.</summary>
        private void UpdateGhostMaterial()
        {
            if (_ghostFadeStart <= 0f) return;
            _ghostMaterial.SetFloat("_ReceptorY", _receptorY);
            _ghostMaterial.SetFloat("_DirSign", _dirSign);
        }

        public void ClearAllNotes()
        {
            foreach (NoteView note in _activeNotes) ReturnNoteView(note);
            _activeNotes.Clear();
            _pendingDespawn.Clear();
            _newlyMissed.Clear();
            _nextSpawnIndex = 0;
            ClearForbiddenLanes();
        }

        /// <summary>
        /// Make a lane off-limits for [fromBeat, toBeat): those notes are tinted, pressing one is a
        /// miss, and letting one pass costs nothing. Notes already on screen are tinted at once, and
        /// the lane's receptor stays tinted until the window has passed.
        /// </summary>
        public void ForbidLane(int lane, float fromBeat, float toBeat, Color tint)
        {
            if (_receptors == null || lane < 0 || lane >= _receptors.Length || toBeat <= fromBeat) return;

            if (_receptorBaseColors == null)
            {
                _receptorBaseColors = new Color[_receptors.Length];
                for (int i = 0; i < _receptors.Length; i++)
                    _receptorBaseColors[i] = _receptors[i] != null ? _receptors[i].color : Color.white;
            }

            _forbidden.Add(new ForbiddenWindow { Lane = lane, From = fromBeat, To = toBeat, Tint = tint });
            if (_receptors[lane] != null) _receptors[lane].color = tint;

            foreach (NoteView note in _activeNotes)
                if (!note.IsProcessed && !note.IsBeingHeld && IsForbidden(note.Data, out Color t)) note.MarkForbidden(t);
        }

        /// <summary>
        /// End every forbidden window early. Notes already on screen keep their status (the player
        /// has seen them); notes that have not spawned yet are normal again.
        /// </summary>
        public void EndForbiddenLanes()
        {
            float horizon = _nextSpawnIndex < QueuedNoteCount ? NoteAt(_nextSpawnIndex).BeatPosition : float.MaxValue;
            for (int i = 0; i < _forbidden.Count; i++)
            {
                ForbiddenWindow w = _forbidden[i];
                w.To = Mathf.Min(w.To, Mathf.Max(w.From, horizon));
                _forbidden[i] = w;
            }
        }

        /// <summary>How many player notes land in [fromBeat, toBeat). Used to find quiet bars.</summary>
        public int CountNotesBetween(float fromBeat, float toBeat)
        {
            int count = 0;
            int total = QueuedNoteCount;
            for (int i = 0; i < total; i++)
            {
                float beat = NoteAt(i).BeatPosition;
                if (beat < fromBeat) continue;
                if (beat >= toBeat) break;
                count++;
            }
            return count;
        }

        /// <inheritdoc/>
        public override bool HasNotesBetween(float fromBeat, float toBeat)
        {
            int total = QueuedNoteCount;
            for (int i = 0; i < total; i++)
            {
                NoteData note = NoteAt(i);
                if (note.BeatPosition > toBeat) break;
                if (note.EndBeatPosition >= fromBeat) return true;
            }
            return false;
        }

        private int QueuedNoteCount => _useAssembledNotes ? (_assembledNotes?.Count ?? 0) : (_chart?.NoteCount ?? 0);
        private NoteData NoteAt(int index) => _useAssembledNotes ? _assembledNotes[index] : _chart.Notes[index];

        private bool IsForbidden(NoteData data, out Color tint)
        {
            for (int i = 0; i < _forbidden.Count; i++)
            {
                ForbiddenWindow w = _forbidden[i];
                if (w.Lane == data.Lane && data.BeatPosition >= w.From && data.BeatPosition < w.To)
                {
                    tint = w.Tint;
                    return true;
                }
            }
            tint = default;
            return false;
        }

        /// <summary>Drop windows whose last note has passed the hit line, and restore those receptors.</summary>
        private void UpdateForbiddenReceptors(float currentBeat)
        {
            float passed = currentBeat - MissWindowBeats;
            for (int i = _forbidden.Count - 1; i >= 0; i--)
            {
                if (_forbidden[i].To > passed) continue;
                int lane = _forbidden[i].Lane;
                _forbidden.RemoveAt(i);
                if (!LaneStillForbidden(lane)) RestoreReceptor(lane);
            }
        }

        private bool LaneStillForbidden(int lane)
        {
            for (int i = 0; i < _forbidden.Count; i++)
                if (_forbidden[i].Lane == lane) return true;
            return false;
        }

        private void RestoreReceptor(int lane)
        {
            if (_receptorBaseColors == null || lane >= _receptorBaseColors.Length || _receptors[lane] == null) return;
            _receptors[lane].color = _receptorBaseColors[lane];
        }

        private void ClearForbiddenLanes()
        {
            for (int i = 0; i < _forbidden.Count; i++) RestoreReceptor(_forbidden[i].Lane);
            _forbidden.Clear();
        }

        public void SetReceptorPressed(int lane, bool pressed)
        {
            if (_receptors == null || lane < 0 || lane >= _receptors.Length) return;
            if (_receptors[lane] != null)
                _receptors[lane].sprite = pressed ? _receptorPressedSprite : _receptorIdleSprite;
        }

        private void SpawnUpcomingNotes(float currentBeat)
        {
            float spawnThreshold = currentBeat + SpawnAheadBeats;
            int noteCount = _useAssembledNotes ? (_assembledNotes?.Count ?? 0) : (_chart?.NoteCount ?? 0);

            while (_nextSpawnIndex < noteCount)
            {
                NoteData noteData = _useAssembledNotes ? _assembledNotes[_nextSpawnIndex] : _chart.Notes[_nextSpawnIndex];
                if (noteData.BeatPosition > spawnThreshold) break;

                _activeNotes.Add(CreateNote(noteData, _nextSpawnIndex, currentBeat));
                _nextSpawnIndex++;
            }
        }

        private NoteView CreateNote(NoteData noteData, int index, float currentBeat)
        {
            NoteView view = SpawnNoteView(noteData, index, currentBeat);
            if (_ghostFadeStart > 0f) view.SetGhost(_ghostMaterial);
            if (_forbidden.Count > 0 && IsForbidden(noteData, out Color tint)) view.MarkForbidden(tint);
            return view;
        }

        /// <summary>The beat of the first note still sounding at or after <paramref name="beat"/>, or float.MaxValue.</summary>
        public float NextNoteBeat(float beat)
        {
            int total = QueuedNoteCount;
            for (int i = 0; i < total; i++)
                if (NoteAt(i).EndBeatPosition >= beat) return NoteAt(i).BeatPosition;
            return float.MaxValue;
        }

        /// <summary>
        /// Add notes mid-song (Mic Snatch). Notes already inside the spawn distance appear at once.
        /// </summary>
        public void InjectNotes(IReadOnlyList<StampedNote> notes)
        {
            // An authored chart is read-only, so copy it into the editable list first.
            if (!_useAssembledNotes)
            {
                if (_chart == null) return;
                _assembledNotes = new List<NoteData>(_chart.Notes);
                _useAssembledNotes = true;
                _chart = null;
            }

            float currentBeat = _conductor.SongPositionInBeats;
            float spawnThreshold = currentBeat + SpawnAheadBeats;

            for (int i = 0; i < notes.Count; i++)
            {
                StampedNote s = notes[i];
                var data = new NoteData(s.Beat, s.Lane, s.IsTap ? NoteType.Tap : NoteType.Hold, s.HoldBeats);

                // Both lists stay sorted by beat: matching and spawning stop at the first later note.
                int index = 0;
                while (index < _assembledNotes.Count && _assembledNotes[index].BeatPosition <= data.BeatPosition) index++;
                _assembledNotes.Insert(index, data);
                if (data.BeatPosition > spawnThreshold) continue;

                _nextSpawnIndex++;
                int active = 0;
                while (active < _activeNotes.Count && _activeNotes[active].Data.BeatPosition <= data.BeatPosition) active++;
                _activeNotes.Insert(active, CreateNote(data, index, currentBeat));
            }
        }

        private void ScrollActiveNotes(float currentBeat)
        {
            // A tempo change alters the units per beat, so waiting hold bodies need resizing.
            float beatHeight = EffectiveBeatHeight;
            bool resizeHolds = !Mathf.Approximately(beatHeight, _lastBeatHeight);
            _lastBeatHeight = beatHeight;

            foreach (NoteView note in _activeNotes)
            {
                // A hit tap note is about to be despawned this same frame; don't bother
                // repositioning it, so it can't visibly slide past the receptor for a frame.
                if (note.IsHit && !note.IsBeingHeld) continue;

                if (note.IsBeingHeld)
                {
                    // Pin head at receptor, shrink tail toward it
                    int lane = Mathf.Clamp(note.Data.Lane, 0, _laneX.Length - 1);
                    note.transform.position = new Vector3(_laneX[lane], _receptorY, 0f);

                    float remaining = Mathf.Max(0f, note.Data.EndBeatPosition - currentBeat);
                    note.UpdateHoldBody(remaining, EffectiveBeatHeight);
                }
                else
                {
                    PositionNote(note, currentBeat);
                    if (resizeHolds && note.Data.Type == NoteType.Hold)
                        note.UpdateHoldBody(note.Data.HoldDuration, beatHeight);
                }
            }
        }

        private void DespawnPassedNotes(float currentBeat)
        {
            _pendingDespawn.Clear();
            _newlyMissed.Clear();

            // A note is a confirmed miss the instant its hit window closes, MissWindowBeats past its
            // beat. That is far sooner than the despawn distance, so the combo break and the damage
            // land right at the hit line instead of ~2 beats later when the note is recycled (the old
            // behaviour, which read as "misses register too late"). The note keeps scrolling and is
            // recycled later by the despawn pass; only its judgment is brought forward to the line.
            float missBeat = currentBeat - MissWindowBeats;
            float despawnBeat = currentBeat - _beatsDespawnBehind;

            // Pass 1: classify only, fire NO events. A miss event can synchronously end the battle
            // (fatal miss -> player death -> EndBattle -> ClearAllNotes), which mutates _activeNotes;
            // firing inside this foreach is what threw "collection was modified". Events fire in pass
            // 2, recycling in pass 3.
            foreach (NoteView note in _activeNotes)
            {
                // A held note is owned by HoldTracker; leave it untouched.
                if (note.IsBeingHeld) continue;

                // Miss the moment the window closes without a hit, judged off the HEAD beat for taps
                // and holds alike (a hold cannot be started once its head is past the window).
                if (!note.IsProcessed && note.Data.BeatPosition < missBeat)
                {
                    note.IsMissed = true;
                    // Letting a forbidden note pass is the right call, so it is not a miss.
                    if (!note.IsForbidden) _newlyMissed.Add(note);
                }

                // Recycle a hit note at once (so it pops at the receptor, not past it), and any note
                // once it has scrolled the full despawn distance past the line. Holds measure that
                // from their end beat so the tail clears the screen first.
                float despawnRef = note.Data.Type == NoteType.Hold
                    ? note.Data.EndBeatPosition
                    : note.Data.BeatPosition;

                if ((note.IsHit && !note.IsBeingHeld) || despawnRef < despawnBeat)
                    _pendingDespawn.Add(note);
            }

            // Pass 2: fire the misses that fell due this frame. Index loop with a Count recheck so a
            // fatal miss that runs ClearAllNotes mid-loop (emptying the list) stops cleanly. Never
            // foreach here.
            for (int i = 0; i < _newlyMissed.Count; i++)
                OnNoteMissedEvent?.Invoke(_newlyMissed[i]);

            // Pass 3: remove from the active list and return to the pool. If a fatal miss already
            // tore the battle down, ClearAllNotes did this and both lists are now empty, so this is a
            // no-op and nothing is recycled twice.
            for (int i = 0; i < _pendingDespawn.Count; i++)
            {
                _activeNotes.Remove(_pendingDespawn[i]);
                ReturnNoteView(_pendingDespawn[i]);
            }

            _pendingDespawn.Clear();
            _newlyMissed.Clear();
        }

        private void OnDestroy() => OnNoteMissedEvent = null;

        /// <summary>
        /// Flip note travel direction live. Re-places every active note (and re-orients hold
        /// bodies) so switching upscroll/downscroll mid-song is seamless.
        /// </summary>
        public override void ApplyScrollDirection()
        {
            base.ApplyScrollDirection();
            if (_conductor == null) return;
            float currentBeat = _conductor.SongPositionInBeats;

            foreach (NoteView note in _activeNotes)
            {
                note.ReorientHold(_appliedDownscroll);
                if (note.IsHit && !note.IsBeingHeld) continue;

                if (note.IsBeingHeld)
                {
                    int lane = Mathf.Clamp(note.Data.Lane, 0, _laneX.Length - 1);
                    note.transform.position = new Vector3(_laneX[lane], _receptorY, 0f);
                    note.UpdateHoldBody(Mathf.Max(0f, note.Data.EndBeatPosition - currentBeat), EffectiveBeatHeight);
                }
                else
                {
                    PositionNote(note, currentBeat);
                    if (note.Data.Type == NoteType.Hold)
                        note.UpdateHoldBody(note.Data.HoldDuration, EffectiveBeatHeight);
                }
            }
        }
    }
}
