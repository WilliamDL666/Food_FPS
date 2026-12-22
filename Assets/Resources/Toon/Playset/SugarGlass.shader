Shader "Neon/Playset/SugarGlass" {
 Properties { _Tint("Colour",Color)=(1,.68,.36,.29) }
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Pass { ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #include "UnityCG.cginc"
 #pragma vertex vert
 #pragma fragment frag
 half4 _Tint;
 struct v2f{float4 p:SV_POSITION; float3 v:TEXCOORD0; float3 normal:TEXCOORD1;};
 v2f vert(float4 p:POSITION,float3 n:NORMAL){v2f o;o.p=UnityObjectToClipPos(p);o.v=WorldSpaceViewDir(p);o.normal=UnityObjectToWorldNormal(n);return o;}
 half4 frag(v2f i):SV_Target{
 float3 n=normalize(i.normal),v=normalize(i.v);
 half edge=pow(1-saturate(abs(dot(n,v))),2.2);
 half shine=pow(saturate(dot(n,normalize(v+float3(-.54,.77,.32)))),45);
 return half4(_Tint.rgb+.4*edge+shine*.9,saturate(_Tint.a+edge*.72+shine*.52));
 }
 ENDCG
 }
 }}
