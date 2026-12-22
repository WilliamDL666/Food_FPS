Shader "Neon/Playset/Shadow" {
 SubShader {
 Tags {"Queue"="Transparent-50" "RenderType"="Transparent"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
 vary vert(appdata_base p){vary o;o.pos=UnityObjectToClipPos(p.vertex);o.uv=p.texcoord.xy*2-1;return o;}
 half4 frag(vary i):SV_Target{
   float2 q=abs(i.uv);
   float d=length(max(q-float2(.51,.25),0)*float2(1.99,1.32));
   half a=.27*(1-smoothstep(.0,1,d))+.18*(1-smoothstep(.0,.52,d));
   return half4(.212,.027,.135,a);
 }
 ENDCG
 }
 }
}