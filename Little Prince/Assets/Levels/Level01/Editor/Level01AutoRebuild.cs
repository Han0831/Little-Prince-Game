using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LittlePrince.Level01;

// Rebuild Level01 and capture review shots, either from the menu or when /private/tmp/lp-rebuild-request appears
// (so a rebuild can be requested while the editor is already open on this project).
[InitializeOnLoad]
public static class Level01AutoRebuild
{
    const string Request="/private/tmp/lp-rebuild-request", Done="/private/tmp/lp-rebuild-done.txt", ShotDir="/private/tmp/lp-shots";
    static double nextCheck;
    // Checked once a second, so a request is picked up even when only assets (not scripts) changed.
    static Level01AutoRebuild() { EditorApplication.update+=Tick; }
    static void Tick() { if(EditorApplication.timeSinceStartup<nextCheck)return; nextCheck=EditorApplication.timeSinceStartup+1; Poll(); }
    static void Poll()
    {
        if(!File.Exists(Request))return;
        string mode=File.ReadAllText(Request).Trim();
        if(mode=="stop"){if(EditorApplication.isPlaying){File.Delete(Request);EditorApplication.isPlaying=false;File.WriteAllText(Done,"OK stopped");}return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)return;
        File.Delete(Request);
        if(mode=="playchecks"){if(File.Exists("/private/tmp/lp-level01-playchecks.txt"))File.Delete("/private/tmp/lp-level01-playchecks.txt");EditorApplication.ExecuteMenuItem("Tools/Little Prince/Level01/Run Play Checks");File.WriteAllText(Done,"OK playchecks started");return;}
        if(mode=="sky")CaptureSky();else if(mode=="strip-glow")StripPlateGlow();else RebuildAndCapture(mode!="capture");
    }
    [MenuItem("Tools/Little Prince/Level01/Rebuild And Capture Review Shots")]
    public static void RebuildAndCaptureMenu() { RebuildAndCapture(true); }
    public static void RebuildAndCapture(bool rebuild)
    {
        try
        {
            if(rebuild)Level01Builder.Build(); else Level01Builder.Open();
            string built=File.Exists("/private/tmp/lp-level01-build.txt")?File.ReadAllText("/private/tmp/lp-level01-build.txt"):"";
            if(!built.StartsWith("BUILT")){File.WriteAllText(Done,"BUILD FAILED\n"+built);return;}
            Directory.CreateDirectory(ShotDir);
            var prince=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Levels/Level01/Characters/Prince_Level01.prefab"));
            try
            {
                Shot("01_first_gate_closed",62,-1.0f,3.4f,prince,58.6f,-3,0);
                Shot("02_first_gate_open_walkthrough",62,-1.0f,3.4f,prince,61.6f,-3,1);
                Shot("02b_behind_near_pillar",62,-1.0f,3.4f,prince,59.9f,-3,1);
                Shot("02c_in_front_of_far_pillar",62,-1.0f,3.4f,prince,64.1f,-3,1);
                Shot("03_tutorial_plate_gate_lever",60,-.8f,6.5f,prince,57,-3,0);
                Shot("04_near_pillar_foot",59.6f,-2.6f,1.2f,prince,-100,0,0);
                Shot("05_steps_and_shelves",108,2.2f,6.5f,prince,-100,0,0);
                Shot("06_checkpoint_flag",85,1.6f,3.2f,prince,-100,0,0);
                Shot("07_glide_gate_bridge",212,-2.0f,6.5f,prince,-100,0,1);
                Shot("08_lever_close",68,-2.2f,1.6f,prince,-100,0,0);
                Shot("09_plate_close",52.5f,-2.5f,1.6f,prince,-100,0,0);
                Shot("10_cliff_gap",20.5f,-1.2f,3.4f,prince,-100,0,0);
                Shot("11_steps_down",45,-2.2f,4.2f,prince,-100,0,0);
                Shot("12_shelves_close",197,2.5f,3.4f,prince,-100,0,0);
                Shot("13_bridge_glide",215,-2.4f,3.6f,prince,-100,0,0);
                Shot("13b_bridge_glide_flat",218,-2.4f,3.6f,prince,214,-4,1);
                Shot("13c_bridge_wheel_close",216.2f,-3.6f,1.4f,prince,-100,0,1);
                Shot("14_bridge_rope",276,1.5f,4.2f,prince,-100,0,0);
                Shot("15_lever_pulled",68,-2.2f,1.6f,prince,-100,0,1);
                Shot("16_planet_end",442,0.6f,6.5f,prince,441.2f,.6f,0);
                Shot("17_planet_dome",448.1f,2.2f,1.6f,prince,-100,0,0);
            }
            finally { UnityEngine.Object.DestroyImmediate(prince); }
            File.WriteAllText(Done,"OK\n"+built);
        }
        catch(Exception error){File.WriteAllText(Done,"ERROR\n"+error);}
    }
    // Pressure plates no longer have a ground glow: remove it from every saved level segment (Level01's unused ones and Level02).
    [MenuItem("Tools/Little Prince/Remove Plate Ground Glow From Segments")]
    public static void StripPlateGlow()
    {
        try
        {
            int removed=0,prefabs=0;
            foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Levels"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);if(!path.Contains("/Segments/"))continue;
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var glows=root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Ground glow" && t.parent!=null && t.parent.GetComponent<PlateMarker>()!=null).ToArray();
                    foreach(var glow in glows){UnityEngine.Object.DestroyImmediate(glow.gameObject);removed++;}
                    if(glows.Length>0){PrefabUtility.SaveAsPrefabAsset(root,path);prefabs++;}
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            File.WriteAllText(Done,"OK glow removed "+removed+" in "+prefabs+" prefabs");
        }
        catch(Exception error){File.WriteAllText(Done,"ERROR\n"+error);}
    }
    // Sky animation frames at fixed times (the backdrop shader reads the global _LPTime), for a review GIF.
    static void CaptureSky()
    {
        try
        {
            Level01Builder.Open();Directory.CreateDirectory("/private/tmp/lp-sky");
            foreach(var old in Directory.GetFiles("/private/tmp/lp-sky"))File.Delete(old);
            var camera=Camera.main;var saved=camera.transform.position;float savedSize=camera.orthographicSize;
            camera.transform.position=new Vector3(60,2.6f,-10);camera.orthographicSize=6.5f;
            var backdrop=UnityEngine.Object.FindFirstObjectByType<PlanetBackdrop>();
            var target=new RenderTexture(960,540,24);var image=new Texture2D(960,540,TextureFormat.RGB24,false);
            for(int i=0;i<180;i++)   // 0-89: an ordinary stretch; 90-179: the shower that starts at t = 90
            {
                Shader.SetGlobalFloat("_LPTime",i<90?20.0f+i*.1f:90.05f+(i-90)*.1f);
                // LateUpdate does not run in edit mode: fit the backdrop to the camera here.
                backdrop.transform.position=new Vector3(camera.transform.position.x,camera.transform.position.y,5);
                backdrop.transform.localScale=new Vector3(camera.orthographicSize*2*camera.aspect,camera.orthographicSize*2,1);
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();
                File.WriteAllBytes("/private/tmp/lp-sky/f_"+i.ToString("000")+".png",image.EncodeToPNG());
            }
            Shader.SetGlobalFloat("_LPTime",0);RenderTexture.active=null;camera.targetTexture=null;
            UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);
            camera.transform.position=saved;camera.orthographicSize=savedSize;
            File.WriteAllText(Done,"OK sky");
        }
        catch(Exception error){File.WriteAllText(Done,"ERROR\n"+error);}
    }
    // gateState: 0 = as built, 1 = every gate shown fully open.
    static void Shot(string name,float x,float y,float size,GameObject actor,float actorX,float actorY,int gateState)
    {
        var camera=Camera.main;var saved=camera.transform.position;float savedSize=camera.orthographicSize;
        var gates=UnityEngine.Object.FindObjectsByType<RisingStoneDoor>(FindObjectsSortMode.None);
        foreach(var gate in gates.Where(g=>g.Swinging))
            for(int i=0;i<gate.leafFrames.Length;i++)gate.leafFrames[i].SetActive(gateState==1?i==gate.leafFrames.Length-1:i==0);
        // gateState 1 also lays every bridge at its powered angle.
        var bridges=UnityEngine.Object.FindObjectsByType<RotatingStoneRamp>(FindObjectsSortMode.None);
        var bridgeRest=bridges.Select(b=>b.slab.transform.localRotation).ToArray();
        if(gateState==1)foreach(var b in bridges)b.slab.transform.localRotation=Quaternion.Euler(0,0,b.onAngle);
        // ...and pulls every lever.
        var levers=UnityEngine.Object.FindObjectsByType<PrinceLever>(FindObjectsSortMode.None).Where(l=>l.handleFrames!=null && l.handleFrames.Length>0).ToArray();
        if(gateState==1)foreach(var l in levers)for(int i=0;i<l.handleFrames.Length;i++)l.handleFrames[i].SetActive(i==l.handleFrames.Length-1);
        // actorY is the floor; the traveller's origin sits at the centre of its collider. Parked far away when a shot needs no traveller.
        actor.transform.position=new Vector3(actorX,0,0);Physics2D.SyncTransforms();   // edit mode: collider bounds only follow after a sync
        var body=actor.GetComponentInChildren<Collider2D>();float lift=body!=null?-body.bounds.min.y:1.2f;
        actor.transform.position=new Vector3(actorX,actorY+lift,0);
        camera.transform.position=new Vector3(x,y,-10);camera.orthographicSize=size;
        var target=new RenderTexture(1600,900,24);camera.targetTexture=target;camera.Render();
        RenderTexture.active=target;var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
        File.WriteAllBytes(ShotDir+"/"+name+".png",image.EncodeToPNG());
        RenderTexture.active=null;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);
        camera.transform.position=saved;camera.orthographicSize=savedSize;
        foreach(var gate in gates.Where(g=>g.Swinging))for(int i=0;i<gate.leafFrames.Length;i++)gate.leafFrames[i].SetActive(i==0);
        for(int i=0;i<bridges.Length;i++)bridges[i].slab.transform.localRotation=bridgeRest[i];
        foreach(var l in levers)for(int i=0;i<l.handleFrames.Length;i++)l.handleFrames[i].SetActive(i==0);
    }
}
