Shader "Neon/Playset/Icing facade" {
 Properties { _Jam("Syrup",Color)=(1,.42,.55,1) }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   half4 _Jam;
   struct vary {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;UNITY_FOG_COORDS(2)};
   vary vert(appdata_base v) {
     vary o;o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.n=UnityObjectToWorldNormal(v.normal);UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   half4 frag(vary i):SV_Target {
     float2 p=float2(i.n.x*i.world.z-i.n.z*i.world.x,i.world.y);
     half3 jam=_Jam.rgb;
     half h=frac(p.y/3.5);
     half arc=.5+.5*cos(p.x*4.1+sin(p.x*2));
     half band=1-smoothstep(.028,.052,abs(h-.91-.034*arc));
     half edge=smoothstep(.78,.815,h)*(1-smoothstep(.815,.91,h));
     half2 d=frac(p*.68+float2(.44*floor(p.y*.68),0))-.5;
     half dots=1-smoothstep(.021,.043,length(d));
     half3 col=jam*(.77+.215*smoothstep(.03,.34,h)-.14*edge)+dots*.05;
     col=lerp(col,half3(1,.755,.514),band);
     col*=(.7+.3*smoothstep(0,1.1,p.y))*(.91-.13*abs(i.n.x)+.10*i.n.y);
     half4 c=half4(col,1);UNITY_APPLY_FOG(i.fogCoord,c);return c;
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
 Fallback "Diffuse"
}
