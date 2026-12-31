using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using LittlePrince.Level01;

// Dedicated component geometry preserves source pixel density; no component Transform is resized.
public static class Level01Artwork
{
    const string Root="Assets/Levels/Level01/ArtV2";
    // Door-matched art (ArtDesign/export_unity.py); coordinates below come from ArtV3/art.json.
    const string V3="Assets/Levels/Level01/ArtV3";
    const float TerrainPixels=228;                       // one art pixel = 6 texels, the same world size as the door's
    struct Strip { public int walk, cap, seam, tile; }
    static readonly Strip GroundStrip=new Strip{walk=54,cap=240,seam=108,tile=900};
    static readonly Strip FloatingStrip=new Strip{walk=60,cap=204,seam=108,tile=900};
    static readonly Strip BeamStrip=new Strip{walk=30,cap=204,seam=108,tile=720};       // bridge: one continuous moon-rock beam
    static readonly Vector2 BridgeAxle=new Vector2(119.05f,119.45f);
    const float DoorPixels=190; const string DoorSlabKey="door_leaves_00"; static readonly Vector2 DoorOrigin=new Vector2(570,1271);
    // Lever art is at the ground's art-pixel size (1 texel = 1/38 unit); origin is 3 px below the base so the ground's surface band hides its foot.
    // The handle is drawn pre-turned in LeverFrames steps from 0 to LeverPullAngle (pixel-aligned, see ArtDesign/lever_frames.py);
    // LeverHub is the wheel's centre in the base, HandlePivot the same point in each handle frame.
    const float LeverPixels=38; const int LeverFrames=5; const float LeverPullAngle=-35;
    static readonly Vector2 LeverOrigin=new Vector2(19.5f,46), LeverHub=new Vector2(19,27), HandlePivot=new Vector2(-2,27);
    const float FlagPixels=750; static readonly Vector2 FlagOrigin=new Vector2(420,1403);
    // Ground lips: same-place ground surface drawn again over a component's feet; pivot = component origin in texels from the top-left.
    static readonly System.Collections.Generic.Dictionary<string,Vector2> LipPivots=new System.Collections.Generic.Dictionary<string,Vector2>{
        {"door_back",new Vector2(-171f,82.2f)},{"door_front",new Vector2(775.2f,82.2f)},{"lever",new Vector2(228f,55.2f)},{"plate",new Vector2(399f,45.2f)},{"flag",new Vector2(155.04f,45.2f)}};
    static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
    static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
    static readonly Dictionary<string,GameObject> terrain=new Dictionary<string,GameObject>();
    static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    static Material ropeMaterial;
    // The arch opening's apex: a rising slab is clipped here so it vanishes into the stone instead of poking out above the arch.
    public const float DoorApertureHeight=(1271f-333f)/190f;

