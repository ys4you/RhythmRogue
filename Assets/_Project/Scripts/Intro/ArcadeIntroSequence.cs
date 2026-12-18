using RhythmRogue.Core;
using RhythmRogue.Core.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RhythmRogue.Intro
{
    /// <summary>
    /// Runs the sound and the scene change of the arcade intro. The title theme plays from the player's
    /// cabinet as 3D sound: quiet and muffled across the hall, louder and clearer up close, then flat and
    /// at full volume once the camera dives into the screen. The main menu loads in the background and
    /// takes over at the cut, so the music keeps playing without a restart. Space or Enter skips to the menu.
    /// </summary>
    public class ArcadeIntroSequence : MonoBehaviour
    {
        [SerializeField] private ArcadeIntroCamera introCamera;
        [Tooltip("Where the music comes from: the player's cabinet screen.")]
        [SerializeField] private Transform musicSource;
        [Tooltip("Off keeps you in the intro after the push-in, for testing the camera.")]
        [SerializeField] private bool loadMainMenu = true;

        [Header("Sound")]
        [Tooltip("Metres from the cabinet inside which the music plays at full volume. Further away it gets quieter.")]
        [SerializeField] private float fullVolumeDistance = 0.7f;
        [Tooltip("Metres from the cabinet at which the music sounds most muffled.")]
        [SerializeField] private float muffleDistance = 7f;
        [SerializeField] private float muffledCutoff = 1200f;
        [SerializeField] private float clearCutoff = 22000f;

        private AsyncOperation menuLoad;
        private bool finished;

        /// <summary>Sets the camera to follow and the cabinet the music comes from. Used by the blockout builder.</summary>
        public void Configure(ArcadeIntroCamera camera, Transform source)
        {
            introCamera = camera;
            musicSource = source;
        }

        private void Start()
        {
            MusicManager.Instance.Play(MusicTrack.MainMenu);
            if (!loadMainMenu) return;
            menuLoad = SceneManager.LoadSceneAsync(SceneTransitionManager.MAIN_MENU_SCENE);
            menuLoad.allowSceneActivation = false;
        }

        private void Update()
        {
            if (finished) return;
            if (loadMainMenu && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            {
                EnterMenu();
                return;
            }

            float push = introCamera.PushProgress;
            float distance = Vector3.Distance(introCamera.transform.position, musicSource.position);
            float closeness = 1f - Mathf.Clamp01(distance / muffleDistance);
            float clarity = Mathf.Max(closeness * closeness, push);
            MusicManager.Instance.PlaceInWorld(musicSource.position, fullVolumeDistance, 1f - push, Mathf.Lerp(muffledCutoff, clearCutoff, clarity));

            if (introCamera.IsFinished)
            {
                if (loadMainMenu) EnterMenu();
                else MusicManager.Instance.ReturnToScreen();
            }
        }

        private void EnterMenu()
        {
            finished = true;
            MusicManager.Instance.ReturnToScreen();
            menuLoad.allowSceneActivation = true;
        }

        private void OnDestroy()
        {
            // Find instead of Instance: when play mode stops, Instance would warn or create a new manager.
            MusicManager music = FindFirstObjectByType<MusicManager>();
            if (music != null) music.ReturnToScreen();
        }
    }
}
