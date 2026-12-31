using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using LittlePrince.Level01;
using LittlePrince.UI;

public static class Level01Builder
{
    const string Root = "Assets/Levels/Level01";
    const string Components = "Assets/GameComponents";
    const string ScenePath = Root + "/Scenes/Level01.unity";
    static Transform room;
    static Material unlit;
    static Sprite white;
    static int groundIndex;
    static int segmentIndex;
    // Level 1 is the tutorial: one lesson per section, then the lift swap as the shared finale.
    // 05_Lift_Relay, 06_UpperLower_Routes and 07_Glide_Relay combine these lessons and are kept for later chapters.
    static string[] names = { "01_Walk_Jump_Plate", "02_Fox_TripleJump", "03_Prince_Glide", "04_Rope_RisingBridge", "08_Swap_And_Rose" };
    static float[] starts = { 0, 90, 180, 265, 350 };
    static Action[] layouts = { Tutorial, Triple, Glide, RopeBridge, Swap };

    [InitializeOnLoadMethod]
    static void FirstBuild()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if(state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("lp.level01.restoreStart",false))
            {
                var previous = SessionState.GetString("lp.level01.previousStart","");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                SessionState.SetBool("lp.level01.restoreStart",false);
            }
        };
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(ScenePath) && File.Exists(Root + "/Background/SourceFrame.png")) Build();
        };
    }
    [MenuItem("Tools/Little Prince/Level01/Open Level")]
    public static void Open() { EditorSceneManager.OpenScene(ScenePath); Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath); }
    [MenuItem("Tools/Little Prince/Level01/Play Level Directly")]
    public static void Play() { if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; } SessionState.SetString("lp.level01.previousStart",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));SessionState.SetBool("lp.level01.restoreStart",true);Open(); EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath); EditorApplication.isPlaying = true; }
    [MenuItem("Tools/Little Prince/Level01/Rebuild Generated Level")]
    public static void Build()
    {
        try
        {
            foreach (string folder in new[] { "Scenes", "Segments", "Characters", "Background", "Data", "Documentation" }) Directory.CreateDirectory(Root + "/" + folder);
            AssetDatabase.Refresh();
            unlit = AssetDatabase.LoadAssetAtPath<Material>(Components + "/Materials/UnlitSprite.mat");
            var tex = new Texture2D(1,1); tex.SetPixel(0,0,Color.white); tex.Apply();
            if (!File.Exists(Root+"/Data/Pixel.png")) File.WriteAllBytes(Root+"/Data/Pixel.png",tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(Root+"/Data/Pixel.png");
            ImportSprite(Root+"/Data/Pixel.png",1);
            ImportSprite(Root+"/Background/SourceFrame.png",100);
            white = AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Data/Pixel.png");
            Level01Artwork.Prepare();
            var prince = AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Characters/Prince_Level01.prefab");
            var fox = AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Characters/Fox_Level01.prefab");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var hierarchy = new GameObject("Level01 · The Rose Planet");
            var session = new GameObject("Systems · Travellers / Checkpoints / Story").AddComponent<Level01Session>();
            session.princePrefab = prince; session.foxPrefab = fox; session.nextScene = "Level02";
            session.checkpoints = new[] { new Vector2(6,0), new Vector2(85,0), new Vector2(175,0), new Vector2(260,1), new Vector2(345,0) };
            session.checkpointSegments = new[] { 0,1,2,3,4 };
            session.segmentPrefabs = new GameObject[names.Length]; session.segments = new GameObject[names.Length];
            for (int i=0;i<names.Length;i++)
            {
                var obj = new GameObject(names[i]); room=obj.transform; groundIndex=0; segmentIndex=i;
                layouts[i]();Cliffs();
                foreach(var mechanism in obj.GetComponentsInChildren<InteractionOutline>()) Feedback(mechanism.gameObject);
                var assetPath = Root+"/Segments/"+names[i]+".prefab";
                session.segmentPrefabs[i] = PrefabUtility.SaveAsPrefabAsset(obj,assetPath);
                UnityEngine.Object.DestroyImmediate(obj);
                var placed=(GameObject)PrefabUtility.InstantiatePrefab(session.segmentPrefabs[i]);
                placed.transform.SetParent(hierarchy.transform); placed.transform.position=Vector3.right*starts[i];
                session.segments[i]=placed;
            }
            var cameraObj = new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)); cameraObj.tag="MainCamera";
            var camera=cameraObj.GetComponent<Camera>(); camera.orthographic=true; camera.orthographicSize=6.5f;
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.06f,.13f,.23f);
            cameraObj.transform.position=new Vector3(6,2.6f,-10);
            cameraObj.AddComponent<LittlePrince.Level01.Level01Camera>().session=session;
            var backdrop=Background(camera);
            UI(session);
            Music(session);
            for(int i=0;i<session.checkpoints.Length;i++)
            {
                var marker=Level01Artwork.Flag(session,i);marker.transform.SetParent(session.transform,false);
                marker.transform.position=session.checkpoints[i];
                marker.gameObject.AddComponent<InteractionOutline>();Feedback(marker.gameObject);
            }
            var focus=new GameObject("Story ending · connect Timeline and next scene here");session.storyFocus=focus.transform;
            RosePlanet(session,camera,backdrop,focus.transform);
            var existing = EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath).ToList();existing.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=existing.ToArray();
            EditorSceneManager.SaveScene(scene,ScenePath);
            AssetDatabase.ImportAsset(ScenePath);
            EditorBuildSettings.scenes=existing.Select(s=>new EditorBuildSettingsScene(s.path,s.enabled){guid=new GUID(AssetDatabase.AssetPathToGUID(s.path))}).ToArray();
            ConfigureIntro();
            EditorApplication.delayCall += () => {
                EditorBuildSettings.scenes=existing.Select(s=>new EditorBuildSettingsScene(s.path,s.enabled){guid=new GUID(AssetDatabase.AssetPathToGUID(s.path))}).ToArray();
            };
            EditorSceneManager.OpenScene(ScenePath);
            AssetDatabase.SaveAssets();
            File.WriteAllText("/private/tmp/lp-level01-build.txt", "BUILT "+ScenePath+"\n"+Validate());
            Debug.Log("Level01 complete scene built. " + Validate());
        }
        catch(Exception error) { File.WriteAllText("/private/tmp/lp-level01-build.txt",error.ToString());Debug.LogException(error); }
    }
    static void Feedback(GameObject obj)
    {
        var feedback=obj.AddComponent<MechanismFeedback>();
        string engage=null,release=null,movement=null,arrival=null;
        if(obj.GetComponent<RolePressurePlate>()!=null){engage="plate-press";release="plate-release";}
        if(obj.GetComponent<PrinceLever>()!=null){engage="lever-latch";release="lever-latch";}
        if(obj.GetComponent<RisingStoneDoor>()!=null || obj.GetComponent<VerticalStonePlatform>()!=null || obj.GetComponent<RotatingStoneRamp>()!=null){movement="stone-motion";arrival="stone-settle";}
        if(obj.GetComponent<PullRope>()!=null){engage="rope-tension";release="rope-rebound";movement="rope-pull";arrival="stone-lock";}
        if(obj.GetComponent<CheckpointBeacon>()!=null)engage="checkpoint-save";
        feedback.engage=Clip(engage);feedback.release=Clip(release);feedback.movement=Clip(movement);feedback.arrival=Clip(arrival);
    }
    static AudioClip Clip(string name) => name==null?null:AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/Audio/"+name+".wav");
    static void Music(Level01Session session)
    {
        var obj=new GameObject("Level01 Music · Childhood / Moonlight / Amberlight");
        obj.transform.SetParent(session.transform,false);
        var music=obj.AddComponent<Level01Music>();music.session=session;
        music.tracks=new[]{"Childhood","Moonlight","Amberlight"}.Select(name=>{
            string path=Root+"/Audio/Music/"+name+".mp3";
            var importer=(AudioImporter)AssetImporter.GetAtPath(path);
            var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.Streaming;
            settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.8f;
            importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }).ToArray();
        music.first=obj.AddComponent<AudioSource>();music.second=obj.AddComponent<AudioSource>();
        foreach(var source in new[]{music.first,music.second})
        { source.playOnAwake=false;source.loop=false;source.volume=0;source.spatialBlend=0;source.priority=180; }
        music.credits=session.hud.credits;
        music.credits.text=session.ui.credits;
        music.credits.gameObject.SetActive(false);
    }
    static void ImportSprite(string path,float ppu)
    {
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
        imp.spritePixelsPerUnit=ppu;imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.mipmapEnabled=false;imp.SaveAndReimport();
    }
    static T SaveAsset<T>(T obj,string path) where T:UnityEngine.Object
    {
        var existing=AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
        if(existing!=null){EditorUtility.CopySerialized(obj,existing);UnityEngine.Object.DestroyImmediate(obj);return (T)existing;}
        AssetDatabase.CreateAsset(obj,path);return obj;
    }
    static GameObject Visual(string name,Sprite sprite,Vector2 at,Vector2 scale,int order=0)
    {
        var obj=new GameObject(name);obj.transform.SetParent(room,false);obj.transform.localPosition=at;obj.transform.localScale=new Vector3(scale.x,scale.y,1);
        var r=obj.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=unlit;r.sortingOrder=order;return obj;
    }
    static void Ground(float left,float right,float top) { Terrain(left,right,top,false); }
    static GameObject Shelf(float left,float right,float top) { return Terrain(left,right,top,true); }
    static GameObject Terrain(float left,float right,float top,bool floating)
    {
        if(!floating)
        {
            var previous=room.GetComponentsInChildren<BoxCollider2D>().FirstOrDefault(c=>c.transform.parent==room && c.name.StartsWith("Ground_") && Mathf.Abs(c.transform.localPosition.y-top)<.01f && Mathf.Abs(c.transform.localPosition.x+c.size.x*.5f-left)<.01f);
            if(previous!=null){left=previous.transform.localPosition.x-previous.size.x*.5f;UnityEngine.Object.DestroyImmediate(previous.gameObject);groundIndex--;}
        }
        bool leftEnd=!(segmentIndex>0 && Mathf.Abs(left)<.01f);
        bool rightEnd=!(segmentIndex<starts.Length-1 && Mathf.Abs(right-(starts[segmentIndex+1]-starts[segmentIndex]))<.01f);
        var obj=Level01Artwork.Platform(right-left,floating,leftEnd,rightEnd);
        obj.name=(floating?"Floating shelf_":"Ground_")+(++groundIndex)+" · "+(right-left)+" units";
        obj.transform.SetParent(room,false);obj.transform.localPosition=new Vector3((left+right)*.5f,top,0);return obj;
    }
    // Every exposed vertical side of the ground gets a cliff face, down to the lower neighbour (or all the way when nothing
    // touches it). Sides against a level-or-higher neighbour, and ends that continue into the next segment, stay bare.
    static void Cliffs()
    {
        var grounds=room.GetComponentsInChildren<BoxCollider2D>().Where(c=>c.transform.parent==room && c.name.StartsWith("Ground_"))
            .Select(c=>new Vector3(c.transform.localPosition.x-c.size.x*.5f,c.transform.localPosition.x+c.size.x*.5f,c.transform.localPosition.y)).ToList();
        float width=segmentIndex<starts.Length-1?starts[segmentIndex+1]-starts[segmentIndex]:float.NaN;
        for(int i=0;i<grounds.Count;i++)
            for(int side=0;side<2;side++)
            {
                var ground=grounds[i];float edge=side==0?ground.x:ground.y;
                if(side==0 && segmentIndex>0 && Mathf.Abs(edge)<.01f)continue;
                if(side==1 && !float.IsNaN(width) && Mathf.Abs(edge-width)<.01f)continue;
                float neighbour=float.NegativeInfinity;
                for(int j=0;j<grounds.Count;j++)
                    if(j!=i && Mathf.Abs((side==0?grounds[j].y:grounds[j].x)-edge)<.05f)neighbour=Mathf.Max(neighbour,grounds[j].z);
                if(neighbour>=ground.z-.01f)continue;
                var face=Level01Artwork.Cliff(float.IsNegativeInfinity(neighbour)?-40:neighbour-.35f-ground.z,side==1);
                face.name="Cliff face · "+(side==0?"left":"right")+" of ground at "+edge.ToString("0.##");
                face.transform.SetParent(room,false);face.transform.localPosition=new Vector3(edge,ground.z,0);
            }
    }
    static void Steps(float start,float from,float to,int count=4,bool floating=false)
    {
        float step=(to-from)/count;
        for(int i=0;i<count;i++)Terrain(start+i*3,start+(i+1)*3,from+step*(i+1),floating);
    }
    static T Place<T>(T component,float x,float y,string label) where T:Component
    {
        component.name=label;component.transform.SetParent(room,false);component.transform.localPosition=new Vector3(x,y,0);return component;
    }
    static RolePressurePlate Plate(bool prince,float x,float y,string label)
    { return Place(Level01Artwork.Plate(prince),x,y,label); }
    static PrinceLever Lever(float x,float y,string label)
    { return Place(Level01Artwork.Lever(),x,y,label); }
    static RisingStoneDoor Door(float x,float y,string label,params MechanismSignal[] signals)
    { var door=Place(Level01Artwork.Door(),x,y,label);door.sources=signals;return door; }
    static VerticalStonePlatform Lift(float x,float top,float travel,string label,params MechanismSignal[] signals)
    {
        var obj=Level01Artwork.Platform(6,true);obj.name=label;obj.transform.SetParent(room,false);obj.transform.localPosition=new Vector3(x,top,0);
        var body=obj.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.interpolation=RigidbodyInterpolation2D.Interpolate;
        var lift=obj.AddComponent<VerticalStonePlatform>();lift.sources=signals;lift.travelHeight=travel;lift.speed=3.8f;
        obj.AddComponent<InteractionOutline>();return lift;
    }
    static RotatingStoneRamp Bridge(float x,float y,float length,float angle,string label,params MechanismSignal[] signals)
    {
        var bridge=Place(Level01Artwork.Bridge(length),x,y-.315f,label);bridge.sources=signals;bridge.onAngle=angle;
        bridge.slab.rotation=bridge.offAngle;bridge.slab.transform.localRotation=Quaternion.Euler(0,0,bridge.offAngle);return bridge;
    }
    static PullRope Rope(float biteX,float biteY,float stoneX,float finalTop,float width,string label)
    {
        var root=new GameObject(label);root.transform.SetParent(room,false);root.transform.localPosition=new Vector3(stoneX,finalTop,0);
        var slab=Level01Artwork.Platform(width-2,true);slab.name="Suspended floating stone · stable crossing";
        slab.transform.SetParent(root.transform,false);slab.transform.localPosition=Vector3.up*(biteY-finalTop>3?3:5);
        // Leave a small physics clearance between the dropping stone and the two cliff faces.
        var stoneCollider=slab.GetComponent<BoxCollider2D>();stoneCollider.size-=new Vector2(.1f,0);
        var body=slab.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;
        body.constraints=RigidbodyConstraints2D.FreezeRotation|RigidbodyConstraints2D.FreezePositionX;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        var anchor=new GameObject("Rope anchor").transform;anchor.SetParent(root.transform,false);anchor.localPosition=new Vector3(biteX-stoneX,biteY-finalTop+4,0);
        var end=new GameObject("Bite / pull handle").transform;end.SetParent(root.transform,false);end.localPosition=new Vector3(biteX-stoneX,biteY-finalTop,0);
        var trigger=end.gameObject.AddComponent<CircleCollider2D>();trigger.isTrigger=true;trigger.radius=1.4f;
        var line=root.AddComponent<LineRenderer>();line.sharedMaterial=Level01Artwork.RopeMaterial();line.positionCount=17;line.useWorldSpace=true;line.textureMode=LineTextureMode.Tile;line.sortingOrder=14;line.startColor=line.endColor=Color.white;line.startWidth=line.endWidth=.14f;
        var rope=root.AddComponent<PullRope>();rope.stone=body;rope.anchor=anchor;rope.end=end;rope.rope=line;rope.grip=Level01Artwork.RopeRing(end,"Vine-wrapped bite ring").transform;
        Level01Artwork.RopeRing(anchor,"Stone anchor ring");
        var attachment=new GameObject("Rope stone attachment").transform;attachment.SetParent(slab.transform,false);attachment.localPosition=new Vector3(-(width-2)*.5f+.3f,.1f,0);rope.attachment=attachment;
        root.AddComponent<InteractionOutline>();
        rope.landingOffsetY=0;rope.pullDuration=.6f;return rope;
    }
    static void Tutorial()
    {
        Ground(-12,18,0);Ground(23,39,0);
        Steps(39,0,-3);Ground(51,72,-3);
        var c=Plate(false,52.5f,-3,"C · Fox holds paw plate");
        var gate=Door(62,-3,"First co-op gate",c,Lever(68,-3,"D · Prince far-side lever"));
        gate.jumpBarrierTop=10f;gate.jumpBarrierAlways=true;
        Steps(72,-3,0);Ground(84,90,0);
    }
    static void Triple()
    {
        Ground(0,13,0);Shelf(15,19,1.5f);Shelf(20,28,5.2f);
        var a=Plate(false,24,5.2f,"A · Fox high plate");Ground(13,17,-2.1f);Ground(17,51,-3);
        var b=Lever(48,-3,"B · Prince far latch");Door(39,-3,"High plate gate",a,b).jumpBarrierTop=14.5f;
        // Keep the gate mouth clear; the old descending slabs overlapped the doorway.
        Steps(51,-3,0);Ground(63,90,0);
    }
    static void Glide()
    {
        Ground(0,12,0);Steps(14,0,5,4,true);Shelf(26,34,5);Shelf(54,64,1);
        var c=Lever(61,1,"C · Prince glide landing lever");
        Ground(12,16,-1.5f);Ground(16,20,-3);Ground(20,36,-4);
        Door(29,-4,"Fox lower passage",c);Bridge(36,-4,14,0,"Fox lower bridge",c);Ground(50,65,-4);Steps(65,-4,1);Ground(77,85,1);
    }
    static void RopeBridge()
    {
        Ground(0,14,1);var a=Lever(9,1,"A · Prince bridge lever");Bridge(14,1,12.55f,20,"Bridge to rope ledge",a);
        Ground(26,39,5.2f);Ground(51,66,5.2f);Rope(34,6.1f,45,5.2f,14,"Fox pulls rope · bridge stone");
        Steps(66,5.2f,0);Ground(78,85,0);
    }
    static void LiftRelay()
    {
        Ground(0,12,0);Steps(12,0,-3);Ground(24,52,-3);
        var a=Plate(false,40,-3,"A · Fox lift plate");var b=Lever(65,4.2f,"B · Prince lift latch");Lift(55,-3,7.2f,"Lift · plate OR latch",a,b);
        Shelf(46,49,1.1f);Ground(58,82,4.2f);Door(76,4.2f,"Upper exit gate",b);
        Steps(82,4.2f,0);Ground(94,100,0);
    }
    static void Split()
    {
        Ground(0,12,0);Ground(12,18,-2.1f);Ground(18,42,-3);
        var a=Plate(true,29,-3,"A · Prince low plate");Shelf(14,18,1.5f);Shelf(23,37,3);
        Door(32,3,"Fox upper gate",a);var bridge=Bridge(37,3,14,0,"Fox upper bridge",a);Shelf(51,63,3);
        bridge.completedRope=Rope(57,3.9f,48,-3,14,"Fox pulls rope · Prince lower crossing");
        Ground(54,66,-3);Steps(66,-3,0);Shelf(63,66,1.5f);Ground(78,100,0);
    }
    static void GlideRelay()
    {
        Ground(0,19,0);var a=Lever(10,0,"A · Prince opens Fox ascent");Door(16,0,"Fox ascent entry",a);
        Shelf(24,30,3.7f);var b=Plate(false,27,3.7f,"B · Fox high lift plate");
        Ground(22,31,0);Lift(34,0,9,"Prince lift to glide shelf",b);Shelf(37,44,9);
        Shelf(64,76,4);var c=Lever(70,4,"C · Prince far landing lever");
        Ground(30,35,-1.4f);Ground(35,39,-1.4f);Ground(39,46,-2);Door(43,-2,"Fox lower exit",c);
        Bridge(46,-2,14,0,"Fox lower return bridge",c);Ground(60,78,-2);Steps(78,-2,0);Ground(90,100,0);
    }
    static void Swap()
    {
        Ground(0,21,0);
        var a=Plate(true,12,0,"A · Prince raises Fox first");Lift(24,0,6.2f,"Fox left lift",a);Shelf(27,41,6.2f);
        var b=Plate(false,33,6.2f,"B · Fox raises Prince second");Ground(27,45,0);Lift(48,0,6.2f,"Prince right lift",b);
        Shelf(52,66,6.2f);var c=Lever(60,6.2f,"C · Prince final bridge latch");Door(37,6.2f,"Fox final bridge gate",c);var finalBridge=Bridge(41,6.2f,11,0,"Shared upper bridge",c);
        finalBridge.offAngle=70;finalBridge.slab.rotation=70;finalBridge.slab.transform.localRotation=Quaternion.Euler(0,0,70);
        // A short ledge, then a gap with floating stepping stones that rise, one after another, once the rose's planet
        // has landed (see RosePlanet).
        Steps(66,6.2f,0);Ground(78,85,0);
        var stones=new[]{new Vector3(85.6f,87.1f,.35f),new Vector3(87.8f,89.8f,.85f),new Vector3(90.5f,92f,.6f)};
        for(int i=0;i<stones.Length;i++)
        {
            var stone=Shelf(stones[i].x,stones[i].y,stones[i].z);stone.name="Stepping stone "+(i+1)+" · rises after the planet lands";
            stone.AddComponent<RisingStone>().startAt=.5f+i*.12f;
        }
    }
    // The rose's planet: RosePlanet.png, whose surface is a circle centred at (619.96,728.90) px with a 398.3 px radius
    // (fitted by ArtDesign/planet_ai.py, see v5/planet_ai.json) and no outline; the glass-domed rose sits on the top, 3.5 px right of centre.
    // Pixels per unit make that radius exactly PlanetRadius, so the drawn surface is the walkable arc.
    const float PlanetRadius=10, PlanetPixels=398.31f/PlanetRadius, RoseOffsetPixels=3.54f;
    static readonly Vector2 PlanetCenterPixels=new Vector2(619.96f,728.90f);
    static void RosePlanet(Level01Session session,Camera camera,PlanetBackdrop backdrop,Transform focus)
    {
        string path=Root+"/Background/RosePlanet.png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out int width,out int height);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=PlanetPixels;
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
        settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spriteMeshType=SpriteMeshType.FullRect;
        settings.spritePivot=new Vector2(PlanetCenterPixels.x/width,1-PlanetCenterPixels.y/height);importer.SetTextureSettings(settings);
        importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
        importer.SaveAndReimport();
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);

        // Its landed top sits beyond the final ledge and its stepping stones, clear of the ledge's cliff, a little higher.
        float last=starts[starts.Length-1];
        var center=new Vector2(last+98,-PlanetRadius+1);
        float roseX=RoseOffsetPixels/PlanetPixels;
        focus.position=new Vector3(center.x+roseX,center.y+Mathf.Sqrt(PlanetRadius*PlanetRadius-roseX*roseX),0);
        int ground=LayerMask.NameToLayer("Ground");

        var root=new GameObject("Rose planet · walkable top");root.transform.SetParent(focus,false);root.transform.position=center;
        // Physics is a gentle arc (within 40 degrees of the top), so the controllers keep their flat-ground feel.
        var surface=new GameObject("Planet surface (walkable arc)");surface.layer=ground;surface.transform.SetParent(root.transform,false);
        surface.AddComponent<EdgeCollider2D>().points=Enumerable.Range(0,21).Select(i=>{float a=(130-i*4)*Mathf.Deg2Rad;return new Vector2(Mathf.Cos(a),Mathf.Sin(a))*PlanetRadius;}).ToArray();
        var edge=new GameObject("Planet far edge (invisible wall)");edge.layer=ground;edge.transform.SetParent(root.transform,false);
        var wall=edge.AddComponent<BoxCollider2D>();wall.size=new Vector2(.4f,5);wall.offset=new Vector2(PlanetRadius*Mathf.Sin(40*Mathf.Deg2Rad)+.2f,PlanetRadius*Mathf.Cos(40*Mathf.Deg2Rad)+2.5f);
        // Keep travellers from walking off the near end of the planet's walkable arc.
        var nearEdge=new GameObject("Planet near edge (invisible wall)");nearEdge.layer=ground;nearEdge.transform.SetParent(root.transform,false);
        var nearWall=nearEdge.AddComponent<BoxCollider2D>();nearWall.size=new Vector2(.35f,1.5f);nearWall.offset=new Vector2(-PlanetRadius*Mathf.Sin(40*Mathf.Deg2Rad)+.1f,PlanetRadius*Mathf.Cos(40*Mathf.Deg2Rad)+.65f);

        var body=new GameObject("Planet · grows from the sky, lands in the level");body.transform.SetParent(root.transform,false);
        var renderer=body.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sharedMaterial=unlit;renderer.sortingOrder=-60;
        var approach=body.AddComponent<PlanetApproach>();
        approach.session=session;approach.view=camera;approach.backdrop=backdrop;
        approach.landedCenter=center;approach.landedRadius=PlanetRadius;approach.spriteRadius=PlanetRadius;
        approach.startX=session.checkpoints[0].x;approach.arriveX=session.checkpoints[session.checkpoints.Length-1].x;
        approach.landing=new Vector2(center.x-46,center.x-14);

        var meeting=new GameObject("Rose · shared conversation");meeting.transform.SetParent(root.transform,false);meeting.transform.position=focus.position;
        var trigger=meeting.AddComponent<CircleCollider2D>();trigger.isTrigger=true;trigger.radius=5;
        var encounter=meeting.AddComponent<RoseEncounter>();session.encounter=encounter;encounter.session=session;
        encounter.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Components+"/UI/Fonts/PixelifySans SDF.asset");
        encounter.panel=AssetDatabase.LoadAssetAtPath<Sprite>(Components+"/UI/Sprites/panel.png");
        encounter.lines=new[]{
            Say(RoseEncounter.Speaker.Rose,"You came back. And you did not come alone."),
            Say(RoseEncounter.Speaker.Prince,"This is the Fox. We crossed every gap together to find you."),
            Say(RoseEncounter.Speaker.Fox,"We tamed each other on the way. Now neither of us walks alone."),
            Say(RoseEncounter.Speaker.Rose,"Then you understand. I am only one rose... but I am the one you cared for."),
            Say(RoseEncounter.Speaker.Prince,"I saw a whole garden of roses. Not one of them was you."),
            Say(RoseEncounter.Speaker.Fox,"It is the time he gave you that makes you matter. I learned that too."),
            Say(RoseEncounter.Speaker.Rose,"Stay a while, both of you. Let us watch the stars come out.")};
    }
    static RoseEncounter.Line Say(RoseEncounter.Speaker speaker,string text)=>new RoseEncounter.Line{speaker=speaker,text=text};
    static PlanetBackdrop Background(Camera view)
    {
        var obj=new GameObject("Background · living star field and distant rose planet");var renderer=obj.AddComponent<SpriteRenderer>();renderer.sprite=white;renderer.sortingOrder=-100;
        var mat=new Material(Shader.Find("LittlePrince/LivingPlanet"));mat.SetTexture("_ArtTex",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Background/SourceFrame.png"));mat.SetTexture("_PlanetTex",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Background/CompletePlanet.png"));SaveAsset(mat,Root+"/Background/LivingPlanet.mat");
        renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Background/LivingPlanet.mat");obj.AddComponent<PlanetBackdrop>().view=view;
        return obj.GetComponent<PlanetBackdrop>();
    }
    static void UI(Level01Session session)
    {
        session.ui=UIConfig();
        var hud=(GameObject)PrefabUtility.InstantiatePrefab(LevelHUDBuilder.Prefab());
        hud.name="UI · Level HUD (shared prefab)";
        session.hud=hud.GetComponent<LevelHUD>();session.hud.config=session.ui;
        PrefabUtility.RecordPrefabInstancePropertyModifications(session.hud);
    }
    // All player-facing copy for this level lives in one asset; the HUD prefab itself is shared by every level.
    static LevelUIConfig UIConfig()
    {
        string path=Root+"/Data/Level01UI.asset";
        var config=AssetDatabase.LoadAssetAtPath<LevelUIConfig>(path);
        if(config==null){config=ScriptableObject.CreateInstance<LevelUIConfig>();AssetDatabase.CreateAsset(config,path);}
        config.levelTitle="Chapter I · The Rose Planet";
        config.chapterNumber="Chapter I";config.chapterName="The Rose Planet";
        config.prince=new LevelUIConfig.Traveller{displayName="Prince",accent=new Color(.95f,.76f,.31f),
            portrait=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/prince.png"),
            controls=new[]{Control("Move","move"),Control("Jump","jump · hold to glide"),Control("Interact","lever")}};
        config.fox=new LevelUIConfig.Traveller{displayName="Fox",accent=new Color(.94f,.54f,.24f),
            portrait=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/fox.png"),
            controls=new[]{Control("Move","move"),Control("Jump","jump · again in air"),Control("Special 1","pull rope")}};
        // Level01 teaches through key bubbles at each mechanism instead of a top hint banner (one slot per segment).
        config.sectionHints=new[]{"","","","",""};
        config.waiting="Waiting for both travellers...";
        config.welcome="Two travellers, one journey. Neither can finish it alone.";
        config.checkpointSaved="Checkpoint saved · both travellers together";
        config.returned="Back at the checkpoint. This section has been restored.";
        config.regroup="Backspace: regroup";
        config.ending="The rose was waiting for them.";
        config.sharedNotes=new[]{"Backspace: regroup at the last checkpoint","Esc: pause"};
        config.introFooter="Start walking when you're both ready  ·  Enter to close";
        config.mainMenuScene="MainMenu";
        config.credits="Music: Childhood, Moonlight, Amberlight — Scott Buckley\nCC BY 4.0 · www.scottbuckley.com.au\ncreativecommons.org/licenses/by/4.0/ · Playback fades applied";
        EditorUtility.SetDirty(config);AssetDatabase.SaveAssets();return config;
    }
    static LevelUIConfig.Control Control(string action,string label)=>new LevelUIConfig.Control{action=action,label=label};
    // Swaps the HUD in the open Level01 scene without regenerating segments, art or audio.
    [MenuItem("Tools/Little Prince/Level01/Install Level HUD")]
    public static void InstallHUD()
    {
        var session=UnityEngine.Object.FindFirstObjectByType<Level01Session>();
        if(session==null){Debug.LogError("Open Level01 before installing the HUD.");return;}
        foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(canvas!=null && canvas.transform.parent==null && (canvas.name.StartsWith("UI · ")))UnityEngine.Object.DestroyImmediate(canvas.gameObject);
        UI(session);
        var music=UnityEngine.Object.FindFirstObjectByType<Level01Music>();
        if(music!=null){music.credits=session.hud.credits;music.credits.text=session.ui.credits;EditorUtility.SetDirty(music);}
        EditorUtility.SetDirty(session);
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        EditorSceneManager.SaveScene(session.gameObject.scene);
        Debug.Log("Level01 HUD installed.");
    }
    static void ConfigureIntro()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Intro.unity",OpenSceneMode.Additive);
        foreach(var root in scene.GetRootGameObjects()) foreach(var intro in root.GetComponentsInChildren<IntroCutscene>(true))
        { var serial=new SerializedObject(intro);serial.FindProperty("nextScene").stringValue="Level01";serial.ApplyModifiedPropertiesWithoutUndo(); }
        EditorSceneManager.SaveScene(scene);EditorSceneManager.CloseScene(scene,true);
    }
    // Adds plate role markers and the corrected door aperture to the saved segment prefabs, without regenerating the level.
    [MenuItem("Tools/Little Prince/Level01/Upgrade Plates And Doors")]
    public static void UpgradePlatesAndDoors()
    {
        int plates=0,doors=0;
        foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{Root+"/Segments"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            var contents=PrefabUtility.LoadPrefabContents(path);
            foreach(var plate in contents.GetComponentsInChildren<RolePressurePlate>(true)){Level01Artwork.RoleMarker(plate);plates++;}
            foreach(var aperture in contents.GetComponentsInChildren<DoorAperture>(true)){aperture.height=Level01Artwork.DoorApertureHeight;doors++;}
            PrefabUtility.SaveAsPrefabAsset(contents,path);PrefabUtility.UnloadPrefabContents(contents);
        }
        Debug.Log("Level01: marked "+plates+" plates, refitted "+doors+" door apertures.");
    }
    [MenuItem("Tools/Little Prince/Level01/Validate")]
    public static void ValidateMenu() { Debug.Log(Validate()); }
    public static string Validate()
    {
        int missing=0, mechanisms=0;
        foreach(var path in AssetDatabase.FindAssets("t:Prefab",new[]{Root}))
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(path));
            foreach(var transform in prefab.GetComponentsInChildren<Transform>(true)) missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
            mechanisms+=prefab.GetComponentsInChildren<MechanismSignal>(true).Length;
        }
        return names.Length+" segments / "+names.Length+" checkpoints / "+mechanisms+" signals / missing scripts: "+missing;
    }
}
