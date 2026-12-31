Shader "LittlePrince/DesertGroundFill"
{
    Properties { _MainTex ("Existing sandstone artwork", 2D) = "white" {} }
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
            sampler2D _MainTex;
            struct appdata { float4 vertex:POSITION; };
            struct v2f { float4 pos:SV_POSITION; float2 world:TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xy; return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                // Mirror a fully opaque interior of the supplied sandstone image. The
                // surface and its transparent silhouette never repeat below ground.
                float2 repeatUV=1-abs(2*frac(i.world/float2(10.05,2.36))-1);
                float2 artUV=lerp(float2(.095,.145),float2(.905,.767),repeatUV);
                return tex2D(_MainTex,artUV);
            }
            ENDCG
        }
    }
}
