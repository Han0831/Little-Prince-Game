Shader "LittlePrince/DesertSandSurface"
{
    Properties { [PerRendererData] _MainTex ("Original painted sand", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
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
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 sand=tex2D(_MainTex,saturate(i.uv));
                float foot=smoothstep(0,.24,i.uv.y);
                sand.rgb=lerp(DesertSandBase(),GradeDesertSand(sand.rgb),foot);
                sand.a*=smoothstep(0,.09,i.uv.y);
                return sand*i.color;
            }
            ENDCG
        }
    }
}
