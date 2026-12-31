using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using LittlePrince.Level01;
using LittlePrince.Level02;
using LittlePrince.UI;

// Adds a new journey to the open Level02 scene, preserving the existing Level01 and old segments.
public static class Level02JourneyBuilder
{
    const string Root = "Assets/Levels/Level02";
    static Transform room;
    static Material ground, clipped;
    static readonly float[] Starts = { 0, 60, 120, 180, 240 };
    static readonly string[] Names = { "Journey_01_Dune", "Journey_02_Stone", "01_Desert_Gate", "Journey_04_Wind", "Journey_05_Sundials" };

    [MenuItem("Tools/Little Prince/Level02/Build Desert Journey")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode first.");
        if (SceneManager.GetActiveScene().path != Root + "/Scenes/Level02.unity") throw new InvalidOperationException("Open Level02 first.");
        var session = UnityEngine.Object.FindFirstObjectByType<Level01Session>();
        if (session == null || session.segments == null || session.segments.Length != 3) throw new InvalidOperationException("Expected the original three-segment Level02 scene.");
        ground=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Data/DesertUnifiedGround.mat");
        clipped=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Data/DoorClipped.mat");
        if(ground==null || clipped==null) throw new InvalidOperationException("Existing desert materials are missing.");
        foreach(var name in new[]{"Stone","Windmill","ClothBridge","Sundial","SandMound","Pyramid","WindmillBody","WindmillRotor"}) Import(name);
        ImportRotor();
        var world=session.segments[0].transform.parent;
        var prefabs=new GameObject[5]; var placed=new GameObject[5];
        for(int i=0;i<5;i++)
        {
            if(i==2)
            {
                prefabs[i]=session.segmentPrefabs[0]; placed[i]=session.segments[0];
                placed[i].transform.position=Vector3.right*Starts[i];
                continue;
            }
            var instance=new GameObject(Names[i]); room=instance.transform;
            if(i==0) Dune(); else if(i==1) Stone(); else if(i==3) Wind(); else Sundials();
            string path=Root+"/Segments/"+Names[i]+".prefab";
            prefabs[i]=PrefabUtility.SaveAsPrefabAsset(instance,path);
            UnityEngine.Object.DestroyImmediate(instance);
            placed[i]=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[i]);
            placed[i].transform.SetParent(world,false); placed[i].transform.localPosition=Vector3.right*Starts[i];
        }
        // Retain unused original segments and their scene-level overrides, without leaving them active.
        var backup=new GameObject("Previous desert layout (preserved)");backup.transform.SetParent(world,false);
        for(int i=1;i<session.segments.Length;i++)session.segments[i].transform.SetParent(backup.transform,true);
        backup.SetActive(false);
        session.segments=placed; session.segmentPrefabs=prefabs;
        session.checkpoints=new[]{new Vector2(6,0),new Vector2(64,0),new Vector2(124,0),new Vector2(184,0),new Vector2(244,0)};
        session.checkpointSegments=new[]{0,1,2,3,4};
        EnsureCheckpointFlags(session);
        Level02PyramidEntranceBuilder.ConfigureEnding(session);
        string configPath=Root+"/Data/Level02JourneyUI.asset";
        var config=AssetDatabase.LoadAssetAtPath<LevelUIConfig>(configPath);
        if(config==null){config=UnityEngine.Object.Instantiate(session.ui);AssetDatabase.CreateAsset(config,configPath);}
        config.sectionHints=new[]{
            "Fox: stand on Prince, then double-jump to the paw plate. Prince: climb the ramp.",
            "Push the stone into the pit together. Climb onto it. Prince: hold jump to glide. Fox: double-jump to the far bank.",
            "Prince: press E to dig the sand. Fox: hold the paw plate. Prince: pull the lever past the gate.",
            "Hold E or J at the windmill. Your partner crosses to secure the bridge.",
            "Prince: hold E at the left sundial. Fox: hold J at the right sundial."};
        EditorUtility.SetDirty(config); session.ui=config; session.hud.config=config;
        EditorUtility.SetDirty(session);EditorUtility.SetDirty(session.hud);
        PrefabUtility.RecordPrefabInstancePropertyModifications(session.hud);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(SceneManager.GetActiveScene()))throw new InvalidOperationException("Could not save Level02 scene.");
        AddDetails();
        Debug.Log("Level02 desert journey installed; the previous layout is preserved inactive.");
    }
    public static void EnsureCheckpointFlags(Level01Session session)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Components/CheckpointFlag.prefab");
        if(prefab==null)throw new InvalidOperationException("Missing Level02 checkpoint flag prefab.");
        for(int i=0;i<session.checkpoints.Length;i++)
        {
            var marker=session.GetComponentsInChildren<CheckpointBeacon>(true).FirstOrDefault(x=>x.number==i);
            if(marker==null)
            {
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,session.transform);
                obj.name="CP"+i+" · both travellers raise the flag";
                marker=obj.GetComponent<CheckpointBeacon>();
            }
            marker.session=session;marker.number=i;
            marker.transform.position=session.checkpoints[i];
            PrefabUtility.RecordPrefabInstancePropertyModifications(marker);
            PrefabUtility.RecordPrefabInstancePropertyModifications(marker.transform);
        }
    }
    static void Import(string name)
    {
        string path=Root+"/Art/Journey/"+name+".png";AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path); if(imp==null)throw new InvalidOperationException("Missing art "+path);
        imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.spritePixelsPerUnit=100;
        var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,0);imp.SetTextureSettings(settings);
        imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.mipmapEnabled=false;imp.alphaIsTransparency=true;imp.SaveAndReimport();
    }
    static SpriteRenderer Art(Transform parent,string name,float width,int order,bool generated=true)
    {
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+(generated?"/Art/Journey/":"/Art/Source/")+name+".png");
        if(sprite==null)throw new InvalidOperationException("Missing sprite "+name);
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);float scale=width/sprite.bounds.size.x;obj.transform.localScale=new Vector3(scale,scale,1);
        var r=obj.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;
        Level02SandContact.Configure(obj.transform);return r;
    }
    static void Ground(float left,float right)
    {
        var obj=new GameObject("Sandstone ground");obj.transform.SetParent(room,false);obj.layer=6;
        var box=obj.AddComponent<BoxCollider2D>();box.size=new Vector2(right-left,4);box.offset=new Vector2((left+right)*.5f,-2);
        var fill=GameObject.CreatePrimitive(PrimitiveType.Quad);fill.name="Unified sandstone";UnityEngine.Object.DestroyImmediate(fill.GetComponent<MeshCollider>());
        fill.transform.SetParent(obj.transform,false);fill.transform.localPosition=new Vector3(box.offset.x,-19.75f,0);fill.transform.localScale=new Vector3(box.size.x,40.5f,1);
        var r=fill.GetComponent<MeshRenderer>();r.sharedMaterial=ground;r.sortingOrder=0;
    }
    static GameObject Solid(string name,float x,float y,float width,float height)
    {
        var obj=new GameObject(name);obj.transform.SetParent(room,false);obj.transform.localPosition=new Vector3(x,y,0);obj.layer=6;
        var box=obj.AddComponent<BoxCollider2D>();box.size=new Vector2(width,height);box.offset=Vector2.up*height*.5f;return obj;
    }
    static void Rescue(float left,float right)
    {
        var obj=new GameObject("Quicksand returns to checkpoint");obj.transform.SetParent(room,false);obj.transform.localPosition=new Vector3((left+right)*.5f,-3,0);
        var c=obj.AddComponent<BoxCollider2D>();c.size=new Vector2(right-left,1);c.isTrigger=true;obj.AddComponent<DesertQuicksand>();
    }
    static RolePressurePlate Plate(bool prince,float x,float y)
    {
        var obj=new GameObject(prince?"Prince footprint plate":"Fox paw plate");obj.transform.SetParent(room,false);obj.transform.localPosition=new Vector3(x,y,0);obj.layer=6;
        var plate=obj.AddComponent<RolePressurePlate>();plate.role=prince?CharacterRole.Prince:CharacterRole.Fox;plate.depression=.08f;
        var trigger=obj.GetComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(2.4f,1.4f);trigger.offset=Vector2.up*.65f;
        var render=Art(obj.transform,prince?"PrincePlate":"FoxPlate",2.6f,22,false);plate.tread=render.transform;Level01Artwork.RoleMarker(plate);return plate;
    }
    static void Shelf(float x,float y,float width)
    {
        var shelf=Solid("Floating sandstone shelf",x,y-.3f,width,.3f);
        var r=Art(shelf.transform,"FloatingPlatform",width,2,false);r.transform.localPosition=Vector3.up*(.3f+.18f*r.transform.localScale.y);
    }
    public static void OneWay(BoxCollider2D box)
    {
        box.usedByEffector=true;
        var effector=box.gameObject.AddComponent<PlatformEffector2D>();effector.useOneWay=true;effector.surfaceArc=160;effector.useSideFriction=false;effector.useSideBounce=false;
    }
    static void Dune()
    {
        Ground(-8,60);
        var mound=Solid("High dune",29.5f,0,5,6.4f);var visual=Art(mound.transform,"Stone",5,4);visual.transform.localScale=new Vector3(visual.transform.localScale.x,visual.transform.localScale.y*1.05f*6.4f/4.5f,1);
        var sand=Art(room,"SandMound",10,3);sand.gameObject.name="Dune sand";sand.transform.localPosition=Vector3.right*29.5f;
        var plate=Plate(false,29.5f,6.4f);
        var ramp=new GameObject("Sandy ramp");ramp.transform.SetParent(room,false);ramp.transform.localPosition=new Vector3(18.125f,3.35f,0);ramp.transform.localRotation=Quaternion.Euler(0,0,19.65f);ramp.layer=6;
        var box=ramp.AddComponent<BoxCollider2D>();box.size=new Vector2(19.35f,.35f);box.offset=Vector2.down*.175f;
        // The Prince waits under the ramp to boost Fox, so it must be passable from below.
        OneWay(box);
        var art=Art(ramp.transform,"FloatingPlatform",19.35f,5,false);art.transform.localPosition=Vector3.up*(.18f*art.transform.localScale.y);ramp.SetActive(false);
        var barrier=Solid("Dune wind barrier",32.05f,6.4f,.3f,6);
        var puzzle=room.gameObject.AddComponent<DesertDuneAssist>();puzzle.plate=plate;puzzle.ramp=ramp;puzzle.barrier=barrier;puzzle.latchX=28.3f;
    }
    static void Stone()
    {
        Ground(-8,27);Ground(37,60);Rescue(27,37);
        var pitSand=Art(room,"SandMound",10,9);pitSand.gameObject.name="Sand at the bottom of the pit";pitSand.transform.localPosition=new Vector3(32,-3.65f,0);
        Level02PitSandDepth.Configure(room);
        var stone=Solid("Cooperative sandstone block",23f,0,4.5f,4.1f);Art(stone.transform,"Stone",4.5f,8);
        var body=stone.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        var puzzle=room.gameObject.AddComponent<DesertCooperativeStone>();puzzle.stone=body;puzzle.destinationX=32;
        Level02StonePitBuilder.Configure(room);
    }
    static void Wind()
    {
        Ground(-8,26);Ground(42,60);Rescue(26,42);
        var mill=new GameObject("Windmill");mill.transform.SetParent(room,false);mill.transform.localPosition=Vector3.right*21;Art(mill.transform,"WindmillBody",4.3f,8);
        var bridge=Solid("Cloth bridge",34,-.2f,16,.2f);var art=Art(bridge.transform,"ClothBridge",16,5);art.transform.localPosition=new Vector3(0,-2.9f,0);bridge.SetActive(false);
        var puzzle=room.gameObject.AddComponent<DesertWindBridge>();puzzle.bridge=bridge;puzzle.mill=mill.transform;puzzle.millX=21;puzzle.farX=42.5f;ConfigureWindmill(room);Level02WindFoundation.Configure(room);
    }
    static void Sundials()
    {
        Ground(-8,60);
        Solid("Journey end boundary",56.4f,0,.4f,8);
        var pyramid=Art(room,"Pyramid",11,2);pyramid.gameObject.name="Pyramid entrance";pyramid.transform.localPosition=Vector3.right*43;
        var controller=room.gameObject.AddComponent<DesertSundial>();controller.princeX=25;controller.foxX=31;
        controller.princeDial=Art(room,"Sundial",3.5f,8);controller.princeDial.transform.localPosition=Vector3.right*25;
        controller.foxDial=Art(room,"Sundial",3.5f,8);controller.foxDial.transform.localPosition=Vector3.right*31;
        var progress=new GameObject("Sundial alignment progress");progress.transform.SetParent(room,false);progress.transform.localPosition=new Vector3(28,3.7f,0);
        string materialPath=Root+"/Data/DesertProgress.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null){material=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(material,materialPath);}
        var line=progress.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=2;line.startWidth=line.endWidth=.15f;line.sharedMaterial=material;line.startColor=line.endColor=new Color(1,.78f,.25f,1);line.sortingOrder=25;controller.progress=line;
        Level02PyramidEntranceBuilder.Configure(room);
    }
    [MenuItem("Tools/Little Prince/Level02/Add Desert Journey Details")]
    public static void AddDetails()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop play mode first.");
        var session=UnityEngine.Object.FindFirstObjectByType<Level01Session>();
        if(session==null || session.segments.Length!=5)throw new InvalidOperationException("The desert journey is not open.");
        Import("SandMound");Import("Pyramid");Import("WindmillBody");Import("WindmillRotor");ImportRotor();
        var gateSegment=session.segments[2];
        if(gateSegment.GetComponent<DesertBuriedPlate>()==null)
        {
            PrefabUtility.UnpackPrefabInstance(gateSegment,PrefabUnpackMode.OutermostRoot,InteractionMode.AutomatedAction);
            room=gateSegment.transform;var plate=gateSegment.GetComponentInChildren<RolePressurePlate>();
            var mound=Art(room,"SandMound",3.6f,24);mound.gameObject.name="Sand covering the paw plate";mound.transform.localPosition=plate.transform.localPosition;
            var buried=gateSegment.AddComponent<DesertBuriedPlate>();buried.plate=plate;buried.mound=mound.gameObject;
            Level02SandContact.Configure(room);
            // Fox's plate lets Prince through; Prince's lever beyond the gate holds it open for Fox.
            var gate=gateSegment.GetComponentInChildren<RisingStoneDoor>();var lever=gateSegment.GetComponentInChildren<PrinceLever>(true);
            if(gate!=null&&lever!=null){lever.gameObject.SetActive(true);gate.sources=new MechanismSignal[]{plate,lever};gate.rule=SignalRule.Any;}
            var saved=PrefabUtility.SaveAsPrefabAssetAndConnect(gateSegment,Root+"/Segments/Journey_03_BuriedGate.prefab",InteractionMode.AutomatedAction);
            session.segmentPrefabs[2]=saved;
        }
        string[] paths={Root+"/Segments/Journey_01_Dune.prefab",Root+"/Segments/Journey_04_Wind.prefab",Root+"/Segments/Journey_05_Sundials.prefab"};
        foreach(var path in paths)
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                room=root.transform;
                if(path.Contains("01_Dune") && room.Find("Dune sand")==null){var a=Art(room,"SandMound",10,3);a.gameObject.name="Dune sand";a.transform.localPosition=Vector3.right*29.5f;}
                if(path.Contains("04_Wind"))ConfigureWindmill(room);
                if(path.Contains("05_Sundials") && room.Find("Pyramid entrance")==null){var a=Art(room,"Pyramid",11,2);a.gameObject.name="Pyramid entrance";a.transform.localPosition=Vector3.right*43;}
                if(path.Contains("05_Sundials"))Level02PyramidEntranceBuilder.Configure(room);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        Level02PyramidEntranceBuilder.ConfigureEnding(session);
        session.ui.sectionHints[2]="Prince: press E to dig the sand. Fox: hold the paw plate. Prince: pull the lever past the gate.";
        EditorUtility.SetDirty(session.ui);EditorUtility.SetDirty(session);AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Level02CliffEdges.Apply();
    }
    static void ImportRotor()
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(Root+"/Art/Journey/WindmillRotor.png");
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Center;importer.SetTextureSettings(settings);importer.SaveAndReimport();
    }
    static void ConfigureWindmill(Transform root)
    {
        var mill=root.Find("Windmill");var wind=root.GetComponent<DesertWindBridge>();
        var body=mill.GetComponentInChildren<SpriteRenderer>();body.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/Journey/WindmillBody.png");
        float bodyScale=4.3f/body.sprite.bounds.size.x;body.transform.localScale=new Vector3(bodyScale,bodyScale,1);body.gameObject.name="Windmill body";
        var rotor=mill.Find("Windmill rotor");
        if(rotor==null){var obj=new GameObject("Windmill rotor");rotor=obj.transform;rotor.SetParent(mill,false);obj.AddComponent<SpriteRenderer>();}
        rotor.localPosition=new Vector3(0,4.2f,0);var render=rotor.GetComponent<SpriteRenderer>();render.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/Journey/WindmillRotor.png");render.sortingOrder=9;
        float scale=5.4f/render.sprite.bounds.size.x;rotor.localScale=new Vector3(scale,scale,1);
        wind.mill=mill;wind.sails=rotor;
    }
}
