Shader "LittlePrince/WindBridgeFootings"
{
    Properties
    {
        [PerRendererData] _MainTex ("Original bridge artwork", 2D) = "white" {}
        _StoneStrength ("Stone footing color match", Range(0,1)) = 1
        _FootingVisibility ("Separate stone footings", Range(0,1)) = 1
        _GeologyOnly ("Reference capture only", Float) = 0
        _PostRootShade ("Buried timber contact shade", Range(0,1)) = 0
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
            sampler2D _MainTex;
            float _StoneStrength;
            float _FootingVisibility, _GeologyOnly;
            float _PostRootShade;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 art=tex2D(_MainTex,i.uv);
                // The two stone clusters occupy only the lower outer corners of this sprite.
                float sides=saturate(1-smoothstep(.18,.22,i.uv.x)+smoothstep(.78,.82,i.uv.x));
                float rockMask=sides*(1-smoothstep(.38,.42,i.uv.y));
                float mask=rockMask*_StoneStrength;
                float3 stone=art.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                stone=LinearToGammaSpace(stone);
                #endif
                float luma=dot(stone,float3(.299,.587,.114));
                stone=lerp(stone,luma.xxx,.28)*float3(.91,.83,.83);
                #ifndef UNITY_COLORSPACE_GAMMA
                stone=GammaToLinearSpace(stone);
                #endif
                art.rgb=lerp(art.rgb,stone,mask);
                art.a*= _GeologyOnly>.5 ? rockMask : lerp(1-rockMask,1,_FootingVisibility);
                float posts=(1-smoothstep(.025,.046,abs(i.uv.x-.09)))
                    +(1-smoothstep(.025,.046,abs(i.uv.x-.91)));
                float root=posts*(1-smoothstep(.43,.50,i.uv.y))*_PostRootShade;
                art.rgb*=1-.19*saturate(root);
                // Keep the original renderer alpha: the sandstorm still fades the whole bridge.
                return art*i.color;
            }
            ENDCG
        }
    }
}
