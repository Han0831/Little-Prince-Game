#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using LittlePrince.Level01;
using LittlePrince.Level02;

// Plays the desert journey with the real controllers and keyboard input, without teleporting,
// and writes what happened at each mechanism to a report.
public class Level02Walkthrough : MonoBehaviour
{
    Level01Session session;
    Keyboard keyboard;
    bool priorBackground;
    int priorFrameRate, priorVSync;
    InputSettings.EditorInputBehaviorInPlayMode priorEditorInput;
    InputSettings.BackgroundBehavior priorBackgroundInput;
    string currentStep;
    Vector3 lastPrince, lastFox;
    float invisibleSince = -1;
    readonly List<string> results = new List<string>();
    readonly HashSet<Key> held = new HashSet<Key>();
    public const string Report = "/private/tmp/lp-level02-walkthrough.txt";
    PlayerController P => session.Prince;
    PlayerController F => session.Fox;
    float Feet(PlayerController actor) => actor.GetComponent<Collider2D>().bounds.min.y;
    void Save(string value) { results.Add(value); File.WriteAllLines(Report, results); }
    void Note(string value) => Save("NOTE " + value);
    // Keys held for the whole of a step (an Interact held by the partner) are merged into every frame.
    void Keys(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.Concat(held).Distinct().ToArray())); InputSystem.Update(); }
    Key Direction(PlayerController actor, float x) => actor == P ? (x > actor.transform.position.x ? Key.D : Key.A) : (x > actor.transform.position.x ? Key.RightArrow : Key.LeftArrow);
    Key JumpKey(PlayerController actor) => actor == P ? Key.W : Key.UpArrow;
    Key InteractKey(PlayerController actor) => actor == P ? Key.E : Key.J;
    string Name(PlayerController actor) => actor == P ? "Prince" : "Fox";
    void Require(bool ok, string message)
    {
        if (ok) return;
        Save("FAIL " + message + " P=" + P.transform.position + " F=" + F.transform.position);
        foreach (var actor in new[] { P, F })
            foreach (var hit in Physics2D.OverlapBoxAll(actor.GetComponent<Collider2D>().bounds.center, actor.GetComponent<Collider2D>().bounds.size + Vector3.one * .5f, 0))
                if (!hit.isTrigger && hit.GetComponentInParent<PlayerController>() == null) Save("CONTACT " + actor.name + " / " + hit.name + " " + hit.bounds);
        held.Clear(); Keys();
        UnityEditor.EditorApplication.isPlaying = false;
        throw new InvalidOperationException(message);
    }
    IEnumerator Walk(PlayerController actor, float x, bool require = true)
    {
        currentStep = Name(actor) + " walking to " + x;
        float timeout = Time.time + Mathf.Abs(x - actor.transform.position.x) / 3f + 3f;
        while (!session.Ending && Mathf.Abs(actor.transform.position.x - x) > .18f && Time.time < timeout)
        {
            Keys(Direction(actor, x));
            yield return null;
        }
        Keys();
        if (require) Require(session.Ending || Mathf.Abs(actor.transform.position.x - x) < .45f, currentStep);
        yield return new WaitForSeconds(.12f);
    }
    IEnumerator Jump(PlayerController actor, float x, float top, int jumps = 1, float jumpSpacing = .55f)
    {
        currentStep = Name(actor) + " jumping to " + x + ", " + top;
        yield return new WaitForSeconds(.15f);
        float began = Time.time, next = began;
        bool riseFirst = jumps > 1 && top - Feet(actor) > 2.4f;
        int presses = 0;
        bool released = true, rose = false;
        while (Time.time - began < 5f)
        {
            var keys = new List<Key>();
            if ((!riseFirst || Feet(actor) > top - .4f) && Mathf.Abs(actor.transform.position.x - x) > .18f) keys.Add(Direction(actor, x));
            if (presses < jumps && Time.time >= next && released)
            { keys.Add(JumpKey(actor)); presses++; next = Time.time + jumpSpacing; released = false; }
            else released = true;
            Keys(keys.ToArray());
            if (Feet(actor) > top + .10f) rose = true;
            if (Time.time - began > .3f && rose && Mathf.Abs(Feet(actor) - top) < .12f && Mathf.Abs(actor.GetComponent<Rigidbody2D>().linearVelocity.y) < .2f && Mathf.Abs(actor.transform.position.x - x) < .45f) break;
            yield return null;
        }
        Keys();
        Require(Mathf.Abs(Feet(actor) - top) < .35f && Mathf.Abs(actor.transform.position.x - x) < .5f, "Jump landing " + x + ", " + top);
        yield return new WaitForSeconds(.1f);
    }
    Bounds Terrain(int segment, string name) =>
        session.segments[segment].transform.Find("Terrain · " + name).GetComponent<Collider2D>().bounds;
    void Shot(string name) => ScreenCapture.CaptureScreenshot("/private/tmp/lp-level02-" + name + ".png");
    // The Prince jumps and keeps holding jump so he glides down onto a distant, higher landing.
    IEnumerator Glide(PlayerController actor, float x, float top)
    {
        currentStep = Name(actor) + " gliding to " + x + ", " + top;
        yield return new WaitForSeconds(.15f);
        float began = Time.time; bool rose = false;
        while (Time.time - began < 6f)
        {
            var keys = new List<Key> { JumpKey(actor) };
            if (Mathf.Abs(actor.transform.position.x - x) > .18f) keys.Add(Direction(actor, x));
            Keys(keys.ToArray());
            if (Feet(actor) > top + .1f) rose = true;
            if (rose && Mathf.Abs(Feet(actor) - top) < .12f && Mathf.Abs(actor.GetComponent<Rigidbody2D>().linearVelocity.y) < .2f && Mathf.Abs(actor.transform.position.x - x) < .45f) break;
            yield return null;
        }
        Keys();
        Require(Mathf.Abs(Feet(actor) - top) < .35f && Mathf.Abs(actor.transform.position.x - x) < .5f, "Glide landing " + x + ", " + top);
        yield return new WaitForSeconds(.1f);
    }
    IEnumerator Press(PlayerController actor)
    {
        // Queue the press for the frame's own input update, so WasPressedThisFrame sees it in Update.
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(InteractKey(actor)));
        yield return null; yield return new WaitForSeconds(.1f); Keys(); yield return new WaitForSeconds(.6f);
    }
    IEnumerator Checkpoint(int index)
    {
        float x = session.checkpoints[index].x;
        yield return Walk(P, x - 1); yield return Walk(F, x + 1); yield return new WaitForSeconds(.6f);
        Require(session.Checkpoint == index, "Reaching CP" + index);
        Save("PASS Reached CP" + index + " without teleporting; failures=" + session.Failures);
        ScreenCapture.CaptureScreenshot("/private/tmp/lp-level02-cp-" + index + ".png");
    }
    void OnDisable() { InputSystem.settings.editorInputBehaviorInPlayMode = priorEditorInput; InputSystem.settings.backgroundBehavior = priorBackgroundInput; Application.runInBackground = priorBackground; Application.targetFrameRate = priorFrameRate; QualitySettings.vSyncCount = priorVSync; Time.timeScale = 1; if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard); }
    void Update()
    {
        if (session == null || P == null || F == null) return;
        if (session.Failures > 0)
        {
            Save("FAIL Returned to checkpoint during " + currentStep + " P=" + lastPrince + " F=" + lastFox);
            UnityEditor.EditorApplication.isPlaying = false; return;
        }
        bool outside = false;
        foreach (var actor in new[] { P, F })
        {
            var bounds = actor.GetComponent<Collider2D>().bounds;
            var low = Camera.main.WorldToViewportPoint(bounds.min); var high = Camera.main.WorldToViewportPoint(bounds.max);
            outside |= low.x < -.01f || high.x > 1.01f || low.y < -.01f || high.y > 1.01f;
        }
        if (!outside) invisibleSince = -1;
        else if (invisibleSince < 0) invisibleSince = Time.time;
        else Require(Time.time - invisibleSince < .8f, "Shared camera keeps both travellers visible during " + currentStep);
        lastPrince = P.transform.position; lastFox = F.transform.position;
    }
    IEnumerator Start()
    {
        priorBackground = Application.runInBackground; priorFrameRate = Application.targetFrameRate; priorVSync = QualitySettings.vSyncCount;
        // The simulated keyboard must reach the game even when the Game view is not focused.
        priorEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        priorBackgroundInput = InputSystem.settings.backgroundBehavior; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Application.runInBackground = true; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; Time.timeScale = 1;
        session = FindFirstObjectByType<Level01Session>(); keyboard = InputSystem.AddDevice<Keyboard>();
        if (session == null) { Save("FAIL Level02 is not the active scene"); UnityEditor.EditorApplication.isPlaying = false; yield break; }
        session.ResetPlayersForTesting(); session.Join(true, keyboard, "Keyboard"); session.Join(false, keyboard, "Arrows");
        yield return new WaitForSeconds(.5f); Save("START Little Prince / Level02 desert journey");
        Require(session.Checkpoint == 0, "Starts at the first checkpoint (saved progress was " + session.Checkpoint + ")");

        // 1 · Dune: Fox climbs onto the Prince's head and up to the paw plate; the ramp lets the Prince up.
        var dune = session.segments[0].GetComponent<DesertDuneAssist>();
        var duneTop = dune.plate.transform.position.y;
        yield return Walk(P, 25.5f); yield return Walk(F, 21.5f);
        float head = P.GetComponent<Collider2D>().bounds.max.y;
        yield return Jump(F, 25.5f, head);
        yield return Jump(F, dune.plate.transform.position.x, duneTop, 2);
        yield return new WaitForSeconds(.3f);
        Require(dune.plate.Active, "Fox holds the dune paw plate");
        Require(dune.ramp.activeInHierarchy, "Ramp unfolds while the plate is held");
        yield return Walk(P, 8.6f); yield return Walk(P, dune.transform.position.x + dune.latchX + .4f);
        Require(Feet(P) > duneTop - .3f, "Prince walked up the ramp onto the dune");
        yield return new WaitForSeconds(.3f);
        Require(!dune.barrier.activeInHierarchy, "Dune barrier lifts once the Prince is up");
        Save("PASS Dune: Fox on plate, Prince up the ramp");
        yield return Checkpoint(1);

        // 2 · Both push the sandstone block into the quicksand, then cross on it.
        var stone = session.segments[1].GetComponent<DesertCooperativeStone>();
        float stoneLeft = stone.stone.GetComponent<Collider2D>().bounds.min.x;
        yield return Walk(F, stoneLeft - 2.2f); yield return Walk(P, stoneLeft - 1);
        currentStep = "Both pushing the sandstone block";
        float pushBy = Time.time + 12, pushStart = Time.time;
        float startX = stone.stone.position.x, edge = stone.transform.position.x + stone.pitLeft;
        // Stop pushing once the block reaches the pit's edge, as a player watching it sink would.
        while (stone.stone.position.x < edge - .02f && Time.time < pushBy) { Keys(Key.D, Key.RightArrow); yield return null; }
        Keys();
        while (!stone.Complete && Time.time < pushBy) yield return null;
        Require(stone.Complete, "Sandstone block settles in the quicksand");
        Note("Pushing the block took " + (Time.time - pushStart).ToString("F1") + "s");
        var block = stone.stone.GetComponent<Collider2D>().bounds;
        Require(Mathf.Abs(block.min.x - (stone.transform.position.x + 27)) < .05f, "Block sank flush against the pit's near wall");
        Require(P.transform.position.x < block.min.x && F.transform.position.x < block.min.x && Feet(P) > -.1f && Feet(F) > -.1f, "Pushers stay on the near bank as the block sinks");
        var ledge = session.segments[1].GetComponentsInChildren<BoxCollider2D>().Where(b => b.name == "Sandstone ground").OrderBy(b => b.bounds.min.x).Last().bounds;
        foreach (var actor in new[] { P, F })
        {
            yield return Jump(actor, block.center.x, block.max.y);
            yield return Walk(actor, block.max.x - .2f);
        }
        yield return Glide(P, ledge.min.x + 1.5f, ledge.max.y);
        yield return Jump(F, ledge.min.x + 2.5f, ledge.max.y, 2, .78f);
        Shot("stone");
        Save("PASS Stone: block sank at the wall; Prince glided and Fox double-jumped to the far bank");
        yield return Checkpoint(2);

        // 3 · Prince digs the ground-level plate, Fox holds it; Prince climbs to the far-side lever.
        var buried = session.segments[2].GetComponent<DesertBuriedPlate>();
        var lever = session.segments[2].GetComponentInChildren<PrinceLever>();
        var leverStep = Terrain(2, "lever step"); var leverLedge = Terrain(2, "lever ledge");
        float plateX = buried.plate.transform.position.x;
        yield return Walk(P, plateX - 1.6f);
        yield return Press(P); yield return new WaitForSeconds(.4f);
        Require(buried.Uncovered, "Prince digs the paw plate out at ground level");
        yield return Walk(P, plateX + 3.2f);
        yield return Walk(F, plateX + .3f);
        yield return new WaitForSeconds(.4f);
        Require(buried.plate.Active, "Fox stands on the uncovered plate");
        yield return new WaitForSeconds(1);
        yield return Walk(P, leverStep.min.x - 1.5f);
        yield return Jump(P, leverStep.center.x, leverStep.max.y); yield return Jump(P, lever.transform.position.x, leverLedge.max.y);
        yield return Press(P);
        Shot("gate");
        yield return Walk(F, leverStep.min.x - 1.5f);
        yield return Jump(F, leverStep.center.x, leverStep.max.y); yield return Jump(F, leverLedge.max.x - .8f, leverLedge.max.y);
        Save("PASS Buried gate: dug on the ground, held the plate, and pulled the far-side lever");
        yield return Checkpoint(3);

        // 4 · Fox holds the windmill; the Prince crosses the short bridge, climbs the pillar and glides to the far bank.
        var wind = session.segments[3].GetComponent<DesertWindBridge>();
        float mill = wind.transform.position.x + wind.millX;
        var pillar = Terrain(3, "storm pillar");
        var bank = session.segments[3].GetComponentsInChildren<BoxCollider2D>().Where(b => b.name == "Sandstone ground").OrderBy(b => b.bounds.min.x).Last().bounds;
        yield return Walk(F, mill); yield return Walk(P, mill - 3);
        held.Add(Key.J); Keys();
        float clearBy = Time.time + 6, clearStart = Time.time;
        while (!wind.storm.Cleared && Time.time < clearBy) { Keys(); yield return null; }
        Require(wind.storm.Cleared, "Holding J at the windmill clears the sandstorm");
        Note("Storm cleared after " + (Time.time - clearStart).ToString("F1") + "s of holding");
        yield return Walk(P, pillar.min.x - 1.2f);
        Require(Feet(P) > -.4f, "Prince walked along the cloth bridge");
        yield return Jump(P, pillar.center.x, pillar.max.y); yield return Walk(P, pillar.max.x - .5f);
        yield return Glide(P, bank.min.x + 1.5f, bank.max.y);
        Shot("wind");
        held.Clear(); Keys(); yield return new WaitForSeconds(.5f);
        Require(wind.Latched, "Bridge stays once the Prince reaches the far bank");
        yield return Walk(F, pillar.min.x - 1.2f);
        yield return Jump(F, pillar.center.x, pillar.max.y); yield return Walk(F, pillar.max.x - .5f);
        yield return Jump(F, bank.min.x + 3.2f, bank.max.y, 2);
        Save("PASS Windmill: storm held back; bridge, rooted pillar, glide and double jump to the flat far bank");
        yield return Checkpoint(4);

        // 5 · Fox double-jumps onto the ledge with its sundial; both hold together to release the pyramid entrance.
        var sun = session.segments[4].GetComponent<DesertSundial>();
        var dialRock = Terrain(4, "fox dial ledge");
        yield return Walk(P, sun.transform.position.x + sun.princeX);
        yield return Walk(F, dialRock.min.x - 1.5f);
        yield return Jump(F, sun.transform.position.x + sun.foxX, dialRock.max.y, 2);
        Shot("sundials");
        held.Add(Key.E); held.Add(Key.J); Keys();
        float chargeBy = Time.time + 4;
        while (!sun.Complete && Time.time < chargeBy) { Keys(); yield return null; }
        held.Clear(); Keys();
        Require(sun.Complete, "Both sundials charge together");
        yield return new WaitForSeconds(1.2f);
        float exit = session.storyFocus.position.x;
        yield return Walk(F, exit + .15f, false); yield return Walk(P, exit - .15f, false);
        float endBy = Time.time + 6;
        while (!session.Ending && Time.time < endBy)
        {
            if (session.Meeting) { Keys(Key.E); yield return null; Keys(); yield return new WaitForSeconds(.2f); }
            else yield return null;
        }
        Require(session.Ending, "Story ending once both reach the pyramid");
        Save("PASS Sundials: both entered behind the pyramid near wall");
        Save("RESULT PASS Desert journey traversed; failures=" + session.Failures);
        Keys(); UnityEditor.EditorApplication.isPlaying = false;
    }
}
#endif
