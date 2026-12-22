Shader "Neon/Playset/ParadeGlow" {
 SubShader {
  Tags {"Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True"}
  Pass {
   ZWrite Off ZTest LEqual Cull Off
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct input { float4 vertex : POSITION; float4 color : COLOR; };
   struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; };
   v2f vert(input v) {
    v2f o; o.vertex=UnityObjectToClipPos(v.vertex);
    o.color=v.color;
    #ifndef UNITY_COLORSPACE_GAMMA
    o.color.rgb=GammaToLinearSpace(v.color.rgb);
    #endif
    return o;
   }
   fixed4 frag(v2f i) : SV_Target { return i.color; }
   ENDCG
  }
 }
}
