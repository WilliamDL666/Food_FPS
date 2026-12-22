Shader "Neon/Playset/SugarSurface" {
 Properties { _Hue("Base color",Color)=(.2,.86,.78,1) _Other("Second",Color)=(.4,.97,.87,1) _Mode("Mode",Float)=0 }
 SubShader { Tags {"RenderType"="Opaque"}
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 struct v2f {float4 pos:SV_POSITION;float3 world:TEXCOORD0; UNITY_FOG_COORDS(1)};
 float4 _Hue,_Other;
 float _Mode;
 v2f vert(float4 v:POSITION){v2f o;o.pos=UnityObjectToClipPos(v);o.world=mul(unity_ObjectToWorld,v).xyz; UNITY_TRANSFER_FOG(o,o.pos); return o;}
 half4 frag(v2f i):SV_Target {
   float2 p=i.world.xz;
   float2 uv=p*.825;
   float2 d=abs(frac(uv)-.5);
   float edge=.5-max(d.x,d.y);
   half4 c=lerp(_Hue,_Other,frac((floor(uv.x)+floor(uv.y))*.5)*2);
   float width=max(fwidth(uv.x)+fwidth(uv.y),.006);
   c.rgb*=.79+.21*smoothstep(.002,.026+width,edge);
   c.rgb+=.045*(1-smoothstep(.004,.011+width,abs(edge-.035)));
   if(_Mode>0.5) {
     float2 q=p*float2(1.94,4.8);
     float t=_Time.y*1.4;
     float a=sin(q.x+sin(q.y+t))+.6*cos(q.y*.81-t+sin(q.x*.8-t));
     float b=sin(q.y*2.15+sin(q.x*1.77+t)+a+t*.42);
     float gleam=pow(saturate(.46+.22*a+.223*b),9);
     float caustic=1-smoothstep(.012,.142,abs(a+.32*b));
     float border=1-smoothstep(.04,.58,2.45-abs(p.y-52.25)+.055*b);
     c.rgb=lerp(_Hue.rgb,_Other.rgb,.44+.2*a)+gleam*half3(.94,.78,.52)+caustic*.062+border*(.24+.17*a);
   }
   UNITY_APPLY_FOG(i.fogCoord,c);
   return half4(c.rgb,1);
 }
 ENDCG
 }
 }}
