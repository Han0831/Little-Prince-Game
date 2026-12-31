Shader "LittlePrince/DesertPitSand"
{
    Properties
    {
        _MainTex ("Existing sand mound", 2D) = "white" {}
        _DetailStrength ("Subsurface detail", Range(0,.35)) = .09
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "DesertSandColor.cginc"
            sampler2D _MainTex;
            float _DetailStrength;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
                o.world=mul(unity_ObjectToWorld,v.vertex).xy; return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                // Reuse a fully opaque painted region in two dimensions, at broad and fine
                // scales. World coordinates keep both meshes continuous as the camera moves.
                float2 p=float2(i.world.x*.91+i.world.y*.41,i.world.y*.91-i.world.x*.41);
                float2 q=float2(i.world.x*.63-i.world.y*.78,i.world.x*.78+i.world.y*.63)+float2(3.7,9.4);
                float2 broad=1-abs(2*frac(p/float2(11.3,7.9))-1);
                float2 cross=1-abs(2*frac(q/float2(6.7,9.1))-1);
                float2 fine=1-abs(2*frac((i.world+float2(2.17,4.39))/float2(.13,.11))-1);
                float3 paint=GradeDesertSand(tex2D(_MainTex,lerp(float2(.28,.12),float2(.70,.46),broad)).rgb);
                float3 other=GradeDesertSand(tex2D(_MainTex,lerp(float2(.30,.13),float2(.69,.43),cross)).rgb);
                paint=(paint+other)*.5;
                float3 grain=GradeDesertSand(tex2D(_MainTex,lerp(float2(.32,.14),float2(.67,.39),fine)).rgb);
                float3 base=DesertSandBase();
                float fineTone=dot(grain-base,float3(.299,.587,.114));
                float3 body=base+(paint-base)*_DetailStrength+fineTone*.012;
                // A broad, gently varied fade avoids a horizontal cutoff in the painted detail.
                // Both meshes use the same world-space variation, keeping their join continuous.
                float variation=clamp(dot(paint-base,float3(.299,.587,.114))*.10,-.035,.035);
                float transition=saturate((i.uv.y+variation-.015)/.58);
                float painted=transition*transition*transition*(transition*(transition*6-15)+10);
                float fill=1-painted;
                fixed4 sand=tex2D(_MainTex,clamp(i.uv,float2(.001,.001),float2(.999,.999)));
                // Transparent source pixels contain matte colors; never stretch those into the fill.
                sand.rgb=lerp(body,GradeDesertSand(sand.rgb),(1-fill)*sand.a);
                sand.a=lerp(sand.a,1,fill);
                clip(sand.a-.01);
                return sand;
            }
            ENDCG
        }
    }
}
