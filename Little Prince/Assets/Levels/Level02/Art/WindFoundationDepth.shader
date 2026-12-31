Shader "LittlePrince/WindFoundationDepth"
{
    Properties
    {
        _MainTex ("AI-painted connected bedrock", 2D) = "white" {}
        _GradeStrength ("Legacy art color calibration", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "WindFoundationColor.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                // Start at the exact bottom row of the sprite, then continue only its
                // solid lower rock. No transparent skyline is repeated below the ground.
                float v=.35*(1-abs(2*frac((1-i.uv.y)*3.7)-1));
                fixed4 rock=tex2D(_MainTex,float2(saturate(i.uv.x),v));
                rock.rgb=MatchWindFoundationColor(rock.rgb);
                rock.a=1; return rock;
            }
            ENDCG
        }
    }
}
