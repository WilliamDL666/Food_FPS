Shader "Neon/Playset/Sunset" {
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct vary {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 vary vert(float4 p:POSITION){vary o;o.pos=UnityObjectToClipPos(p);o.dir=p.xyz;return o;}
 half4 frag(vary i):SV_Target{
   half3 d=normalize(i.dir);
   half3 c=lerp(half3(1,.593,.366),half3(1,.273,.521),smoothstep(0,.23,d.y));
   c=lerp(c,half3(.402,.188,.917),smoothstep(.185,.462,d.y));
   c=lerp(c,half3(.143,.069,.49),smoothstep(.58,1,d.y));
   return half4(c,1);
 }
 ENDCG
 }
 }
}