Shader "Neon/Playset/Vinyl" {
Properties { _Lamp("Bulbs",Float)=0 _Garland("Garland",Float)=0 }
SubShader {
 Tags {"RenderType"="Opaque"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 half _Lamp, _Garland;
 struct input {float4 pos:POSITION; float3 normal:NORMAL; float4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary {float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 view:TEXCOORD1; float3 col:COLOR; UNITY_FOG_COORDS(2) };
 vary vert(input v){
   UNITY_SETUP_INSTANCE_ID(v);
   vary o;
   o.pos=UnityObjectToClipPos(v.pos);
   o.normal=UnityObjectToWorldNormal(v.normal);
   o.view=WorldSpaceViewDir(v.pos);
   o.col=v.col.rgb;
   UNITY_TRANSFER_FOG(o,o.pos);
   return o;
 }
 half4 frag(vary i):SV_Target{
   half3 n=normalize(i.normal), v=normalize(i.view);
   if(dot(v,n)<0)n=-n;
   half3 key=normalize(half3(-.46,.86,.29)+.64*v);
   half3 h=normalize(key+v);
   half wrap=smoothstep(-.66,1,dot(key,n));
   half edge=pow(1-saturate(dot(v,n)),3);
   half3 light=lerp(half3(.51,.34,.51),half3(1.11,1,.95),wrap);
   // 奶油用宽高光，饼干偏哑光，饱和糖衣留窄亮边。颜色为线性顶点色。
   half icing=smoothstep(.53,.88,min(i.col.g,i.col.b))*smoothstep(.65,.96,i.col.r);
   half biscuit=smoothstep(.66,.95,i.col.r)*smoothstep(.24,.52,i.col.g)*(1-smoothstep(.13,.34,i.col.b));
   half d=saturate(dot(h,n));
   half3 spec=lerp(.115*pow(d,32)+.118*pow(d,83),.106*pow(d,9),icing)*(1-.77*biscuit);
   light*=lerp(half3(.985,.95,1),half3(1,1,1),wrap);
   half4 c=half4(i.col*light + spec + edge*half3(.123,.071,.118),1);
   half luminous=saturate(_Lamp+_Garland*step(.76,i.col.g));
   c.rgb=lerp(c.rgb,half3(1.34,.768,.289)+pow(saturate(dot(v,n)),4)*half3(1.68,1.34,.574),luminous);
   UNITY_APPLY_FOG(i.fogCoord,c);
   return c;
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
}
Fallback "Diffuse"
}