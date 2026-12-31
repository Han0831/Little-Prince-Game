Shader "LittlePrince/DesertBuriedSand"
{
    Properties
    {
        _MainTex ("Existing painted fragments", 2D) = "white" {}
        _Strength ("Buried fragment visibility", Range(0,1)) = .9
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off
        // Modulate the sand already underneath instead of placing brown stickers over it.
        Blend DstColor Zero
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Strength;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 burial:TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
                o.burial=float2(v.vertex.x+.5,v.vertex.y/.5); return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 rock=tex2D(_MainTex,i.uv);
                float3 color=rock.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                color=LinearToGammaSpace(color);
                #endif
                float fade=smoothstep(0,.6,i.burial.y);
                fade*=smoothstep(0,.16,i.burial.x)*smoothstep(0,.16,1-i.burial.x);
                float shade=min(.12,(1-dot(color,float3(.299,.587,.114)))*.22);
                float result=1-shade*rock.a*fade*_Strength;
                return fixed4(result,result,result,1);
            }
            ENDCG
        }
    }
}
