Shader "LittlePrince/DesertUnifiedGround"
{
    Properties
    {
        _MainTex ("Generated continuous sandstone", 2D) = "white" {}
        _Color ("Rock face tint", Color) = (1,1,1,1)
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
            sampler2D _MainTex;
            fixed4 _Color;
            struct appdata { float4 vertex:POSITION; };
            struct v2f { float4 pos:SV_POSITION; float2 world:TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xy; return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                // The same world phase is used across every ground span. Mirroring
                // at the edges makes each repeat meet itself, without a cut line.
                float u=1-abs(2*frac(i.world.x/52.0)-1);
                float v=.765+i.world.y/8.667;
                // Extend only the rock interior below the generated image. The
                // reflected lower edge stays continuous and never repeats sand.
                if(v<.03) { float t=(.03-v);v=.03+.5*(1-abs(2*frac(t)-1)); }
                fixed4 color=tex2D(_MainTex,float2(u,saturate(v)));
                // The painted sand cap contains loose stones. Reuse a clear strip
                // of the same sand above the rock face to keep the walking path clear.
                float sandCap=smoothstep(.67,.69,v);
                float clearU=lerp(.109,.126,1-abs(2*frac(i.world.x/1.4)-1));
                fixed4 clearSand=tex2D(_MainTex,float2(clearU,saturate(v)));
                color=lerp(color,clearSand,sandCap);
                clip(color.a-.5);
                return color * _Color;
            }
            ENDCG
        }
    }
}
