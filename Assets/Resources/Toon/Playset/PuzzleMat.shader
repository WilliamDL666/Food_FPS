Shader "Neon/Playset/Puzzle" {
 SubShader {
 Tags {"RenderType"="Opaque"}
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 struct vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_FOG_COORDS(1) };
 vary vert(float4 p:POSITION){vary o;o.pos=UnityObjectToClipPos(p);o.uv=mul(unity_ObjectToWorld,p).xz;UNITY_TRANSFER_FOG(o,o.pos);return o;}
 half4 frag(vary i):SV_Target{
   float2 q=i.uv/2.75;
   float2 grid=frac(q+.5)-.5;
   float2 d=abs(grid);
   float2 tab=abs(frac(q)-.5);
   float2 seam=d.yx;
   if(d.y<.18 && tab.x<.1)seam.x=abs(length(float2(tab.x,grid.y-.055))-.085);
   if(d.x<.18 && tab.y<.1)seam.y=abs(length(float2(tab.y,grid.x+.055))-.085);
   float dist=min(seam.x,seam.y);
   float fade=saturate(1-length(fwidth(q))*5);
   half3 c=lerp(half3(.765,.236,.375),half3(.54,.256,.539),smoothstep(9,35,abs(i.uv.y)));
   c*=.958+.042*frac((floor(q.x)+floor(q.y))*.5);
   c*=1-.24*(1-smoothstep(.001,.012,dist))*fade;
   c+=.059*smoothstep(.004,.011,dist)*(1-smoothstep(.011,.019,dist))*fade;
   half4 col=half4(c,1);
   UNITY_APPLY_FOG(i.fogCoord,col);
   return col;
 }
 ENDCG
 }
 }
}