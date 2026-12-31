Shader "LittlePrince/WindFoundationSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Screenshot-matched bedrock", 2D) = "white" {}
        _GradeStrength ("Legacy art color calibration", Range(0,1)) = 1
        _BankBlend ("Blend painted road margins", Float) = 0
    }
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
            #include "WindFoundationColor.cginc"
            sampler2D _MainTex;
            float _BankBlend;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 rock=tex2D(_MainTex,i.uv);
                rock.rgb=MatchWindFoundationColor(rock.rgb);
                if (_BankBlend>.5)
                {
                    // Fade only where this painting overlaps the original banks.
                    // Leave the open hollows untouched and the central pillar solid.
                    float sides=smoothstep(0,.075,i.uv.x)*(1-smoothstep(.925,1,i.uv.x));
                    float banks=saturate(1-smoothstep(.13,.20,i.uv.x)+smoothstep(.84,.91,i.uv.x));
                    float bottom=lerp(1,smoothstep(0,.07,i.uv.y),banks);
                    rock.a*=sides*bottom;
                }
                return rock*i.color;
            }
            ENDCG
        }
    }
}
