using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Playables;
using LittlePrince.UI;

namespace LittlePrince.Level01
{
    public class Level01Session : MonoBehaviour
    {
        public GameObject princePrefab, foxPrefab;
        public GameObject[] segmentPrefabs, segments;
        public Vector2[] checkpoints;
        public int[] checkpointSegments;
        public LevelHUD hud;
        public LevelUIConfig ui;
        public Transform storyFocus;
        public PlayableDirector endingAnimation;
        public string nextScene;
        public RoseEncounter encounter;
        [Tooltip("How close (x) both travellers must stand to the story focus to meet the rose.")]
        public float meetingRadius = 4.5f;
        public PlayerController Prince { get; private set; }
        public PlayerController Fox { get; private set; }
        public int Checkpoint { get; private set; }
        public bool Ending { get; private set; }
        public bool Resetting { get; private set; }
        public int Failures { get; private set; }
        public bool Meeting => encounter != null && encounter.Active;
        InputDevice princeDevice, foxDevice;
        string princeScheme, foxScheme;
        int currentHint;
        int princeArrived, foxArrived;
        bool startupComplete;
        public bool autoStart = true;
        public bool showControlsIntro = true;

        void Update()
        {
            if (!startupComplete)
            {
                startupComplete = true;
                hud.pause.Regroup = ReturnToCheckpoint;
                hud.pause.CanPause = () => Prince != null && Fox != null && !Ending && !Resetting && !Meeting;
                if (autoStart) StartPlayers();
            }
            if (Prince == null || Fox == null || Ending || Resetting || Meeting || PauseController.IsGamePaused) return;
            var kb = Keyboard.current;
            if ((kb != null && kb.backspaceKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame) ||
                Prince.transform.position.y < -18 || Fox.transform.position.y < -18)
            {
                ReturnToCheckpoint();
                return;
            }
            princeArrived=FurthestArrival(Prince,princeArrived);
            foxArrived=FurthestArrival(Fox,foxArrived);
            int saved=Mathf.Min(princeArrived,foxArrived);
            if(saved>Checkpoint)
            {
                Checkpoint=saved;
                hud.SetCheckpoint(Checkpoint, checkpoints.Length);
                hud.Toast(ui.checkpointSaved);
            }
            for (int i = 0; i < segments.Length; i++)
                if (Prince.transform.position.x >= segments[i].transform.position.x) currentHint = i;
            hud.SetHint(ui.sectionHints[currentHint]);
            if (At(Prince, (Vector2)storyFocus.position, meetingRadius) && At(Fox, (Vector2)storyFocus.position, meetingRadius))
            {
                // Both travellers have reached the rose: talk with her first, then close the chapter.
                if (encounter != null && !encounter.Finished) encounter.Begin();
                else StartCoroutine(EndStory());
            }
        }
        // A checkpoint saves once both travellers have reached it; they need not be there at the same time.
        int FurthestArrival(PlayerController actor, int furthest)
        {
            for (int i = checkpoints.Length - 1; i > furthest; i--)
                if (At(actor, checkpoints[i], 3.6f)) return i;
            return furthest;
        }
        bool At(PlayerController actor, Vector2 point, float radius)
        {
            var body = actor.GetComponent<Rigidbody2D>();
            var collider = actor.GetComponent<Collider2D>();
            return Mathf.Abs(actor.transform.position.x - point.x) < radius &&
                Mathf.Abs(collider.bounds.min.y - point.y) < 1.2f && Mathf.Abs(body.linearVelocity.y) < 0.6f;
        }
        void StartPlayers()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                Join(true, keyboard, "Keyboard");
                Join(false, keyboard, "Arrows");
                return;
            }
            if (Gamepad.all.Count >= 2)
            {
                Join(true, Gamepad.all[0], "Gamepad");
                Join(false, Gamepad.all[1], "Gamepad");
            }
        }

        public void ResetPlayersForTesting()
        {
            foreach (var actor in new[] { Prince, Fox })
                if (actor != null) Destroy(actor.gameObject);
            Prince = null;
            Fox = null;
            princeDevice = null;
            foxDevice = null;
            princeArrived = foxArrived = Checkpoint;
            autoStart = false;
        }

        public void Join(bool prince, InputDevice device, string scheme)
        {
            if ((prince && Prince != null) || (!prince && Fox != null)) return;
            if (prince) { princeDevice = device; princeScheme = scheme; Prince = Spawn(true, device, scheme); }
            else { foxDevice = device; foxScheme = scheme; Fox = Spawn(false, device, scheme); }
            hud.BindTraveller(prince ? CharacterRole.Prince : CharacterRole.Fox, prince ? Prince : Fox);
            hud.SetCheckpoint(Checkpoint, checkpoints.Length);
            hud.SetHint(ui.sectionHints[0]);
            if (Prince == null || Fox == null) hud.Toast(ui.waiting, 5);
            else { hud.ClearToast(); if (showControlsIntro) hud.ShowControlsIntro(); }
        }
        PlayerController Spawn(bool prince, InputDevice device, string scheme)
        {
            var input = PlayerInput.Instantiate(prince ? princePrefab : foxPrefab,
                controlScheme: scheme, pairWithDevice: device);
            input.gameObject.name = prince ? "Prince" : "Fox";
            input.transform.SetParent(transform);
            input.transform.position = checkpoints[Checkpoint] + Vector2.right * (prince ? -1.3f : 1.3f) + Vector2.up * 3;
            Physics2D.SyncTransforms();
            var collider = input.GetComponent<Collider2D>();
            input.transform.position += Vector3.up * (checkpoints[Checkpoint].y - collider.bounds.min.y + 0.08f);
            input.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            return input.GetComponent<PlayerController>();
        }
        public void ReturnToCheckpoint()
        {
            if (Resetting || Ending) return;
            StartCoroutine(ResetSection());
        }
        IEnumerator ResetSection()
        {
            Resetting = true;
            princeArrived = foxArrived = Checkpoint;
            Failures++;
            foreach (var actor in new[] { Prince, Fox })
                if (actor != null) { actor.GetComponent<PlayerInput>().DeactivateInput(); actor.gameObject.SetActive(false); Destroy(actor.gameObject); }
            for (int i = checkpointSegments[Checkpoint]; i < segments.Length; i++)
            {
                var position = segments[i].transform.position;
                var parent = segments[i].transform.parent;
                segments[i].SetActive(false);
                Destroy(segments[i]);
                segments[i] = Instantiate(segmentPrefabs[i], position, Quaternion.identity, parent);
                segments[i].name = segmentPrefabs[i].name;
            }
            yield return null;
            Prince = Spawn(true, princeDevice, princeScheme);
            Fox = Spawn(false, foxDevice, foxScheme);
            hud.BindTraveller(CharacterRole.Prince, Prince);
            hud.BindTraveller(CharacterRole.Fox, Fox);
            hud.Toast(ui.returned);
            Resetting = false;
        }
        public void FinishMeeting()
        {
            if (!Ending) StartCoroutine(EndStory());
        }
        IEnumerator EndStory()
        {
            Ending = true;
            Prince.SetExternallyLocked(true);
            Fox.SetExternallyLocked(true);
            hud.SetGameplayVisible(false);
            hud.Toast(ui.ending, 6);
            yield return new WaitForSeconds(2f);
            if (endingAnimation != null && endingAnimation.playableAsset != null)
            {
                endingAnimation.Play();
                while (endingAnimation.state == PlayState.Playing) yield return null;
            }
            if (!string.IsNullOrEmpty(nextScene) && Application.CanStreamedLevelBeLoaded(nextScene))
            {
                yield return hud.FadeOut(1f);
                if (nextScene == "Level02") yield return StarJourney.Play();
                SceneManager.LoadScene(nextScene);
            }
            // Without a supplied next chapter, stay on the living story tableau.
        }
    }
}
