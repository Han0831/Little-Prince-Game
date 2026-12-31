Shader "LittlePrince/DesertMechanismContact"
{
    Properties
    {
        [PerRendererData] _MainTex ("Original artwork", 2D) = "white" {}
        _ContactMask ("Curved sand-foot transparency", 2D) = "white" {}
        _SpriteRect ("Sprite local bounds", Vector) = (0,0,1,1)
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
            sampler2D _MainTex, _ContactMask;
            float4 _SpriteRect;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 contactUV:TEXCOORD1; fixed4 color:COLOR; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                // Local coordinates keep the mask registered even if the sprite is atlased.
                o.contactUV=(v.vertex.xy-_SpriteRect.xy)/_SpriteRect.zw;
                o.color=v.color;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 artwork=tex2D(_MainTex,i.uv)*i.color;
                artwork.a*=tex2D(_ContactMask,saturate(i.contactUV)).r;
                return artwork;
            }
            ENDCG
        }
    }
}
