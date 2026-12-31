Shader "LittlePrince/LivingPlanet"
{
 Properties { _ArtTex("Original background", 2D) = "white" {} _PlanetTex("Complete planet", 2D) = "black" {} _Story("Story transition",Float)=0 _ShowPlanet("Draw built-in planet",Float)=1 }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Opaque" }
 Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _ArtTex;
 sampler2D _PlanetTex;
 float4 _Drift;
 float _Story;
 float _ShowPlanet;
 float _LPTime;   // global; when set (> 0) it replaces _Time.y so review captures can freeze the sky at chosen moments
 float hash(float2 p,float k){return frac(sin(dot(p,float2(127.1+k,311.7-k)))*43758.5453);}
 // One star layer on the 320x180 sky grid: one candidate star per cell, stepped (4-level) twinkle,
 // and bright stars flash a pixel cross at their peak.
 fixed3 Stars(float2 pixel,float cellSize,float density,float speed,float t,float k)
 {
     float2 cell=floor(pixel/cellSize);
     float seed=hash(cell,k),variation=hash(cell,k+17.0),place=hash(cell,k+41.0);
     float2 centre=float2(1.0+floor(variation*(cellSize-2.0)),1.0+floor(place*(cellSize-2.0)));
     float2 d=abs(pixel-cell*cellSize-centre);
     float core=step(d.x,0.0)*step(d.y,0.0);
     float twinkle=.5+.5*sin(t*speed*(.7+variation*1.3)+seed*40.0);
     twinkle=floor(twinkle*4.0)/3.0;                       // stepped, so it reads as pixel blinking
     float bright=step(.9,variation);
     float cross=step(.97,variation)*step(.99,twinkle)*((step(d.x,0.0)*step(d.y,2.0))+(step(d.y,0.0)*step(d.x,2.0)));
     float arms=bright*step(.99,twinkle)*((step(d.x,0.0)*step(d.y,1.0))+(step(d.y,0.0)*step(d.x,1.0)));
     float shape=saturate(core+arms*.7+cross*.45);
     float level=lerp(.18,1.0,twinkle);
     fixed3 colour=variation<.3?fixed3(1.0,.88,.55):(variation<.55?fixed3(.80,.72,.86):(variation<.75?fixed3(.66,.76,.95):fixed3(.95,.95,1.0)));
     return step(1.0-density,seed)*shape*level*colour;
 }
 // A meteor lane: fixed time slots, each able to run one meteor down-left along a clean 2:1 pixel line.
 // The slot length never changes, so a shower only lets more slots fire and meteors can't jump between slots.
 fixed3 Meteor(float2 pixel,float lane,float t)
 {
     float period=lerp(9.0,16.0,hash(float2(lane,3.1),9.0))/4.0;
     float cycle=floor((t+lane*1.7)/period),phase=frac((t+lane*1.7)/period)*period;
     float shower=step(frac((cycle*period-lane*1.7)/90.0)*90.0,6.0);   // decided when the slot starts, so a meteor always finishes
     float s1=hash(float2(cycle,lane),1.0),s2=hash(float2(cycle,lane),5.0);
     float life=.9+s2*.6,speed=lerp(60.0,95.0,s1);
     float2 head=float2(110.0+s1*230.0,178.0-s2*55.0)+float2(-2.0,-1.0)*floor(phase*speed*.5);
     float2 d=pixel-floor(head);
     float onLine=step(abs(d.y-floor(d.x*.5)),0.0);
     float len=lerp(9.0,20.0,s2);
     float inTrail=step(0.0,d.x)*step(d.x,len)*onLine;
     float headBlock=step(0.0,d.x)*step(d.x,1.0)*step(0.0,d.y)*step(d.y,1.0);
     float single=step(frac(cycle/4.0),.01)*step(.5,hash(float2(cycle,lane),11.0));   // outside a shower: every fourth slot, half skipped
     float visible=step(phase,life)*saturate(shower+single);
     float fade=d.x/len;
     fixed3 colour=fade<.2?fixed3(1.0,.97,.86):(fade<.5?fixed3(1.0,.86,.55):(fade<.8?fixed3(.78,.64,.82):fixed3(.42,.36,.58)));
     float tail=1.0-step(.5,frac(phase*6.0))*step(.85,fade);   // the far end of the tail flickers
     return visible*saturate(headBlock+inTrail*tail)*colour*(1.0-smoothstep(life*.7,life,phase));
 }
 struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
 struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;};
 v2f vert(appdata v) { v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o; }
 fixed4 frag(v2f i):SV_Target {
     float2 uv=i.uv;
     fixed3 sky=lerp(fixed3(.012,.028,.07),fixed3(.035,.09,.18),uv.y);
     // A low-resolution grid keeps both the points and the occasional four-point star pixel crisp.
     // Camera drift is deliberately small: the sky has depth without tracking the characters.
     float t=_LPTime>0?_LPTime:_Time.y;
     float2 pixel=floor((uv+_Drift.xy*.15)*float2(320,180));
     // Three star layers with their own parallax: far (dense, dim, slow), middle, near (sparse, bright, quick).
     sky+=Stars(floor((uv+_Drift.xy*.06)*float2(320,180)),7.0,.12,.7,t,0.0)*.45;
     sky+=Stars(floor((uv+_Drift.xy*.15)*float2(320,180)),11.0,.13,1.2,t,23.0)*.75;
     sky+=Stars(floor((uv+_Drift.xy*.30)*float2(320,180)),17.0,.15,2.0,t,57.0);

     // Tiny, quiet distant planets: only a few cells contain one, and their positions vary.
     float2 planetCell=floor(pixel/float2(112.0,90.0));
     float planetSeed=frac(sin(dot(planetCell,float2(73.7,291.3)))*37193.742);
     float planetOffset=frac(sin(dot(planetCell,float2(173.2,81.9)))*21849.513);
     float2 planetCentre=float2(20.0+floor(planetOffset*72.0),18.0+floor(frac(planetOffset*13.7)*54.0));
     float2 planetLocal=pixel-planetCell*float2(112.0,90.0)-planetCentre;
     float tinyRadius=2.0+floor(planetSeed*2.0);
     float tinyDisc=step(length(planetLocal),tinyRadius);
     float tinyRing=step(abs(planetLocal.y+planetLocal.x*.25),.5)*step(abs(planetLocal.x),tinyRadius*1.7)*(1.0-tinyDisc);
     float tinyPlanet=step(.80,planetSeed)*step(90.0,planetCell.y*90.0+planetCentre.y)*saturate(tinyDisc+tinyRing*.65);
     sky=lerp(sky,lerp(fixed3(.30,.35,.48),fixed3(.46,.36,.47),planetOffset),tinyPlanet*.55);

     // Meteors: now and then a single one (three lanes, 9-16 s apart, half skipped); about every 90 s a short shower.
     float2 skyPixel=floor(uv*float2(320,180));
     fixed3 meteors=0;
     for(int lane=0;lane<3;lane++)meteors=max(meteors,Meteor(skyPixel,lane,t));
     sky=max(sky,meteors);

     // The large distant planet may be occluded by the solid foreground terrain.
     float2 center=float2(.333333,.45)+float2(sin(_Time.y*.08)*.008,_Drift.y*.025);
     float2 delta=(uv-center)*float2(_ScreenParams.x/_ScreenParams.y,1);
     float radius=.325;
     float distanceToCenter=length(delta);
     float planetMask=1-smoothstep(radius-.006,radius,distanceToCenter);
     float2 sphere=delta/radius;
     float rim=saturate(1-dot(sphere,sphere));
     float light=saturate(dot(normalize(float3(-.45,.6,.7)),normalize(float3(sphere,sqrt(max(0,rim))))));
     fixed3 planet=lerp(fixed3(.075,.07,.16),fixed3(.30,.28,.48),light);
     float2 craterCell=floor((sphere+.5)*float2(7,6));
     float craterSeed=frac(sin(dot(craterCell,float2(41.7,113.2)))*157.3);
     float2 craterLocal=frac((sphere+.5)*float2(7,6))-.5;
     float crater=step(.58,craterSeed)*smoothstep(.22,.08,length(craterLocal));
     planet=lerp(planet,planet*fixed3(.48,.48,.66),crater*.72);
     planet+=fixed3(.045,.04,.08)*smoothstep(.02,.45,rim);
     fixed4 planetArt=tex2D(_PlanetTex,sphere*.46+.5);
     planetMask*=_ShowPlanet;
     sky=lerp(sky,planetArt.rgb,planetArt.a*planetMask);

     // The distant planet fades gently into the story ending while stars remain.
     sky=lerp(sky,sky*fixed3(.86,.82,.95),_Story*.12*planetMask);
     return fixed4(sky,1);
 }
 ENDCG
 }
 }
}
