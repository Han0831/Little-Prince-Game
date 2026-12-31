Shader "LittlePrince/ReferenceSprites"
{
    Properties
    {
        _MainTex ("Artwork", 2D) = "white" {}
        _Glow ("Interaction outline", Range(0,1)) = 0
        _WorldFill ("World aligned rock fill", Float) = 0
        _FillPixels ("World fill pixels per unit", Float) = 280
        _ClipRect ("World clipping aperture", Vector) = (-100000,-100000,100000,100000)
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
            float4 _MainTex_TexelSize, _ClipRect;
            float _Glow, _WorldFill, _FillPixels;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float2 world:TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;
                o.world=mul(unity_ObjectToWorld,v.vertex).xy;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=_WorldFill>.5?i.world*_FillPixels*_MainTex_TexelSize.xy:i.uv;
                fixed4 c=tex2D(_MainTex,uv);
                clip(c.a-.5);
                clip(min(min(i.world.x-_ClipRect.x,_ClipRect.z-i.world.x),min(i.world.y-_ClipRect.y,_ClipRect.w-i.world.y)));
                // _Glow is still set by InteractionOutline but no longer tints the silhouette: it read as an unclean white fringe.
                c.a=1;return c*i.color;
            }
            ENDCG
        }
    }
}
