#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using LittlePrince.Level01;

public class Level01PlayChecks : MonoBehaviour
{
    Level01Session session;
    Keyboard keyboard;
    bool priorBackground;
    readonly List<string> results=new List<string>();
    bool failure;
    void OnEnable(){Application.logMessageReceived+=Log;}
    void OnDisable(){Application.runInBackground=priorBackground;Application.logMessageReceived-=Log;if(keyboard!=null && keyboard.added)InputSystem.RemoveDevice(keyboard);}
    void Log(string message,string stack,LogType type){if(type==LogType.Exception || type==LogType.Error){failure=true;results.Add("ERROR "+message);Write();}}
    void Check(bool condition,string label){results.Add((condition?"PASS ":"FAIL ")+label);failure|=!condition;Write();}
    void Write(){File.WriteAllLines("/private/tmp/lp-level01-playchecks.txt",results);}
    void Keys(params Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
    // A short press that cannot slip between frames: input is processed after FixedUpdate, so wait a frame for the press
    // to land and one physics step for the game to react, then release.
    IEnumerator Tap(params Key[] keys){Keys(keys);yield return null;yield return new WaitForFixedUpdate();Keys();}
    void Feet(PlayerController actor,float x,float y){var body=actor.GetComponent<Rigidbody2D>();body.position=new Vector2(x,y+3);body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();body.position+=Vector2.up*(y-actor.GetComponent<Collider2D>().bounds.min.y+.025f);Physics2D.SyncTransforms();}
    void Capture(float x,float y,float size,string path,bool actors)
    {
        var camera=Camera.main;
        if(actors){foreach(var actor in new[]{session.Prince,session.Fox})actor.GetComponent<Rigidbody2D>().interpolation=RigidbodyInterpolation2D.None;
        Feet(session.Prince,5,0);Feet(session.Fox,7,0);session.Prince.transform.position=session.Prince.GetComponent<Rigidbody2D>().position;session.Fox.transform.position=session.Fox.GetComponent<Rigidbody2D>().position;}
        camera.transform.position=new Vector3(x,y,-10);camera.orthographicSize=size;
        FindFirstObjectByType<PlanetBackdrop>().SendMessage("LateUpdate");
        var target=new RenderTexture(1280,720,24);camera.targetTexture=target;camera.Render();RenderTexture.active=target;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=null;Destroy(target);Destroy(image);
    }
    IEnumerator CheckJumpArc(PlayerController actor,Key key,string role)
    {
        Feet(actor,5,0);yield return new WaitForSeconds(.2f);
        var body=actor.GetComponent<Rigidbody2D>();
        float start=Time.fixedTime,baseY=body.position.y,peak=0,apex=0;
        Keys(key);
        while(body.linearVelocity.y<=0 && Time.fixedTime-start<.5f)yield return new WaitForFixedUpdate();
        start=Time.fixedTime;Keys();
        while(Time.fixedTime-start<2.5f)
        {
            float height=body.position.y-baseY;
            peak=Mathf.Max(peak,height);
            if(apex==0 && body.linearVelocity.y<=0)apex=Time.fixedTime-start;
            if(Time.fixedTime-start>.2f && height<.06f && body.linearVelocity.y<=0)break;
            yield return new WaitForFixedUpdate();
        }
        float duration=Time.fixedTime-start;
        Check(peak>2.45f && peak<2.95f,role+" jump keeps useful height ("+peak.ToString("F2")+")");
        Check(apex<.65f && duration<1.2f,role+" jump has a brisk arc (apex="+apex.ToString("F2")+"s, air="+duration.ToString("F2")+"s)");
        Check(duration-apex<apex*.85f,role+" descent is faster than ascent");
        yield return new WaitForSeconds(.2f);
    }
    IEnumerator CheckMusic()
    {
        var music=FindFirstObjectByType<Level01Music>();
        Check(music!=null && music.tracks.Select(c=>c.name).SequenceEqual(new[]{"Childhood","Moonlight","Amberlight"}),"Level music has all three selected tracks in order");
        Check(music.tracks.All(c=>c.length>100 && c.loadType==AudioClipLoadType.Streaming),"Full music tracks stream locally rather than loading entire songs into memory");
        yield return new WaitForSeconds(4.2f);
        var sources=new[]{music.first,music.second};
        Check(music.first.isPlaying && music.first.clip==music.tracks[0] && Mathf.Abs(music.first.volume-music.volume)<.01f,"Childhood fades in at quiet background volume");
        Check(!music.credits.gameObject.activeSelf && music.credits.text.Contains("Scott Buckley") && music.credits.text.Contains("creativecommons.org/licenses/by/4.0/"),"Music attribution is wired for the ending without covering gameplay");
        for(int step=1;step<=3;step++)
        {
            var current=sources.Single(a=>a.isPlaying);
            current.time=current.clip.length-music.fadeDuration-.2f;
            yield return new WaitForSeconds(1.2f);
            Check(sources.All(a=>a.isPlaying && a.volume>0),"Music overlaps both tracks during crossfade "+step);
            Check(sources.Sum(a=>a.volume*a.volume)<=music.volume*music.volume+.001f,"Crossfade keeps combined music power within its volume budget "+step);
            yield return new WaitForSeconds(music.fadeDuration+.3f);
            Check(sources.Count(a=>a.isPlaying)==1 && sources.Single(a=>a.isPlaying).clip==music.tracks[step%3],"Music advances and wraps in the selected order "+step);
        }
        var playing=sources.Single(a=>a.isPlaying);float before=playing.time;
        session.ReturnToCheckpoint();yield return new WaitForSeconds(.6f);
        Check(FindFirstObjectByType<Level01Music>()==music && playing.isPlaying && playing.time>before+.2f,"Checkpoint retry continues music without restarting the playlist");
    }
    IEnumerator Start()
    {
        priorBackground=Application.runInBackground;Application.runInBackground=true;session=FindFirstObjectByType<Level01Session>();keyboard=InputSystem.AddDevice<Keyboard>();session.ResetPlayersForTesting();
        session.Join(true,keyboard,"Keyboard");session.Join(false,keyboard,"Arrows");yield return new WaitForSeconds(.4f);
        yield return CheckMusic();
        Check(Mathf.Abs(session.Prince.GetComponent<Collider2D>().bounds.size.y-2.4f)<.02f,"Prince collision height 2.4");
        Check(Mathf.Abs(session.Fox.GetComponent<Collider2D>().bounds.size.y-1.23f)<.02f,"Fox collision height 1.23");
        Check(Mathf.Abs(Camera.main.WorldToViewportPoint(Vector3.zero).y-.3f)<.025f,"Normal-route ground occupies the bottom 30 percent");
        Capture(6,2.6f,6.5f,"/private/tmp/lp-level01-start.png",true);
        Check(session.segments.SelectMany(g=>g.GetComponentsInChildren<Transform>()).All(t=>Vector3.Distance(t.localScale,Vector3.one)<.001f),"Level components retain unit scale and dedicated geometry");
        Check(!session.segments.SelectMany(g=>g.GetComponentsInChildren<Transform>()).Any(t=>t.name=="Ground seam cover"),"Terrain no longer uses seam-cover patches");
        bool unmerged=false;Physics2D.SyncTransforms();
        foreach(var segment in session.segments)
        {
            var grounds=segment.GetComponentsInChildren<BoxCollider2D>().Where(c=>c.name.StartsWith("Ground_")).ToArray();
            foreach(var a in grounds)foreach(var b in grounds)
                if(a!=b && Mathf.Abs(a.bounds.max.x-b.bounds.min.x)<.01f && Mathf.Abs(a.bounds.max.y-b.bounds.max.y)<.01f)unmerged=true;
        }
        var allFeedback=session.segments.SelectMany(g=>g.GetComponentsInChildren<MechanismFeedback>()).ToArray();
        Check(allFeedback.Length==session.segments.SelectMany(g=>g.GetComponentsInChildren<InteractionOutline>()).Count(),"Every interactive component has dedicated feedback");
        Check(allFeedback.All(f=>(f.engage!=null || f.movement!=null) && f.Cue!=null && f.Motion!=null),"Feedback audio clips and runtime sources are wired");
        Check(allFeedback.All(f=>!f.Cue.isPlaying && !f.Motion.isPlaying),"Unoperated mechanisms are silent on scene startup");
        Check(session.checkpoints.Length==5 && session.checkpoints[3]==new Vector2(260,1) && session.checkpointSegments[3]==3,"New checkpoint separates first glide from rope puzzle");
        Check(!unmerged,"Adjacent ground at the same height is merged");
        foreach(var segment in session.segments)
        {
            var floors=segment.GetComponentsInChildren<BoxCollider2D>().Where(c=>!c.isTrigger && (c.name.StartsWith("Ground_") || c.name.StartsWith("Floating shelf_"))).ToArray();
            foreach(var gate in segment.GetComponentsInChildren<RisingStoneDoor>())
            {
                var halves=gate.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Stone arch")).ToArray();
                var frame=halves[0].bounds;foreach(var half in halves)frame.Encapsulate(half.bounds);
                float baseY=gate.transform.position.y;
                bool supported=floors.Any(c=>Mathf.Abs(c.bounds.max.y-baseY)<.03f && c.bounds.min.x<=frame.min.x-.1f && c.bounds.max.x>=frame.max.x+.1f);
                Check(supported,"Both gate feet have solid platform support: "+gate.name);
            }
        }
        Capture(387,8.8f,6.5f,"/private/tmp/lp-gate-supported.png",false);
        Capture(85,2.6f,6.5f,"/private/tmp/lp-v2-ground-join.png",false);
        Capture(62,-1.5f,6.5f,"/private/tmp/lp-v2-gate.png",false);
        Capture(114,5.2f,6.5f,"/private/tmp/lp-v2-fox-plate.png",false);
        Capture(129,-1.5f,6.5f,"/private/tmp/lp-v2-tall-door.png",false);
        Feet(session.Fox,1,0);yield return new WaitForSeconds(.15f);
        float x=session.Prince.transform.position.x;Keys(Key.D);yield return new WaitForSeconds(.5f);Keys();yield return new WaitForSeconds(.1f);
        Check(session.Prince.transform.position.x-x>2.5f,"Prince horizontal input moves at target speed (clear path, dx="+(session.Prince.transform.position.x-x)+")");
        var princeArt=session.Prince.GetComponent<LevelCharacterVisual>().visual;
        Check(!princeArt.flipX,"Prince faces right after walking right");
        Keys(Key.A);yield return new WaitForSeconds(.3f);bool facedLeft=princeArt.flipX;Keys();yield return new WaitForSeconds(.2f);
        Check(facedLeft && princeArt.flipX,"Prince faces left while and after walking left");
        Keys(Key.D);yield return new WaitForSeconds(.2f);Keys();yield return new WaitForSeconds(.1f);
        Check(!princeArt.flipX,"Prince turns back to the right");
        Feet(session.Fox,1,0);
        Feet(session.Prince,5,0);yield return new WaitForSeconds(.2f);
        yield return Tap(Key.Space);
        Check(Mathf.Abs(session.Prince.GetComponent<Rigidbody2D>().linearVelocity.y)<.5f,"Space no longer triggers the Prince's jump");
        yield return CheckJumpArc(session.Prince,Key.W,"Prince");
        Feet(session.Prince,5,0);yield return new WaitForSeconds(.2f);
        Keys(Key.W);yield return new WaitForSeconds(.9f);
        float heldFall=session.Prince.GetComponent<Rigidbody2D>().linearVelocity.y;
        Check(heldFall<-.5f && heldFall>-2.2f,"Holding W from takeoff glides on descent without a second press");
        Keys();yield return new WaitForSeconds(.16f);
        Check(session.Prince.GetComponent<Rigidbody2D>().linearVelocity.y<heldFall-1f,"Releasing W immediately restores normal falling");
        // Input is processed after FixedUpdate each frame, so wait one frame for the press to land, then one physics step for the glide.
        Keys(Key.W);yield return null;yield return new WaitForFixedUpdate();
        float resumed=session.Prince.GetComponent<Rigidbody2D>().linearVelocity.y;
        Check(resumed<0 && resumed>-2.2f,"Pressing W again in midair resumes glide without adding a jump (vy="+resumed.ToString("F2")+", y="+session.Prince.transform.position.y.ToString("F2")+", held="+heldFall.ToString("F2")+")");
        Keys();yield return new WaitForSeconds(.7f);
        Feet(session.Prince,5,0);yield return new WaitForSeconds(.2f);
        Keys(Key.W);yield return new WaitForSeconds(.9f);
        Feet(session.Prince,5,0);yield return new WaitForSeconds(.2f);
        Check(Mathf.Abs(session.Prince.GetComponent<Rigidbody2D>().linearVelocity.y)<.5f,"Keeping W held through landing does not auto-jump");
        Keys();yield return new WaitForSeconds(.1f);
        Feet(session.Prince,1,0);
        yield return CheckJumpArc(session.Fox,Key.UpArrow,"Fox");
        Check(session.Fox.GetMaxJumps()==2,"Fox is configured for two jumps");
        Feet(session.Fox,5,0);yield return new WaitForSeconds(.2f);
        yield return Tap(Key.UpArrow);yield return new WaitForSeconds(.4f);
        yield return Tap(Key.UpArrow);yield return new WaitForSeconds(.38f);
        Check(session.Fox.GetComponent<Collider2D>().bounds.min.y>4.5f,"Fox double jump reaches the high-route clearance");
        float before=session.Fox.GetComponent<Rigidbody2D>().linearVelocity.y;
        yield return Tap(Key.UpArrow);
        Check(session.Fox.GetComponent<Rigidbody2D>().linearVelocity.y<before+.5f,"Third airborne press cannot add a jump");
        Check(Mathf.Abs(Camera.main.WorldToViewportPoint(Vector3.zero).y-.3f)<.03f,"Flat-ground double jump does not move the ground line");
        yield return new WaitForSeconds(1.5f);
        yield return Tap(Key.UpArrow);
        Check(session.Fox.GetComponent<Rigidbody2D>().linearVelocity.y>5,"Landing restores the Fox's jump allowance");
        Feet(session.Prince,211.5f,5);Feet(session.Fox,202,-4);yield return new WaitForSeconds(.3f);
        Keys(Key.D,Key.W);yield return new WaitForSeconds(4.3f);Keys();yield return new WaitForSeconds(.2f);
        Check(session.Prince.transform.position.x>234 && session.Prince.GetComponent<Collider2D>().bounds.min.y>=.95f,"Prince glides across 20-unit gap onto far landing (x="+session.Prince.transform.position.x.ToString("F2")+", foot="+session.Prince.GetComponent<Collider2D>().bounds.min.y.ToString("F2")+")");
        Check(!Physics2D.OverlapBoxAll(new Vector2(211,6.25f),new Vector2(.7f,2.2f),0,1<<6).Any(c=>!c.isTrigger),"Glide tutorial takeoff has clear headroom");
        // Drive a real double jump against a closed gate, rather than comparing nominal sizes.
        Feet(session.Prince,66,-3);Feet(session.Fox,58,-3);yield return new WaitForSeconds(1.1f);
        var closedGate=session.segments[0].GetComponentsInChildren<RisingStoneDoor>().Single();
        Check(!closedGate.Powered && Mathf.Abs(closedGate.slab.position.y+3)<.02f,"Gate is fully closed before bypass attempt");
        var jumpBarrier=closedGate.transform.Find("Closed gate jump barrier").GetComponent<BoxCollider2D>();
        Check(jumpBarrier.enabled && jumpBarrier.bounds.max.y>=closedGate.transform.position.y+9.9f,"First gate barrier covers the high double-jump route");
        float jumpStart=Time.fixedTime;bool second=false,firstReleased=false,secondReleased=false;
        Keys(Key.RightArrow,Key.UpArrow);
        while(Time.fixedTime-jumpStart<1.8f)
        {
            float t=Time.fixedTime-jumpStart;
            if(!firstReleased && t>.08f){Keys(Key.RightArrow);firstReleased=true;}
            if(!second && t>.5f){Keys(Key.RightArrow,Key.UpArrow);second=true;}
            if(second && !secondReleased && t>.58f){Keys(Key.RightArrow);secondReleased=true;}
            yield return new WaitForFixedUpdate();
        }
        Keys();
        Check(session.Fox.transform.position.x<62,"Fox cannot double-jump over the closed gate (x="+session.Fox.transform.position.x.ToString("F2")+")");
        // Real contacts, not direct signal flags, establish role ownership.
        var plate=session.segments[0].GetComponentsInChildren<RolePressurePlate>().Single();
        Feet(session.Prince,plate.transform.position.x,plate.transform.position.y+.6f);Feet(session.Fox,3,0);yield return new WaitForSeconds(.6f);
        Check(!plate.Active,"Fox plate rejects Prince");
        // Standing beside the plate (touching its side) must not press it; only standing on the tread does.
        Feet(session.Prince,66,-3);
        foreach(float side in new[]{-1.05f,1.05f})
        {
            Feet(session.Fox,plate.transform.position.x+side,plate.transform.position.y);yield return new WaitForSeconds(.5f);
            Check(!plate.Active,"Fox standing beside the paw plate does not press it (side "+side+")");
        }
        // Walking straight into the plate climbs its ramp; it must not throw the traveller into the air.
        // Approach from the right: the left side is the foot of a flight of steps.
        Feet(session.Fox,plate.transform.position.x+3.2f,plate.transform.position.y);yield return new WaitForSeconds(.3f);
        float highest=0,launchStart=Time.time;Keys(Key.LeftArrow);
        float peakX=0,peakT=0;
        while(Time.time-launchStart<1.4f){float vy=session.Fox.GetComponent<Rigidbody2D>().linearVelocity.y;if(vy>highest){highest=vy;peakX=session.Fox.transform.position.x-plate.transform.position.x;peakT=Time.time-launchStart;}yield return new WaitForFixedUpdate();}
        Keys();yield return new WaitForSeconds(.4f);
        Check(highest<3f,"Walking into the paw plate does not launch the Fox (peak vy="+highest.ToString("F2")+" at x="+peakX.ToString("F2")+", t="+peakT.ToString("F2")+")");
        Feet(session.Fox,plate.transform.position.x,plate.transform.position.y+.6f);Feet(session.Prince,66,-3);yield return new WaitForSeconds(.7f);
        Check(plate.Active,"Fox contact activates paw plate");
        var plateFeedback=plate.GetComponent<MechanismFeedback>();
        Check(!plateFeedback.Cue.isPlaying && !plateFeedback.Motion.isPlaying,"Holding a pressure plate does not repeat its press sound");
        Check(plate.indicator!=null && plate.indicator.color==plate.activeColor,"Pressure plate has a warm active lamp");
        Capture(plate.transform.position.x,-1.8f,2.6f,"/private/tmp/lp-v2-plate-close.png",false);
        Check(plate.tread.localPosition.y<-.055f,"Pressure tread physically depresses while occupied");
        Check(plate.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Raised role badge"),"Pressure plate has a raised role badge");
        var foxGate=session.segments[1].GetComponentsInChildren<RisingStoneDoor>().Single();
        Check(foxGate.slab.GetComponent<BoxCollider2D>().size.y>4.2f && foxGate.openHeight>4.5f,"Fox gate is taller than a double jump without stretching the model");
        var lever=session.segments[0].GetComponentsInChildren<PrinceLever>().Single();
        var door=session.segments[0].GetComponentsInChildren<RisingStoneDoor>().Single();
        float leverX=lever.transform.position.x, doorX=door.transform.position.x;
        lever.Interact(session.Fox);Check(!lever.Active,"Prince lever rejects Fox");
        Feet(session.Prince,leverX,-3);yield return new WaitForSeconds(.2f);
        lever.Interact(session.Prince);Check(lever.Active,"Prince operates far lever");
        yield return null;yield return new WaitForEndOfFrame();
        Check(lever.GetComponent<MechanismFeedback>().Cue.isPlaying,"Lever activation plays its latch sound");
        Feet(session.Fox,leverX+2,-3);yield return new WaitForSeconds(.3f);
        Check(!plate.Active && door.Powered,"Far lever keeps gate powered when Fox leaves");
        Check(jumpBarrier.enabled,"Opening the gate keeps the high jump barrier while the doorway opens");
        Capture(64,-1.5f,5,"/private/tmp/lp-v2-gate-open.png",false);
        Feet(session.Prince,doorX,-3);yield return new WaitForSeconds(.2f);
        // Highest point of the jump (not one fixed instant, which depends on frame timing).
        float jumpFeet=float.NegativeInfinity,headroomStart=Time.time;yield return Tap(Key.W);
        while(Time.time-headroomStart<.6f){jumpFeet=Mathf.Max(jumpFeet,session.Prince.GetComponent<Collider2D>().bounds.min.y);yield return new WaitForFixedUpdate();}
        Check(jumpFeet>-1,"Fully retracted gate leaves normal jumping headroom (peak feet "+jumpFeet.ToString("F2")+")");
        lever.activated=false;Feet(session.Prince,doorX,-3);yield return new WaitForSeconds(.25f);
        Check(door.Obstructed,"Unpowered door holds while Prince occupies passage");
        Feet(session.Prince,leverX,-3);yield return new WaitForSeconds(1);
        Check(!door.Obstructed && Mathf.Abs(door.slab.position.y+3)<.05f,"Door closes after both travellers leave passage");
        Check(!door.GetComponent<MechanismFeedback>().Motion.isPlaying,"Door motion loop stops when the slab settles");
        // Finale: the Prince's footprint plate raises the Fox's lift.
        var lift=session.segments[4].GetComponentInChildren<VerticalStonePlatform>();
        var liftPlate=session.segments[4].GetComponentsInChildren<RolePressurePlate>().Single(p=>p.role==CharacterRole.Prince);
        Feet(session.Fox,lift.transform.position.x,0);Feet(session.Prince,liftPlate.transform.position.x,.6f);yield return new WaitForSeconds(2.6f);
        Check(session.Fox.GetComponent<Collider2D>().bounds.min.y>5.8f,"Lift carries Fox to the upper shelf");
        Check(!lift.GetComponent<MechanismFeedback>().Motion.isPlaying,"Lift motion loop stops at the upper station");
        var rope=session.segments[3].GetComponentInChildren<PullRope>();
        Check(rope.rope!=null && rope.rope.positionCount>=7 && rope.rope.sharedMaterial!=null && rope.rope.sharedMaterial.mainTexture!=null,"Rope uses a textured curved visual");
        Capture(302,8.4f,4.5f,"/private/tmp/lp-v2-rope.png",false);
        Check(rope.grip!=null && rope.grip.GetComponent<Renderer>().sharedMaterial.mainTexture!=null,"Rope has an illustrated moonstone bite ring");
        Feet(session.Prince,296,5.2f);Feet(session.Fox,299,5.2f);yield return new WaitForSeconds(.2f);
        Keys(Key.K);yield return new WaitForSeconds(.25f);Keys();yield return new WaitForSeconds(.4f);
        Check(!rope.Broken,"Short bite press does not cut rope");
        Check(!rope.GetComponent<MechanismFeedback>().Motion.isPlaying,"Released incomplete rope pull stops the tension loop");
        Check(Mathf.Abs(rope.end.position.y-6.1f)<.02f,"Releasing an incomplete pull restores the rope handle");
        Keys(Key.K);yield return new WaitForSeconds(.8f);Keys();yield return new WaitForSeconds(1.4f);
        Check(rope.Broken && rope.stone.bodyType==RigidbodyType2D.Kinematic && Mathf.Abs(rope.stone.position.y-rope.landingY)<.02f,"Held pull drops and locks stone into a stable crossing ("+rope.Broken+", "+rope.stone.bodyType+", y="+rope.stone.position.y+" / "+rope.landingY+")");
        Check(!rope.GetComponent<MechanismFeedback>().Motion.isPlaying,"Locked bridge stone stops the rope loop");
        Capture(302,8.4f,4.5f,"/private/tmp/lp-v2-rope-locked.png",false);
        session.ReturnToCheckpoint();yield return new WaitForSeconds(.8f);
        rope=session.segments[3].GetComponentInChildren<PullRope>();
        Check(!rope.Broken && rope.stone.position.y>rope.landingY+4,"Checkpoint return restores unbroken rope and suspended stone");
        Feet(session.Prince,85,0);Feet(session.Fox,6,0);yield return new WaitForSeconds(.4f);
        Check(session.Checkpoint==0,"A checkpoint waits for both travellers");
        var flag=session.GetComponentsInChildren<CheckpointBeacon>().Single(c=>c.number==1);
        Check(flag.flag.localPosition.y<-.79f,"One traveller does not raise the checkpoint flag");
        Check(!flag.GetComponent<MechanismFeedback>().Cue.isPlaying,"One traveller does not play checkpoint completion audio");
        for(int cp=1;cp<session.checkpoints.Length;cp++)
        {
            var p=session.checkpoints[cp];Feet(session.Prince,p.x-1,p.y);
            if(cp==1)
            {
                // Arrivals at different times still save: Prince leaves before Fox reaches the checkpoint.
                yield return new WaitForSeconds(.4f);Check(session.Checkpoint==0,"CP1 waits while only Prince has arrived");
                Feet(session.Prince,p.x-6,p.y);yield return new WaitForSeconds(.4f);Check(session.Checkpoint==0,"CP1 still waits after Prince walks away");
            }
            Feet(session.Fox,p.x+1,p.y);yield return new WaitForSeconds(.4f);
            Check(session.Checkpoint==cp,"Both travellers activate CP"+cp);
            Check(session.GetComponentsInChildren<CheckpointBeacon>().Single(c=>c.number==cp).GetComponent<MechanismFeedback>().Cue.isPlaying,"CP"+cp+" plays its shared save sound");
            if(cp==3)
            {
                var glide=session.segments[2];var glideLatch=glide.GetComponentInChildren<PrinceLever>();glideLatch.activated=true;
                var oldRope=session.segments[3].GetComponentInChildren<PullRope>();
                session.ReturnToCheckpoint();yield return new WaitForSeconds(.5f);
                Check(session.segments[2]==glide && glideLatch.Active,"Retry after glide preserves the completed glide section");
                Check(session.segments[3].GetComponentInChildren<PullRope>()!=oldRope && !session.segments[3].GetComponentInChildren<PullRope>().Broken,"New checkpoint retry restores only the following rope puzzle and later sections");
            }
        }
        yield return new WaitForSeconds(1.5f);
        Check(session.GetComponentsInChildren<CheckpointBeacon>().All(c=>!c.GetComponent<MechanismFeedback>().Cue.isPlaying),"Saved checkpoints do not repeat completion audio");
        Check(session.GetComponentsInChildren<CheckpointBeacon>().All(c=>c.flag.localPosition.y>-.05f),"Both travellers raise each saved checkpoint pennant");
        yield return Tap(Key.Backspace);yield return new WaitForSeconds(.8f);
        int lastCp=session.checkpoints.Length-1;
        Check(session.Checkpoint==lastCp && !session.Resetting && Mathf.Abs(session.Prince.transform.position.x-(session.checkpoints[lastCp].x-1.3f))<.5f && Mathf.Abs(session.Fox.transform.position.x-(session.checkpoints[lastCp].x+1.3f))<.5f,"Manual return restores both travellers at the last checkpoint");
        Check(session.segments[lastCp].GetComponentsInChildren<PrinceLever>().All(l=>!l.Active),"Current section mechanisms reset");
        // Return from a fall, without keyboard input, restores both actors.
        var previousFox=session.Fox;session.Prince.GetComponent<Rigidbody2D>().position=new Vector2(350,-19);yield return new WaitForSeconds(.8f);
        Check(session.Fox!=previousFox && session.Prince.transform.position.y>-2,"One traveller falling restores both");
        var planet=FindFirstObjectByType<PlanetApproach>();
        Check(planet.Progress>.99f,"Planet progress follows the slower traveller to the last checkpoint");
        float focusX=session.storyFocus.position.x;
        float Surface(float x)=>planet.landedCenter.y+Mathf.Sqrt(planet.landedRadius*planet.landedRadius-Mathf.Pow(x-planet.landedCenter.x,2));
        Feet(session.Prince,focusX-1,Surface(focusX-1)+.05f);Feet(session.Fox,focusX+1,Surface(focusX+1)+.05f);yield return new WaitForSeconds(2.5f);
        Check(session.Meeting && !session.Ending,"Reaching the rose together opens the conversation instead of ending at once");
        Check(Vector2.Distance(planet.transform.position,planet.landedCenter)<.05f && Mathf.Abs(planet.transform.localScale.x-1)<.01f,"Planet has landed: its drawn surface matches the walkable arc");
        int lineCount=session.encounter.lines.Length;
        int lineBefore=session.encounter.LineIndex;session.encounter.Advance();session.encounter.Advance();
        Check(session.encounter.LineIndex<=lineBefore+1,"Two presses in the same frame count once");
        for(int i=0;i<lineCount*2+2 && !session.Ending;i++){session.encounter.Advance();yield return null;}
        Check(session.encounter.Finished,"Conversation reaches its last line");
        yield return new WaitForSeconds(.6f);
        Check(FindFirstObjectByType<Level01Music>().credits.gameObject.activeSelf,"Story ending shows track names, author and license credits");
        Check(session.Ending && SceneManager.GetActiveScene().name=="Level01","Shared story exit locks travellers and remains on tableau without supplied next chapter");
        // Capture authored rendering as reviewable evidence without leaving test actors in the saved scene.
        var camera=Camera.main;var target=new RenderTexture(1280,720,24);camera.targetTexture=target;camera.Render();RenderTexture.active=target;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("/private/tmp/lp-level01-ending.png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=null;Destroy(target);Destroy(image);
        for(int i=0;i<session.segments.Length;i++) Capture(session.segments[i].transform.position.x+45,3,28,"/private/tmp/lp-level01-room-"+i+".png",false);
        results.Add(failure?"RESULT FAIL":"RESULT PASS");Write();Debug.Log("Level01 play checks: "+(failure?"FAIL":"PASS"));
        InputSystem.RemoveDevice(keyboard);keyboard=null;
        UnityEditor.EditorApplication.isPlaying=false;
    }
}

#endif