    public static void Prepare()
    {
        textures.Clear();materials.Clear();terrain.Clear();meshes.Clear();ropeMaterial=null;
        Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Components");AssetDatabase.Refresh();
        var keys=new System.Collections.Generic.List<string>{"ground","fill","floating","cliff","bridge_beam","bridge_hinge","door_frame_back","door_frame_front","lever_base","prince-plate","fox-plate","checkpoint"};
        keys.Add(DoorSlabKey);
        for(int i=0;i<LeverFrames;i++)keys.Add("lever_handle_"+i.ToString("00"));
        foreach(var key in keys.Concat(new[]{"bridge","rope-ring"}))
        {
            string folder=keys.Contains(key)?V3:Root, path=folder+"/"+key+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;
            importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.maxTextureSize=4096;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;
            importer.wrapMode=key=="fill"?TextureWrapMode.Repeat:TextureWrapMode.Clamp;importer.SaveAndReimport();
            textures[key]=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/"+key+".mat");
            if(material==null){material=new Material(Shader.Find("LittlePrince/ReferenceSprites"));AssetDatabase.CreateAsset(material,folder+"/"+key+".mat");}
            material.SetTexture("_MainTex",textures[key]);material.SetVector("_ClipRect",new Vector4(-100000,-100000,100000,100000));
            material.SetFloat("_WorldFill",key=="fill"?1:0);material.SetFloat("_FillPixels",TerrainPixels);
            EditorUtility.SetDirty(material);materials[key]=material;
        }
        foreach(var name in LipPivots.Keys)ImportOverlay(V3+"/lip_"+name+".png",TerrainPixels);
        ImportOverlay(V3+"/door_shadow.png",DoorPixels);ImportOverlay(V3+"/flag_shadow.png",FlagPixels);
        ImportOverlay(V3+"/prince-plate_shadow.png",PlatePixels(true));ImportOverlay(V3+"/fox-plate_shadow.png",PlatePixels(false));
        BuildRopeMaterial();
    }
    static void BuildRopeMaterial()
    {
        const string texturePath=Root+"/rope.png";
        if(!File.Exists(texturePath))
        {
            const int width=96,height=16;var texture=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
            for(int x=0;x<width;x++)
                for(int y=0;y<height;y++)
                {
                    float centre=7.5f+Mathf.Sin(x*.22f)*.55f;float distance=Mathf.Abs(y-centre);Color pixel=new Color(0,0,0,0);
                    if(distance<5.2f)
                    {
                        int braid=(x+y*2)%12;pixel=distance>4.2f?new Color(.22f,.12f,.09f,.9f):new Color(.34f,.19f,.13f,1);
                        if(braid<3)pixel=new Color(.58f,.36f,.22f,1);else if(braid>8)pixel=new Color(.20f,.11f,.10f,1);
                        int vine=(x+y*3+4)%24;
                        if(vine<3 || (x%24>11 && x%24<14 && y>centre))pixel=new Color(.18f,.38f,.16f,1);
                        int knot=x%24;
                        if(knot<3 && distance>2.2f)pixel=new Color(.24f,.16f,.20f,1);
                    }
                    texture.SetPixel(x,y,pixel);
                }
            texture.Apply();File.WriteAllBytes(texturePath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
        }
        AssetDatabase.ImportAsset(texturePath);
        var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Repeat;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/rope.mat");
        if(material==null){material=new Material(Shader.Find("LittlePrince/ReferenceSprites"));AssetDatabase.CreateAsset(material,Root+"/rope.mat");}
        material.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));material.SetVector("_ClipRect",new Vector4(-100000,-100000,100000,100000));EditorUtility.SetDirty(material);ropeMaterial=material;
    }
    public static Material RopeMaterial(){return ropeMaterial;}
    static float PlatePixels(bool prince){return (prince?1869f-303f:1881f-292f)/2.2f;}
    // Shadows and lips are sprites with a bottom-left pivot; Overlay offsets them so their art lines up with the component origin.
    static void ImportOverlay(string path,float pixels)
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=pixels;
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
        settings.spriteAlignment=(int)SpriteAlignment.BottomLeft;settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
        importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=4096;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
    }
    // origin = where the component origin sits in the texture, in texels from the top-left.
    static SpriteRenderer Overlay(Transform parent,string name,string file,float pixels,Vector2 origin,int order,string layer="Default",float verticalScale=1)
    {
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(V3+"/"+file+".png");
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.layer=parent.gameObject.layer;
        obj.transform.localPosition=new Vector3(-origin.x/pixels,-(sprite.texture.height-origin.y)/pixels*verticalScale,0);
        obj.transform.localScale=new Vector3(1,verticalScale,1);
        var renderer=obj.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sortingLayerName=layer;renderer.sortingOrder=order;
        renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/GameComponents/Materials/UnlitSprite.mat");return renderer;
    }
    static SpriteRenderer Lip(Transform parent,string name,string key,int order,string layer="Default")
    { return Overlay(parent,name,"lip_"+key,TerrainPixels,LipPivots[key],order,layer); }
    static T Save<T>(T value,string path) where T:UnityEngine.Object
    {
        var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(existing!=null)
        {
            if(value is Mesh mesh && existing is Mesh target)
            {
                target.Clear();target.indexFormat=mesh.indexFormat;target.vertices=mesh.vertices;target.uv=mesh.uv;target.colors=mesh.colors;target.triangles=mesh.triangles;target.RecalculateBounds();target.UploadMeshData(false);
            }
            else EditorUtility.CopySerialized(value,existing);
            EditorUtility.SetDirty(existing);UnityEngine.Object.DestroyImmediate(value);return existing;
        }
        AssetDatabase.CreateAsset(value,path);return value;
    }
    class Geometry
    {
        public readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();readonly List<Color> colours=new List<Color>();readonly List<int> indices=new List<int>();
        public void Quad(float left,float right,float bottom,float top,Rect pixels,Texture2D texture,float alphaTop=1,float alphaBottom=1)
        { Quad(left,right,bottom,top,pixels,texture,new Color(1,1,1,alphaTop),new Color(1,1,1,alphaBottom)); }
        public void Quad(float left,float right,float bottom,float top,Rect pixels,Texture2D texture,Color colourTop,Color colourBottom)
        {
            int n=vertices.Count;
            vertices.AddRange(new[]{new Vector3(left,bottom),new Vector3(right,bottom),new Vector3(right,top),new Vector3(left,top)});
            uv.AddRange(new[]{new Vector2(pixels.xMin/texture.width,1-pixels.yMax/texture.height),new Vector2(pixels.xMax/texture.width,1-pixels.yMax/texture.height),new Vector2(pixels.xMax/texture.width,1-pixels.yMin/texture.height),new Vector2(pixels.xMin/texture.width,1-pixels.yMin/texture.height)});
            colours.AddRange(new[]{colourBottom,colourBottom,colourTop,colourTop});
            indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        public void Circle(float centerX,float centerY,float radius,Texture2D texture,Color colour,int sides=16)
        {
            int center=vertices.Count;vertices.Add(new Vector3(centerX,centerY));uv.Add(new Vector2(.5f,.5f));colours.Add(colour);
            for(int i=0;i<sides;i++)
            {
                float angle=Mathf.PI*2*i/sides;vertices.Add(new Vector3(centerX+Mathf.Cos(angle)*radius,centerY+Mathf.Sin(angle)*radius));
                uv.Add(new Vector2(.5f,.5f));colours.Add(colour);
            }
            for(int i=0;i<sides;i++){int next=i+1<sides?i+1:0;indices.Add(center);indices.Add(center+1+i);indices.Add(center+1+next);}
        }
        public Mesh Finish(string name)
        {
            var mesh=new Mesh();mesh.name=name;mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colours);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
            return Save(mesh,Root+"/Meshes/"+name+".asset");
        }
    }
    static MeshRenderer Render(Transform parent,string name,string key,Mesh mesh,int order)
    {
        var child=new GameObject(name);child.transform.SetParent(parent,false);
        child.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=child.AddComponent<MeshRenderer>();renderer.sharedMaterial=materials[key];renderer.sortingOrder=order;return renderer;
    }
    static Mesh Part(string name,string key,Rect rect,float pixels,Vector2 origin,Func<float,float,bool> included=null,float verticalScale=1f)
    {
        if(meshes.TryGetValue(name,out var cached))return cached;
        var g=new Geometry();var texture=textures[key];
        if(included==null) g.Quad((rect.xMin-origin.x)/pixels,(rect.xMax-origin.x)/pixels,(origin.y-rect.yMax)/pixels*verticalScale,(origin.y-rect.yMin)/pixels*verticalScale,rect,texture);
        else for(float y=rect.yMin;y<rect.yMax;y+=2)
            for(float x=rect.xMin;x<rect.xMax;)
            {
                if(!included(x+1,y+1)){x+=2;continue;}
                float left=x;while(x<rect.xMax && included(x+1,y+1))x+=2;
                float right=Mathf.Min(x,rect.xMax),bottom=Mathf.Min(y+2,rect.yMax);
                g.Quad((left-origin.x)/pixels,(right-origin.x)/pixels,(origin.y-bottom)/pixels*verticalScale,(origin.y-y)/pixels*verticalScale,Rect.MinMaxRect(left,y,right,bottom),texture);
            }
        var result=g.Finish(name);meshes[name]=result;return result;
    }
    static Material PixelSignalMaterial()
    {
        const string path=Root+"/Components/PressureSignalBlue.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null){material=new Material(Shader.Find("LittlePrince/ReferenceSprites"));AssetDatabase.CreateAsset(material,path);}
        material.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Levels/Level01/Data/Pixel.png"));
        material.SetVector("_ClipRect",new Vector4(-100000,-100000,100000,100000));EditorUtility.SetDirty(material);return material;
    }
    static MeshRenderer SignalCircle(Transform parent,string name,float radius,Color colour,Vector3 position,int order)
    {
        var g=new Geometry();g.Circle(0,0,radius,AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Levels/Level01/Data/Pixel.png"),colour);
        var child=new GameObject(name);child.transform.SetParent(parent,false);child.transform.localPosition=position;
        child.AddComponent<MeshFilter>().sharedMesh=g.Finish(name+"Mesh");var renderer=child.AddComponent<MeshRenderer>();renderer.sharedMaterial=PixelSignalMaterial();renderer.sortingOrder=order;return renderer;
    }
    static SpriteRenderer PlateLight(Transform parent)
    {
        const string path=Root+"/Components/PlateLight.png";
        var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);
        for(int y=0;y<32;y++)for(int x=0;x<32;x++)texture.SetPixel(x,y,Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))<14?Color.white:Color.clear);
        texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=220;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.SaveAndReimport();
        var obj=new GameObject("Blue status lamp");obj.transform.SetParent(parent,false);obj.transform.localPosition=new Vector3(.78f,.12f,0);
        var renderer=obj.AddComponent<SpriteRenderer>();renderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/GameComponents/Materials/UnlitSprite.mat");renderer.sortingOrder=27;return renderer;
    }
    static Mesh Span(string name,string key,Rect source,float surface,float width,float pixels,bool fade=false,bool leftEnd=true,bool rightEnd=true)
    {
        if(meshes.TryGetValue(name,out var cached))return cached;
        var g=new Geometry();var texture=textures[key];float cap=Mathf.Min(250,width*pixels*.4f),cursor=-width*.5f;
        Action<float,float,float> strip=(start,sourceWidth,worldWidth)=>
        {
            for(float y=source.yMin;y<source.yMax;y+=32)
            {
                float end=Mathf.Min(y+32,source.yMax);
                g.Quad(cursor,cursor+worldWidth,(surface-end)/pixels,(surface-y)/pixels,new Rect(start,y,sourceWidth,end-y),texture,
                    fade?Mathf.InverseLerp(500,360,y):1,fade?Mathf.InverseLerp(500,360,end):1);
            }
            cursor+=worldWidth;
        };
        strip(leftEnd?source.xMin:source.xMin+cap,cap,cap/pixels);
        float remaining=width-2*cap/pixels;
        // The centre is repeated at the same pixel density; complete end caps are retained.
        float middle=source.width-2*cap;
        while(remaining>.001f){float amount=Mathf.Min(remaining,middle/pixels);strip(source.xMin+cap,amount*pixels,amount);remaining-=amount;}
        strip(rightEnd?source.xMax-cap:source.xMax-2*cap,cap,cap/pixels);
        var result=g.Finish(name);meshes[name]=result;return result;
    }
    // All rock below a ground surface darkens with depth the same way (cliff band, deep fill and cliff faces alike),
    // so the layers read as one rock; y is local to the platform top. Bands() splits geometry where the ramp bends,
    // which lets vertex colours carry the shading exactly.
    public static float DepthShade(float y){float d=-y;return d<=.8f?1:d>=8?.7f:1-.3f*(d-.8f)/7.2f;}
    static Color Grey(float v){return new Color(v,v,v,1);}
    static void Bands(float top,float bottom,Action<float,float> band)
    {
        float cursor=top;
        foreach(var cut in new[]{-.8f,-8f}) if(cut<cursor && cut>bottom){band(cursor,cut);cursor=cut;}
        band(cursor,bottom);
    }
    // Door-matched terrain strip: texture laid out as [left cap | tileable middle | right cap]. The middle repeats from the
    // left edge; the caps are drawn over it and their inner edge follows a stone gap, so any width joins invisibly.
    static Mesh Terrain(string name,string key,Strip strip,float width,bool leftEnd,bool rightEnd,bool shaded)
    {
        if(meshes.TryGetValue(name,out var cached))return cached;
        var g=new Geometry();var texture=textures[key];float P=TerrainPixels,H=texture.height;
        float top=strip.walk/P,bottom=-(H-strip.walk)/P,left=-width*.5f,right=width*.5f,capWidth=(strip.cap+strip.seam)/P;
        Action<float,float,float,float> column=(l,r,sx,sw)=>
        {
            if(!shaded){g.Quad(l,r,bottom,top,new Rect(sx,0,sw,H),texture);return;}
            Bands(top,bottom,(a,b)=>g.Quad(l,r,b,a,new Rect(sx,strip.walk-a*P,sw,(a-b)*P),texture,Grey(DepthShade(a)),Grey(DepthShade(b))));
        };
        float from=leftEnd?left+strip.cap/P:left,to=rightEnd?right-strip.cap/P:right,cursor=from,phase=0;
        while(to-cursor>.0005f)
        {
            float amount=Mathf.Min(to-cursor,(strip.tile-phase)/P);
            column(cursor,cursor+amount,strip.cap+strip.seam+phase,amount*P);
            cursor+=amount;phase=(phase+amount*P)%strip.tile;
        }
        if(leftEnd)column(left,left+capWidth,0,strip.cap+strip.seam);
        if(rightEnd)column(right-capWidth,right,texture.width-strip.cap-strip.seam,strip.cap+strip.seam);
        var result=g.Finish(name);meshes[name]=result;return result;
    }
    // Deep rock under the ground strip, world aligned and full width: exposed sides get a cliff face (Cliff) instead.
    static Mesh DeepFill(string name,float width,bool leftEnd,bool rightEnd)
    {
        if(meshes.TryGetValue(name,out var cached))return cached;
        var g=new Geometry();var texture=textures["fill"];var any=new Rect(0,0,1,1);
        Bands(-.9f,-40,(a,b)=>g.Quad(-width*.5f,width*.5f,b,a,any,texture,Grey(DepthShade(a)),Grey(DepthShade(b))));
        var result=g.Finish(name);meshes[name]=result;return result;
    }
    // Sheer cliff rock for an exposed vertical side of the ground, from just under the surface lip down to bottom
    // (local to the platform top). Placed at the edge: its jagged outer rim sticks out three art pixels, the rest
    // reaches inward and ends on a crack. Right-hand faces are mirrored and a step darker (away from the light).
    public static GameObject Cliff(float bottom,bool right)
    {
        string id="Cliff_"+(right?"R_":"L_")+(-bottom).ToString("0.###",CultureInfo.InvariantCulture);
        var texture=textures["cliff"];float P=TerrainPixels,W=texture.width,H=texture.height,rim=18;
        if(!meshes.TryGetValue(id,out var mesh))
        {
            var g=new Geometry();float side=right?.82f:1f;
            float l=right?-(W-rim)/P:-rim/P,r=right?rim/P:(W-rim)/P,cursor=-(108f-GroundStrip.walk)/P,phase=0;
            while(cursor-bottom>.0005f)
            {
                float amount=Mathf.Min(cursor-bottom,(H-phase)/P),pieceTop=cursor,start=phase;
                Bands(pieceTop,pieceTop-amount,(a,b)=>
                {
                    float rowA=start+(pieceTop-a)*P,rowB=start+(pieceTop-b)*P;
                    var rect=right?new Rect(W,rowA,-W,rowB-rowA):new Rect(0,rowA,W,rowB-rowA);
                    g.Quad(l,r,b,a,rect,texture,Grey(DepthShade(a)*side),Grey(DepthShade(b)*side));
                });
                cursor-=amount;phase=(phase+amount*P)%H;
            }
            mesh=g.Finish(id);meshes[id]=mesh;
        }
        var obj=new GameObject(id);obj.layer=6;Render(obj.transform,"Sheer cliff face","cliff",mesh,1);return obj;
    }
    public static GameObject Platform(float width,bool floating,bool leftEnd=true,bool rightEnd=true)
    {
        string id=(floating?"Floating_":"Ground_")+width.ToString("0.###",CultureInfo.InvariantCulture)+(floating?"":(leftEnd?"_L":"")+(rightEnd?"_R":""));
        if(!terrain.TryGetValue(id,out var prefab))
        {
            var obj=new GameObject(id);obj.layer=6;
            if(floating)Render(obj.transform,"Complete floating stone","floating",Terrain(id+"_V3","floating",FloatingStrip,width,true,true,false),0);
            else
            {
                Render(obj.transform,"Continuous deep stone","fill",DeepFill(id+"_FillV3",width,leftEnd,rightEnd),-3);   // -2/-1 are bridge beams and wheels, tucked behind the ground
                Render(obj.transform,"Ground cap and cliff ends","ground",Terrain(id+"_CapV3","ground",GroundStrip,width,leftEnd,rightEnd,true),0);
            }
            var box=obj.AddComponent<BoxCollider2D>();float depth=floating?.8f:40;
            box.size=new Vector2(width,depth);box.offset=Vector2.down*depth*.5f;
            prefab=PrefabUtility.SaveAsPrefabAsset(obj,Root+"/Components/"+id+".prefab");UnityEngine.Object.DestroyImmediate(obj);terrain[id]=prefab;
        }
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    }
    static GameObject RootObject(string name) { return new GameObject(name); }
    static Rigidbody2D Body(GameObject obj)
    {
        obj.layer=6;var body=obj.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;
        body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;body.interpolation=RigidbodyInterpolation2D.Interpolate;return body;
    }
    public static RisingStoneDoor Door()
    {
        var root=RootObject("Proportional moon stone gate");var door=root.AddComponent<RisingStoneDoor>();
        // Seen at an angle: the left half of the arch is the near pillar and is drawn over the travellers (Player layer),
        // the right half is the far pillar behind them. A single stone slab rises into the arch, clipped at its apex.
        Rect full=new Rect(0,0,1136,1384);
        Overlay(root.transform,"Contact shadow","door_shadow",DoorPixels,DoorOrigin,15);
        Render(root.transform,"Stone arch · far pillar","door_frame_back",Part("Gate_Arch_Back","door_frame_back",full,DoorPixels,DoorOrigin),21);
        Lip(root.transform,"Ground over far pillar foot","door_back",22);
        var near=Render(root.transform,"Stone arch · near pillar","door_frame_front",Part("Gate_Arch_Front","door_frame_front",full,DoorPixels,DoorOrigin),60);
        near.sortingLayerName="Player";
        Lip(root.transform,"Ground over near pillar foot","door_front",61,"Player");
        var moving=new GameObject("Moving door panel");moving.transform.SetParent(root.transform,false);door.slab=Body(moving);
        var box=moving.AddComponent<BoxCollider2D>();box.size=new Vector2(2.5f,6.05f);box.offset=Vector2.up*3.025f;
        var slab=Render(moving.transform,"Stone slab",DoorSlabKey,Part("Gate_Stone_Slab",DoorSlabKey,full,DoorPixels,DoorOrigin),19);
        var aperture=root.AddComponent<DoorAperture>();aperture.slab=slab;aperture.height=DoorApertureHeight;
        door.openHeight=6.2f;door.speed=8;root.AddComponent<InteractionOutline>();return door;
    }
    public static MeshRenderer RopeRing(Transform parent,string label)
    {
        return Render(parent,label,"rope-ring",Part("MoonstoneRopeRing","rope-ring",Rect.MinMaxRect(322,195,946,1049),1552,new Vector2(634,195)),18);
    }
    public static PrinceLever Lever()
    {
        var root=RootObject("Prince stone lever");var lever=root.AddComponent<PrinceLever>();
        // Handle and base are cut apart along the stick; the stone wheel on the base covers the stick's root, so the handle
        // turns where it enters the wheel. Both sit behind the ground, whose surface band covers the rocks' foot.
        Rect full=new Rect(0,0,39,43);
        Render(root.transform,"Rock base with stone wheel","lever_base",Part("Lever_Base_V5","lever_base",full,LeverPixels,LeverOrigin),-1);
        var handle=new GameObject("Lever handle").transform;handle.SetParent(root.transform,false);
        handle.localPosition=new Vector3((LeverHub.x-LeverOrigin.x)/LeverPixels,(LeverOrigin.y-LeverHub.y)/LeverPixels,0);
        lever.handleFrames=new GameObject[LeverFrames];
        for(int i=0;i<LeverFrames;i++)
        {
            string key="lever_handle_"+i.ToString("00");var texture=textures[key];
            var frame=Render(handle,"Vine-wrapped stone handle · frame "+i,key,Part("Lever_Handle_V5_"+i,key,new Rect(0,0,texture.width,texture.height),LeverPixels,HandlePivot),-2);
            frame.gameObject.SetActive(i==0);lever.handleFrames[i]=frame.gameObject;
        }
        var trigger=root.AddComponent<CircleCollider2D>();trigger.isTrigger=true;trigger.radius=1.4f;trigger.offset=Vector2.up*.6f;
        lever.interactionDistance=2.5f;lever.onAngle=LeverPullAngle;root.AddComponent<InteractionOutline>();return lever;
    }
    public static RolePressurePlate Plate(bool prince)
    {
        string key=prince?"prince-plate":"fox-plate";var root=RootObject(prince?"Prince footprint plate":"Fox paw plate");root.layer=6;
        var plate=root.AddComponent<RolePressurePlate>();plate.role=prince?CharacterRole.Prince:CharacterRole.Fox;plate.depression=.06f;
        Rect bounds=prince?Rect.MinMaxRect(303,273,1869,580):Rect.MinMaxRect(292,336,1881,582);
        // The original plate art in the ground's stone colours, kept low (1.15x tall, not 1.5x) and settled 0.06 into the
        // ground surface band, with mounds over both ends, so it reads as part of the ground. (No contact shadow: its flat box showed as a strip.)
        const float tall=1.15f,settle=.06f;
        float pixels=bounds.width/2.2f;Vector2 origin=new Vector2(bounds.center.x,bounds.yMax-settle*pixels/tall);
        Func<float,float,bool> moving=(x,y)=>prince?x>490 && x<1730 && y<444:x>515 && x<1660 && y<480;
        Render(root.transform,"Fixed shallow base",key,Part(key+"_BaseLow",key,bounds,pixels,origin,(x,y)=>!moving(x,y),tall),22);
        var tread=new GameObject("Pressable tread").transform;tread.SetParent(root.transform,false);tread.gameObject.layer=6;plate.tread=tread;
        Render(tread,"Raised role badge",key,Part(key+"_TreadLow",key,bounds,pixels,origin,moving,tall),21);
        Lip(root.transform,"Ground over plate ends","plate",23);
        // A round lamp sits on the front face, above the ground surface.
        var lamp=new Vector3(.78f,.18f*tall/1.5f-settle+.03f,0);
        SignalCircle(root.transform,"Blue mechanism light outer",.095f,new Color(.16f,.24f,.34f,1),lamp,26);
        plate.indicator=PlateLight(root.transform);plate.indicator.transform.localPosition=lamp;
        plate.inactiveColor=new Color(.36f,.76f,1f,1);plate.activeColor=new Color(1f,.85f,.4f,1);
        // Collision is one low deck with ramps at both ends, so walking into the plate walks up onto it instead of
        // catching a box corner (which threw travellers into the air).
        float top=bounds.height/pixels*tall-settle,half=.75f,foot=1.95f;
        var deck=new GameObject("Walkable deck");deck.transform.SetParent(root.transform,false);deck.layer=6;
        deck.AddComponent<EdgeCollider2D>().points=new[]{new Vector2(-foot,0),new Vector2(-half,top),new Vector2(half,top),new Vector2(foot,0)};
        // Only a traveller standing on the flat top counts: the trigger hugs it, and the plate checks feet-on-surface
        // against this marker (ramps and the plate's sides do not count).
        var stand=new GameObject("Stand surface");stand.transform.SetParent(root.transform,false);stand.layer=6;
        var standBox=stand.AddComponent<BoxCollider2D>();standBox.isTrigger=true;standBox.size=new Vector2(2*half,.1f);standBox.offset=Vector2.up*(top-.05f);
        plate.standSurface=standBox;
        var trigger=root.GetComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(2*half,.5f);trigger.offset=Vector2.up*(top+.15f);
        root.AddComponent<InteractionOutline>();RoleMarker(plate);return plate;
    }
    // Badge in the traveller's HUD colour with their portrait (no ground glow).
    public static void RoleMarker(RolePressurePlate plate)
    {
        var old=plate.transform.Find("Role marker");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var ui=AssetDatabase.LoadAssetAtPath<LittlePrince.UI.LevelUIConfig>("Assets/Levels/Level01/Data/Level01UI.asset");
        var traveller=plate.role==CharacterRole.Prince?ui.prince:ui.fox;
        var root=new GameObject("Role marker");root.transform.SetParent(plate.transform,false);
        var marker=root.AddComponent<PlateMarker>();marker.plate=plate;
        var badge=new GameObject("Badge").transform;badge.SetParent(root.transform,false);badge.localPosition=Vector3.up*2.85f;marker.badge=badge;
        marker.frame=MarkerSprite(badge,"Frame",MarkerTexture("PlateBadge",18,22,16,BadgePixel),Vector3.zero,41);
        marker.portrait=MarkerSprite(badge,"Portrait",BadgePortrait(traveller.portrait,plate.role),new Vector3(0,2/16f,0),42);
        marker.frame.color=traveller.accent;marker.pixelsPerUnit=16;
    }
    // The HUD portrait re-cut at a pixel density that fits the badge, so no Transform is resized.
    static Sprite BadgePortrait(Sprite portrait,CharacterRole role)
    {
        string path=Root+"/Components/PlateBadge_"+role+".asset";
        var rect=portrait.rect;
        var sprite=Sprite.Create(portrait.texture,rect,new Vector2(.5f,.5f),Mathf.Max(rect.width,rect.height)/.84f);sprite.name="PlateBadge_"+role;
        var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if(existing!=null){EditorUtility.CopySerialized(sprite,existing);UnityEngine.Object.DestroyImmediate(sprite);return existing;}
        AssetDatabase.CreateAsset(sprite,path);return sprite;
    }
    // 18x18 rounded frame with a 4-pixel tail underneath; y counts down from the top.
    static Color BadgePixel(int x,int y)
    {
        var ink=new Color(.23f,.16f,.13f,1);
        if(y>=18)
        {
            float edge=3.5f-(y-18),distance=Mathf.Abs(x-8.5f);
            return distance>edge?Color.clear:distance>edge-1?ink:Color.white;
        }
        bool edgeX=x==0||x==17,edgeY=y==0||y==17;
        if(edgeX && edgeY)return Color.clear;
        if(y==17 && Mathf.Abs(x-8.5f)<=2.5f)return Color.white; // open into the tail
        if(edgeX||edgeY)return ink;
        return y>=15?new Color(.82f,.82f,.82f,1):Color.white;
    }
    static Sprite MarkerTexture(string name,int width,int height,float pixelsPerUnit,Func<int,int,Color> pixel)
    {
        string path=Root+"/Components/"+name+".png";
        var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)texture.SetPixel(x,height-1-y,pixel(x,y));
        texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=pixelsPerUnit;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    static SpriteRenderer MarkerSprite(Transform parent,string name,Sprite sprite,Vector3 position,int order)
    {
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
        var renderer=obj.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sortingOrder=order;
        renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/GameComponents/Materials/UnlitSprite.mat");return renderer;
    }
    public static RotatingStoneRamp Bridge(float length)
    {
        // A cratered stone wheel set into the cliff corner turns a single moon-rock beam. The wheel centre is the pivot
        // (the root, 0.315 under the ground line) and both sit behind the ground, so the cliff edge hides the wheel's
        // inner half. Beam top = collider top = ground line when flat, exactly as before.
        var root=RootObject("Pivoting moon bridge");var bridge=root.AddComponent<RotatingStoneRamp>();
        Render(root.transform,"Stone wheel in the cliff corner","bridge_hinge",Part("Bridge_Wheel_V3","bridge_hinge",new Rect(0,0,240,234),TerrainPixels,BridgeAxle),-1);
        var moving=new GameObject("Rotating bridge slab");moving.transform.SetParent(root.transform,false);bridge.slab=Body(moving);
        var visual=Render(moving.transform,"Moon rock beam length "+length,"bridge_beam",
            Terrain("Bridge_Beam_"+length.ToString("0.###",CultureInfo.InvariantCulture),"bridge_beam",BeamStrip,length,true,true,false),-2);
        visual.transform.localPosition=Vector3.right*length*.5f+Vector3.up*.315f;
        var box=moving.AddComponent<BoxCollider2D>();box.size=new Vector2(length,.63f);box.offset=new Vector2(length*.5f,0);
        bridge.offAngle=-70;bridge.degreesPerSecond=100;root.AddComponent<InteractionOutline>();return bridge;
    }
    public static CheckpointBeacon Flag(Level01Session session,int number)
    {
        var root=RootObject("CP"+number+" · both travellers raise the flag");const float pixels=FlagPixels;
        Vector2 origin=FlagOrigin;
        Overlay(root.transform,"Contact shadow","flag_shadow",pixels,origin,33);
        Lip(root.transform,"Ground over flag foot","flag",37);
        Render(root.transform,"Moon stone foot","checkpoint",Part("Flag_Base","checkpoint",Rect.MinMaxRect(283,1160,640,1403),pixels,origin),35);
        Render(root.transform,"Pole finial","checkpoint",Part("Flag_Finial","checkpoint",Rect.MinMaxRect(350,166,470,275),pixels,origin),35);
        var pole=new Geometry();pole.Quad(-.017f,.017f,.22f,1.53f,new Rect(408,580,25,620),textures["checkpoint"]);
        Render(root.transform,"Fixed flagpole","checkpoint",pole.Finish("Flag_Pole"),34);
        var moving=new GameObject("Rising coral pennant").transform;moving.SetParent(root.transform,false);
        Render(moving,"Star pennant","checkpoint",Part("Flag_Cloth","checkpoint",Rect.MinMaxRect(395,270,855,558),pixels,origin,(x,y)=>x<407 || x>435 || y<310 || y>510),36);
        var beacon=root.AddComponent<CheckpointBeacon>();beacon.session=session;beacon.number=number;beacon.flag=moving;return beacon;
    }
}
