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

// Traverses the authored routes using the original controllers and real input, without teleporting.
public class Level01Walkthrough : MonoBehaviour
{
    Level01Session session;
    Keyboard keyboard;
    bool priorBackground;
    int priorFrameRate,priorVSync;
    string currentStep;
    Vector3 lastPrince,lastFox;
    float invisibleSince=-1;
    readonly List<string> results = new List<string>();
    const string Report = "/private/tmp/lp-level01-walkthrough.txt";
    PlayerController P => session.Prince;
    PlayerController F => session.Fox;
    float Feet(PlayerController actor) => actor.GetComponent<Collider2D>().bounds.min.y;
    void Save(string value) { results.Add(value); File.WriteAllLines(Report, results); }
    void Keys(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));InputSystem.Update(); }
    Key Direction(PlayerController actor, float x) => actor == P ? (x > actor.transform.position.x ? Key.D : Key.A) : (x > actor.transform.position.x ? Key.RightArrow : Key.LeftArrow);
    Key JumpKey(PlayerController actor) => actor == P ? Key.W : Key.UpArrow;
    void Require(bool ok, string message)
    {
        if (ok) return;
        Save("FAIL " + message + " P=" + P.transform.position + " F=" + F.transform.position);
        foreach(var actor in new[]{P,F})
            foreach(var hit in Physics2D.OverlapBoxAll(actor.GetComponent<Collider2D>().bounds.center,actor.GetComponent<Collider2D>().bounds.size+Vector3.one*.5f,0))
                if(!hit.isTrigger && hit.GetComponentInParent<PlayerController>()==null) Save("CONTACT "+actor.name+" / "+hit.name+" "+hit.bounds);
        Keys();
        UnityEditor.EditorApplication.isPlaying = false;
        throw new InvalidOperationException(message);
    }
    IEnumerator Walk(PlayerController actor, float x)
    {
        currentStep=(actor==P?"Prince":"Fox")+" walking to "+x;
        float timeout = Time.time + Mathf.Abs(x-actor.transform.position.x)/4f + 3f;
        while (!session.Ending && actor!=null && Mathf.Abs(actor.transform.position.x-x) > .18f && Time.time < timeout)
        {
            Keys(Direction(actor,x));
            yield return null;
        }
        Keys();
        Require(session.Ending || Mathf.Abs(actor.transform.position.x-x)<.45f,"Walking to "+x);
        yield return new WaitForSeconds(.12f);
    }
    IEnumerator Jump(PlayerController actor, float x, float top, int jumps = 1)
    {
        currentStep=(actor==P?"Prince":"Fox")+" jumping to "+x+", "+top;
        yield return new WaitForSeconds(.15f);
        float began=Time.time, next=began;
        bool riseFirst=jumps>1 && top-Feet(actor)>2.4f;
        int presses=0;
        bool released=true, rose=false;
        while (Time.time-began<5f)
        {
            var keys=new List<Key>();
            if ((!riseFirst || Feet(actor)>top-.4f) && Mathf.Abs(actor.transform.position.x-x)>.18f) keys.Add(Direction(actor,x));
            if (presses<jumps && Time.time>=next && released)
            { keys.Add(JumpKey(actor));presses++;next=Time.time+.55f;released=false; }
            else released=true;
            Keys(keys.ToArray());
            if(Feet(actor)>top+.10f) rose=true;
            if(Time.time-began>.3f && rose && Mathf.Abs(Feet(actor)-top)<.12f && Mathf.Abs(actor.GetComponent<Rigidbody2D>().linearVelocity.y)<.2f && Mathf.Abs(actor.transform.position.x-x)<.45f) break;
            yield return null;
        }
        Keys();
        Require(Mathf.Abs(Feet(actor)-top)<.35f && Mathf.Abs(actor.transform.position.x-x)<.5f,"Jump landing "+x+", "+top);
        yield return new WaitForSeconds(.1f);
    }
    IEnumerator Climb(PlayerController actor,float start,float from,float to)
    {
        for(int i=0;i<4;i++) yield return Jump(actor,start+(i+.5f)*3,from+(to-from)*(i+1)/4);
        yield return Walk(actor,start+12.3f);
    }
    IEnumerator Lever(float x)
    {
        yield return Walk(P,x);
        Keys(Key.E);yield return new WaitForSeconds(.1f);Keys();yield return new WaitForSeconds(.9f);
    }
    IEnumerator Plate(PlayerController actor,RolePressurePlate plate,int jumps=1)
    {
        float top=(plate.standSurface!=null?plate.standSurface:plate.tread.GetComponent<Collider2D>()).bounds.max.y;
        yield return Jump(actor,plate.transform.position.x,top,jumps);
        yield return new WaitForSeconds(.2f);
        Require(plate.Active,"Standing on "+plate.name);
    }
    IEnumerator Pull(PullRope rope)
    {
        yield return Walk(F,rope.end.position.x);
        Keys(Key.K);yield return new WaitForSeconds(.8f);Keys();yield return new WaitForSeconds(1.5f);
        Require(rope.Broken && rope.stone.bodyType==RigidbodyType2D.Kinematic,"Pulling "+rope.name);
    }
    IEnumerator Ride(PlayerController actor,float top)
    {
        float until=Time.time+6;
        while(Feet(actor)<top-.15f && Time.time<until) yield return null;
        Require(Feet(actor)>top-.25f,"Lift arrival at "+top);
        yield return new WaitForSeconds(.2f);
    }
    IEnumerator Glide(float x)
    {
        currentStep="Prince holding W to glide to "+x;
        float until=Time.time+8;
        while(P.transform.position.x<x-.18f && Time.time<until)
        {
            Keys(Key.D,Key.W);
            yield return null;
        }
        Keys();
        Require(Mathf.Abs(P.transform.position.x-x)<.45f,"Held-W glide landing "+x);
        yield return new WaitForSeconds(.5f);
    }
    IEnumerator Checkpoint(int index)
    {
        float x=session.checkpoints[index].x;
        yield return Walk(P,x-1);yield return Walk(F,x+1);yield return new WaitForSeconds(.6f);
        Require(session.Checkpoint==index,"Reaching CP"+index);
        Save("PASS Walked to CP"+index+" without teleporting; failures="+session.Failures);
        ScreenCapture.CaptureScreenshot("/private/tmp/lp-v2-cp-"+index+".png");
    }
    void OnDisable() { Application.runInBackground=priorBackground;Application.targetFrameRate=priorFrameRate;QualitySettings.vSyncCount=priorVSync;Time.timeScale=1; if(keyboard!=null && keyboard.added)InputSystem.RemoveDevice(keyboard); }
    void Update()
    {
        if(session==null) return;
        if(session.Failures>0)
        {
            Save("FAIL Fall during "+currentStep+" P="+lastPrince+" F="+lastFox);
            UnityEditor.EditorApplication.isPlaying=false;return;
        }
        if(P!=null && F!=null)
        {
            bool outside=false;
            foreach(var actor in new[]{P,F})
            {
                var bounds=actor.GetComponent<Collider2D>().bounds;
                var low=Camera.main.WorldToViewportPoint(bounds.min);var high=Camera.main.WorldToViewportPoint(bounds.max);
                outside|=low.x<-.01f || high.x>1.01f || low.y<-.01f || high.y>1.01f;
            }
            if(!outside)invisibleSince=-1;
            else if(invisibleSince<0)invisibleSince=Time.time;
            else Require(Time.time-invisibleSince<.8f,"Shared camera keeps both travellers visible during "+currentStep);
        }
        if(P!=null)lastPrince=P.transform.position;
        if(F!=null)lastFox=F.transform.position;
    }
    IEnumerator Start()
    {
        priorBackground=Application.runInBackground;priorFrameRate=Application.targetFrameRate;priorVSync=QualitySettings.vSyncCount;Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=60;Time.timeScale=1;session=FindFirstObjectByType<Level01Session>();keyboard=InputSystem.AddDevice<Keyboard>();
        if(session==null){Save("FAIL Level01 is not the active scene");UnityEditor.EditorApplication.isPlaying=false;yield break;}
        session.ResetPlayersForTesting();session.Join(true,keyboard,"Keyboard");session.Join(false,keyboard,"Arrows");
        yield return new WaitForSeconds(.5f);Save("START Little Prince / Level01 continuous route");
        yield return Walk(P,17.6f);yield return Jump(P,27,0);yield return Walk(F,17.6f);yield return Jump(F,25,0);
        yield return Walk(P,54);yield return Walk(F,54);
        yield return Plate(F,session.segments[0].GetComponentInChildren<RolePressurePlate>());
        yield return Jump(P,59,-3);yield return Lever(68);yield return Walk(F,70);
        yield return Climb(P,72,-3,0);yield return Climb(F,72,-3,0);yield return Checkpoint(1);
        yield return Walk(F,102);yield return Jump(F,106,1.5f);
        yield return PlateFromJump();
        yield return Walk(P,138);yield return Lever(138);
        yield return Walk(F,140);yield return Climb(P,141,-3,0);yield return Climb(F,141,-3,0);yield return Checkpoint(2);
        yield return Walk(P,191);yield return Climb(P,194,0,5);yield return Walk(P,211);
        yield return Walk(F,201);yield return Glide(241);yield return Lever(241);
        yield return Walk(F,244);yield return Climb(F,245,-4,1);yield return Jump(P,247,-2.75f);yield return Climb(P,245,-4,1);yield return Checkpoint(3);yield return Walk(P,274);yield return Walk(F,277);
        yield return Lever(274);yield return Walk(F,299);yield return Walk(P,297);
        yield return Pull(session.segments[3].GetComponentInChildren<PullRope>());
        yield return Walk(P,344);yield return Walk(F,344);yield return Checkpoint(4);
        yield return Walk(F,374);yield return Walk(P,360);yield return Plate(P,session.segments[4].GetComponentsInChildren<RolePressurePlate>().Single(a=>a.role==CharacterRole.Prince));
        yield return Ride(F,6.2f);yield return Walk(F,381);
        yield return Walk(P,370);yield return new WaitForSeconds(2);yield return Walk(P,374);yield return Jump(P,379,0);yield return Walk(P,398);
        yield return Plate(F,session.segments[4].GetComponentsInChildren<RolePressurePlate>().Single(a=>a.role==CharacterRole.Fox));
        yield return Ride(P,6.2f);yield return Walk(P,399);yield return Jump(P,405,6.2f);yield return Lever(410);yield return Walk(F,414);
        // Final jump across the gap onto the rose's planet, then talk with her.
        var planet=FindFirstObjectByType<PlanetApproach>();
        float Surface(float x)=>planet.landedCenter.y+Mathf.Sqrt(planet.landedRadius*planet.landedRadius-Mathf.Pow(x-planet.landedCenter.x,2));
        float rose=session.storyFocus.position.x;
        // The gap now has stepping stones that rise once the planet lands; hop across them like a player would.
        var stones=FindObjectsByType<RisingStone>(FindObjectsSortMode.None).Select(s=>s.GetComponent<Collider2D>()).OrderBy(c=>c.transform.position.x).ToArray();
        yield return Walk(P,434.3f);
        float landBy=Time.time+8;while(Vector2.Distance(planet.transform.position,planet.landedCenter)>=.05f && Time.time<landBy) yield return null;
        yield return new WaitForSeconds(1.5f);
        foreach(var stone in stones) yield return Jump(P,stone.bounds.center.x,stone.bounds.max.y);
        yield return Jump(P,rose-1.6f,Surface(rose-1.6f));
        yield return Walk(F,434.3f);
        foreach(var stone in stones) yield return Jump(F,stone.bounds.center.x,stone.bounds.max.y);
        yield return Jump(F,rose+1.6f,Surface(rose+1.6f),2);
        Require(Vector2.Distance(planet.transform.position,planet.landedCenter)<.05f,"Planet has landed under the travellers");
        float meetBy=Time.time+3;while(!session.Meeting && Time.time<meetBy) yield return null;
        Require(session.Meeting,"Rose conversation starts once both travellers reach her");
        Save("PASS Both travellers jumped onto the rose's planet and met her");
        for(int i=0;i<60 && !session.Ending;i++){Keys(i%2==0?Key.E:Key.J);yield return null;Keys();yield return new WaitForSeconds(.2f);}
        Require(session.encounter.Finished,"Either traveller's Interact key reads through the rose conversation");
        yield return new WaitForSeconds(.8f);
        Require(session.Ending,"Story ending after continuous traversal");
        Save("PASS Shared camera keeps both travellers visible on the cooperative route");
        Save("RESULT PASS Continuous traversal to the story exit; failures="+session.Failures);
        Keys();UnityEditor.EditorApplication.isPlaying=false;
    }
    IEnumerator PlateFromJump()
    {
        var plate=session.segments[1].GetComponentInChildren<RolePressurePlate>();
        yield return Walk(F,108.4f);
        yield return Jump(F,plate.transform.position.x,(plate.standSurface!=null?plate.standSurface:plate.tread.GetComponent<Collider2D>()).bounds.max.y,2);
        yield return new WaitForSeconds(.3f);Require(plate.Active,"Fox double jump high plate");
    }
}
#endif
