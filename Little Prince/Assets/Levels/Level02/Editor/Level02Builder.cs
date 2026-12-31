using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Video;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using LittlePrince.Level01;
using LittlePrince.UI;
using LittlePrince.Level02;

public static class Level02Builder
{
    const string Root = "Assets/Levels/Level02";
    const string ScenePath = Root + "/Scenes/Level02.unity";
    static readonly string[] Names = { "01_Desert_Gate", "02_Plate_Relay", "03_Desert_Path" };
    static readonly float[] Starts = { 0, 60, 120 };
    static Transform room;
    static Material clipped, groundFill;

    [MenuItem("Tools/Little Prince/Level02/Build Desert Level")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before building Level02.");
        if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene before building Level02.");
        foreach (var folder in new[] { "Scenes", "Segments", "Data" }) Directory.CreateDirectory(Root + "/" + folder);
        AssetDatabase.Refresh();
        foreach (var name in new[] { "Ground", "FloatingPlatform", "Platform", "PrincePlate", "FoxPlate", "DoorFrame", "DoorFrameBack", "DoorFrameFront", "DoorPanel", "Lever" })
            ImportSprite(name, name == "Ground" || name == "FloatingPlatform" || name == "Platform" ? new Vector2(.5f, 1) : new Vector2(.5f, 0));
        var path=Root+"/Data/DoorClipped.mat";
        clipped=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(clipped==null) { clipped=new Material(Shader.Find("LittlePrince/ReferenceSprites")); AssetDatabase.CreateAsset(clipped,path); }
        PrepareGroundMaterial();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var world=new GameObject("Level02 · The Desert Planet");
        var session=new GameObject("Systems · Travellers / Checkpoints / Story").AddComponent<Level01Session>();
        session.showControlsIntro=false;
        session.princePrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Levels/Level01/Characters/Prince_Level01.prefab");
        session.foxPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Levels/Level01/Characters/Fox_Level01.prefab");
        session.checkpoints=new[]{new Vector2(6,0),new Vector2(64,0),new Vector2(124,0)};
        session.checkpointSegments=new[]{0,1,2};
        Level02JourneyBuilder.EnsureCheckpointFlags(session);
        session.segmentPrefabs=new GameObject[3];session.segments=new GameObject[3];
        for(int i=0;i<3;i++)
        {
            var segment=new GameObject(Names[i]);room=segment.transform;
            if(i==0) First(); else if(i==1) Second(); else Third();
            var prefab=PrefabUtility.SaveAsPrefabAsset(segment,Root+"/Segments/"+Names[i]+".prefab");
            UnityEngine.Object.DestroyImmediate(segment);
            var placed=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            placed.transform.SetParent(world.transform);placed.transform.position=Vector3.right*Starts[i];
            session.segmentPrefabs[i]=prefab;session.segments[i]=placed;
        }
        var cameraObj=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));cameraObj.tag="MainCamera";
        var cam=cameraObj.GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=6.5f;cam.clearFlags=CameraClearFlags.SolidColor;
        cameraObj.transform.position=new Vector3(6,2.6f,-10);cameraObj.AddComponent<Level01Camera>().session=session;
        var background=new GameObject("Desert sky · video loop").AddComponent<DesertBackdrop>();
        background.view=cam;background.clip=AssetDatabase.LoadAssetAtPath<VideoClip>(Root+"/Background/DesertLoop.mp4");
        background.backdropShader=Shader.Find("Unlit/Texture");
        background.fallback=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Background/DesertStill.png");
        var config=AssetDatabase.LoadAssetAtPath<LevelUIConfig>(Root+"/Data/Level02UI.asset");
        if(config==null)
        {
            config=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<LevelUIConfig>("Assets/Levels/Level01/Data/Level01UI.asset"));
            AssetDatabase.CreateAsset(config,Root+"/Data/Level02UI.asset");
        }
        config.levelTitle="Chapter II · The Desert Planet";config.chapterNumber="Chapter II";config.chapterName="The Desert Planet";
        config.welcome="A new planet. The journey continues together.";
        config.sectionHints=new[]{
            "Fox: hold the paw plate while Prince crosses and pulls the lever.",
            "Prince: hold the footprint plate. Fox: cross and hold the far paw plate.",
            "The desert path is safer when you travel together."};
        config.ending="Together, they cross the desert.";EditorUtility.SetDirty(config);session.ui=config;
        var hud=(GameObject)PrefabUtility.InstantiatePrefab(LevelHUDBuilder.Prefab());hud.name="UI · Level HUD (shared prefab)";
        session.hud=hud.GetComponent<LevelHUD>();session.hud.config=config;PrefabUtility.RecordPrefabInstancePropertyModifications(session.hud);
        var focus=new GameObject("Desert journey end");focus.transform.position=new Vector3(171,0,0);session.storyFocus=focus.transform;session.meetingRadius=2.5f;
        EditorSceneManager.SaveScene(scene,ScenePath);
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        var scenes=EditorBuildSettings.scenes.ToList();
        if(!scenes.Any(s=>s.path==ScenePath))scenes.Add(new EditorBuildSettingsScene(ScenePath,true));
        else foreach(var s in scenes.Where(s=>s.path==ScenePath))s.enabled=true;
        EditorBuildSettings.scenes=scenes.ToArray();
        var first=EditorSceneManager.OpenScene("Assets/Levels/Level01/Scenes/Level01.unity",OpenSceneMode.Single);
        var firstSession=UnityEngine.Object.FindFirstObjectByType<Level01Session>();
        if(firstSession==null)throw new InvalidOperationException("Level01 session missing; transition was not connected.");
        firstSession.nextScene="Level02";EditorUtility.SetDirty(firstSession);EditorSceneManager.MarkSceneDirty(first);EditorSceneManager.SaveScene(first);
        EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        Debug.Log("Level02 built and connected to Level01.");
    }
    static void ImportSprite(string name,Vector2 pivot)
    {
        string path=Root+"/Art/Source/"+name+".png";AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
        imp.spritePixelsPerUnit=100;var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);
        settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=pivot;imp.SetTextureSettings(settings);
        imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.mipmapEnabled=false;imp.SaveAndReimport();
    }
    static SpriteRenderer Art(Transform parent,string name,float width,int order)
    {
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Art/Source/"+name+".png");
        if(sprite==null)throw new InvalidOperationException("Missing sprite "+name);
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);
        float scale=width/sprite.bounds.size.x;obj.transform.localScale=new Vector3(scale,scale,1);
        var r=obj.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;
        Level02SandContact.Configure(obj.transform);return r;
    }
    static void Ground(float left,float right)
    {
        var ground=new GameObject("Sandstone ground");ground.transform.SetParent(room,false);ground.layer=6;
        var box=ground.AddComponent<BoxCollider2D>();box.size=new Vector2(right-left,4);box.offset=new Vector2((left+right)/2,-2);
        InstallGroundVisuals(ground);
    }
    static void Shelf(float x,float y,float width)
    {
        var shelf=new GameObject("Floating sandstone shelf");shelf.transform.SetParent(room,false);shelf.transform.localPosition=new Vector3(x,y,0);shelf.layer=6;
        var box=shelf.AddComponent<BoxCollider2D>();box.size=new Vector2(width,.3f);box.offset=Vector2.down*.15f;
        var art=Art(shelf.transform,"FloatingPlatform",width,2);
        art.transform.localPosition=Vector3.up*(.18f*art.transform.localScale.y);
    }
    static void PrepareGroundMaterial()
    {
        const string texturePath=Root+"/Art/Source/GroundUnified.png";
        AssetDatabase.ImportAsset(texturePath);
        var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);
        if(importer==null)throw new InvalidOperationException("The generated continuous ground image is missing.");
        importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
        importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.maxTextureSize=4096;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
        string path=Root+"/Data/DesertUnifiedGround.mat";
        groundFill=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(groundFill==null)
        {
            var shader=Shader.Find("LittlePrince/DesertUnifiedGround");
            if(shader==null)throw new InvalidOperationException("Desert ground fill shader is missing.");
            groundFill=new Material(shader);AssetDatabase.CreateAsset(groundFill,path);
        }
        groundFill.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        EditorUtility.SetDirty(groundFill);
    }
    static void InstallGroundVisuals(GameObject ground)
    {
        var box=ground.GetComponent<BoxCollider2D>();
        foreach(var tile in ground.GetComponentsInChildren<SpriteRenderer>(true).Where(r=>r.name=="Ground"))tile.gameObject.SetActive(false);
        var oldClip=ground.GetComponent<DesertGroundVisual>();if(oldClip!=null)oldClip.enabled=false;
        var oldFill=ground.transform.Find("Deep sandstone fill");if(oldFill!=null)oldFill.gameObject.SetActive(false);
        var fill=ground.transform.Find("Unified sandstone");
        if(fill==null)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Quad);obj.name="Unified sandstone";
            UnityEngine.Object.DestroyImmediate(obj.GetComponent<MeshCollider>());
            fill=obj.transform;fill.SetParent(ground.transform,false);
        }
        // Match each physical span, leaving gaps open, and cover the widest camera zoom.
        fill.localPosition=new Vector3(box.offset.x,-19.75f,0);fill.localScale=new Vector3(box.size.x,40.5f,1);
        var renderer=fill.GetComponent<MeshRenderer>();renderer.sharedMaterial=groundFill;renderer.sortingOrder=0;
    }
    [MenuItem("Tools/Little Prince/Level02/Align And Extend Ground")]
    public static void UpgradeGround()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before upgrading Level02 terrain.");
        AssetDatabase.Refresh();
        clipped=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Data/DoorClipped.mat");
        if(clipped==null)throw new InvalidOperationException("The existing clipping material is missing.");
        PrepareGroundMaterial();
        foreach(var name in Names)
        {
            string path=Root+"/Segments/"+name+".prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach(Transform child in root.transform)
                {
                    if(child.name=="Sandstone ground")InstallGroundVisuals(child.gameObject);
                    if(child.name=="Floating sandstone shelf")
                    {
                        var sprite=child.GetComponentInChildren<SpriteRenderer>();
                        if(sprite!=null){var p=sprite.transform.localPosition;p.y=.18f*sprite.transform.localScale.y;sprite.transform.localPosition=p;}
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Level02 ground visuals aligned and extended.");
    }
    static RolePressurePlate Plate(bool prince,float x)
    {
        var obj=new GameObject(prince?"Prince footprint plate":"Fox paw plate");obj.transform.SetParent(room,false);obj.transform.localPosition=Vector3.right*x;obj.layer=6;
        var plate=obj.AddComponent<RolePressurePlate>();plate.role=prince?CharacterRole.Prince:CharacterRole.Fox;plate.depression=.08f;
        var trigger=obj.GetComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(2.4f,1.4f);trigger.offset=Vector2.up*.65f;
        var render=Art(obj.transform,prince?"PrincePlate":"FoxPlate",2.6f,22);plate.tread=render.transform;
        Level01Artwork.RoleMarker(plate);return plate;
    }
    static PrinceLever Lever(float x)
    {
        var obj=new GameObject("Prince lever");obj.transform.SetParent(room,false);obj.transform.localPosition=Vector3.right*x;
        var lever=obj.AddComponent<PrinceLever>();lever.interactionDistance=2.8f;
        Art(obj.transform,"Lever",2.4f,22);
        var trigger=obj.AddComponent<CircleCollider2D>();trigger.isTrigger=true;trigger.radius=1.4f;trigger.offset=Vector2.up*.6f;return lever;
    }
    static void Door(float x,params MechanismSignal[] signals)
    {
        var obj=new GameObject("Sandstone gate");obj.transform.SetParent(room,false);obj.transform.localPosition=Vector3.right*x;
        var door=obj.AddComponent<RisingStoneDoor>();door.sources=signals;door.rule=SignalRule.Any;door.openHeight=4.35f;door.speed=7;door.jumpBarrierTop=9;
        // Like Level01's gate: the left half of the arch is the near pillar, drawn over the travellers.
        Art(obj.transform,"DoorFrameBack",5.5f,23);Art(obj.transform,"DoorFrameFront",5.5f,60).sortingLayerName="Player";
        var slab=new GameObject("Moving door panel");slab.transform.SetParent(obj.transform,false);slab.layer=6;
        var body=slab.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        var box=slab.AddComponent<BoxCollider2D>();box.size=new Vector2(2.5f,4.9f);box.offset=Vector2.up*2.45f;door.slab=body;
        var render=Art(slab.transform,"DoorPanel",5.5f,21);render.sharedMaterial=clipped;
        var aperture=obj.AddComponent<DoorAperture>();aperture.slab=render;aperture.height=3.55f;
    }
    static void First()
    {
        Ground(-8,60);var fox=Plate(false,27);var lever=Lever(48);Door(38,fox,lever);
    }
    static void Second()
    {
        Ground(0,18);Ground(21.2f,60);Shelf(19.6f,-1.25f,2.6f);
        var prince=Plate(true,29);var fox=Plate(false,49);Door(39,prince,fox);
    }
    static void Third()
    {
        Ground(0,58);Shelf(19,2.5f,5);Shelf(30,3.2f,5);
    }
}
