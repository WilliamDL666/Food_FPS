Shader "Neon/Playset/HitBit" {
// V43 打击碎块：软胶受光 + 逐实例染色 + 深莓色描边。全部走 GPU 实例化，不建 GameObject。
Properties { _Edge("描边",Float)=.05 }
SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry+10"}
 CGINCLUDE
 #include "UnityCG.cginc"
 UNITY_INSTANCING_BUFFER_START(Bits)
  UNITY_DEFINE_INSTANCED_PROP(float4,_Tint)
 UNITY_INSTANCING_BUFFER_END(Bits)
 half _Edge;
 struct input {float4 pos:POSITION; float3 normal:NORMAL; float4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary {float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 view:TEXCOORD1; float4 col:COLOR; UNITY_FOG_COORDS(2) };
 ENDCG
 Pass {
  Cull Front
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #pragma multi_compile_fog
  vary vert(input v){
   UNITY_SETUP_INSTANCE_ID(v); vary o; UNITY_INITIALIZE_OUTPUT(vary,o);
   float3 w=mul(unity_ObjectToWorld,v.pos).xyz;
   float size=length(float3(unity_ObjectToWorld[0].x,unity_ObjectToWorld[1].x,unity_ObjectToWorld[2].x));
   float d=distance(w,_WorldSpaceCameraPos);
   w+=UnityObjectToWorldNormal(v.normal)*clamp(d*.0022,.0006,size*_Edge*1.6);
   o.pos=mul(UNITY_MATRIX_VP,float4(w,1));
   o.col=float4(lerp(half3(.11,.012,.07),v.col.rgb*UNITY_ACCESS_INSTANCED_PROP(Bits,_Tint).rgb*.25,.35),1);
   UNITY_TRANSFER_FOG(o,o.pos); return o;
  }
  half4 frag(vary i):SV_Target{ half4 c=half4(i.col.rgb,1); UNITY_APPLY_FOG(i.fogCoord,c); return c; }
  ENDCG
 }
 Pass {
  Cull Off
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #pragma multi_compile_fog
  vary vert(input v){
   UNITY_SETUP_INSTANCE_ID(v); vary o; UNITY_INITIALIZE_OUTPUT(vary,o);
   o.pos=UnityObjectToClipPos(v.pos); o.normal=UnityObjectToWorldNormal(v.normal); o.view=WorldSpaceViewDir(v.pos);
   float4 tint=UNITY_ACCESS_INSTANCED_PROP(Bits,_Tint); o.col=float4(v.col.rgb*tint.rgb,1-tint.a);   // tint.a = 受光程度，0 = 平涂自发光（尖刺 / 星星）
   UNITY_TRANSFER_FOG(o,o.pos); return o;
  }
  half4 frag(vary i):SV_Target{
   half3 n=normalize(i.normal), v=normalize(i.view);
   if(dot(v,n)<0)n=-n;
   half3 key=normalize(half3(-.46,.86,.29)+.64*v);
   half wrap=smoothstep(-.55,.75,dot(key,n));
   half3 light=lerp(half3(.62,.44,.62),half3(1.18,1.08,1.02),wrap);
   half spec=.2*pow(saturate(dot(normalize(key+v),n)),40);
   half rim=pow(1-saturate(dot(v,n)),3);
   half4 c=half4(i.col.rgb*light+spec+rim*(.12+.18*i.col.rgb),1);
   c.rgb=lerp(c.rgb,i.col.rgb*(1.05+.3*saturate(dot(v,n)))+.05,i.col.a);
   UNITY_APPLY_FOG(i.fogCoord,c); return c;
  }
  ENDCG
 }
}
Fallback Off
}
