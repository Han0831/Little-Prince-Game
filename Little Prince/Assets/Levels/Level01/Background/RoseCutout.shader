Shader "LittlePrince/RoseCutout" {
 Properties { _MainTex("Original rose",2D)="white"{} }
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct a {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
 struct v {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;};
 v vert(a i){v o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;return o;}
 fixed4 frag(v i):SV_Target{fixed4 c=tex2D(_MainTex,i.uv);fixed3 k=c.rgb;
 #ifndef UNITY_COLORSPACE_GAMMA
 k=LinearToGammaSpace(k);
 #endif
 c.a*=1-smoothstep(.03,.08,k.b-max(k.r,k.g))*(1-smoothstep(.35,.50,max(k.r,k.g)));return c;}
 ENDCG }
 }
}
