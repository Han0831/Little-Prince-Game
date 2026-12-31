Shader "LittlePrince/WindPostGroundContact"
{
    Properties
    {
        _MainTex ("Existing painted ground", 2D) = "white" {}
        _LeftFoot ("Left post in foundation mesh coordinates", Vector) = (-6.85,9.27,.43,.12)
        _RightFoot ("Right post in foundation mesh coordinates", Vector) = (-1.10,9.17,.43,.14)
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
            float4 _LeftFoot, _RightFoot;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            float FootWidth(float x,float4 foot)
            {
                return 1-smoothstep(foot.z*.48,foot.z,abs(x-foot.x));
            }
            float Lift(float2 p,float4 foot)
            {
                return foot.w*FootWidth(p.x,foot)*smoothstep(foot.y-.9,foot.y-.25,p.y)
                    *(1-smoothstep(foot.y+.15,foot.y+.4,p.y));
            }
            v2f vert(appdata v)
            {
                v2f o; o.local=v.vertex.xy;
                v.vertex.y+=Lift(o.local,_LeftFoot)+Lift(o.local,_RightFoot);
                o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;
            }
            float FootMask(float2 p,float4 foot)
            {
                return FootWidth(p.x,foot)*smoothstep(foot.y-.7,foot.y-.32,p.y)
                    *(1-smoothstep(foot.y+.01,foot.y+.14,p.y));
            }
            float Shade(float2 p,float4 foot)
            {
                float2 d=(p-foot.xy)/float2(.30,.19);
                return exp(-dot(d,d)*1.5);
            }
            fixed4 frag(v2f i):SV_Target
            {
                float mask=saturate(FootMask(i.local,_LeftFoot)+FootMask(i.local,_RightFoot));
                clip(mask-.001);
                fixed4 soil=tex2D(_MainTex,i.uv);
                soil.a*=mask;
                // Existing rock paint forms a small foreground lip around each buried toe.
                soil.rgb*=1-.17*saturate(Shade(i.local,_LeftFoot)+Shade(i.local,_RightFoot));
                return soil;
            }
            ENDCG
        }
    }
}
