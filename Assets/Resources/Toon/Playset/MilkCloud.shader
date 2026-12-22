Shader "Neon/Playset/MilkCloud"
{
 Properties { _Swirl ("Milk noise", 3D) = "" {} }
 SubShader
 {
  Tags { "Queue"="Transparent+28" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
  Pass
  {
   Cull Front ZWrite Off ZTest Always
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
   sampler3D _Swirl;
   float4 _BaseRadius, _Steam;
   struct Data {float4 pos:SV_POSITION;float4 screen:TEXCOORD0;float3 w:TEXCOORD1;};
   Data vert(float4 v:POSITION)
   {
       Data o;o.pos=UnityObjectToClipPos(v);
       o.screen=ComputeScreenPos(o.pos);o.w=mul(unity_ObjectToWorld,v).xyz;return o;
   }
   float4 frag(Data i):SV_Target
   {
       // 先求视线在气团中的起止距离，场景深度负责裁掉隔墙背面的雾。
       float3 eye=_WorldSpaceCameraPos.xyz;
       float3 ray=normalize(i.w-eye);
       float3 off=eye-_BaseRadius.xyz;
       float r=_BaseRadius.w;
       float h=_Steam.x;
       float3 extent=float3(r*1.065,h*.57,r*1.065);
       float3 origin=off-float3(0,h*.501,0);
       float3 inv=1/(ray+step(0,ray)*2.e-6-1.e-6);
       float3 lo=(-extent-origin)*inv,hi=(extent-origin)*inv;
       float3 low=min(lo,hi),high=max(lo,hi);
       float depth=SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screen));
       float scene=LinearEyeDepth(depth)/max(.01,dot(ray,-UNITY_MATRIX_V[2].xyz));
       float nearT=max(0,max(low.x,max(low.z,low.y)));
       float farT=min(scene,min(high.x,min(high.y,high.z)));
       clip(farT-nearT-.002);
       float time=_Time.y*_Steam.z;
       float stride=(farT-nearT)/12;
       float d=nearT+stride*.39;
       float trans=1, lighting=0;
       float3 shift=float3(time*.026,-time*.113,time*.036);
       float centerDist=length(off.xz);
       float inside=(centerDist<r&&off.y>-.32&&off.y<h)?1:0;
       [unroll] for(int k=0;k<12;k++)
       {
           float3 p=off+ray*d;
           float y=p.y/h;
           float3 uv=p/float3(max(3.25,r*.9),max(3.31,h*1.18),max(3.25,r*.9));
           float n=tex3Dlod(_Swirl,float4(uv*.81+shift,0)).r;
           float m=tex3Dlod(_Swirl,float4(uv*1.97-shift*.62,0)).r;
           float billow=saturate(.72*n+.28*m+.16*(m-.5));
           float side=length(p.xz)/r;
           float shape=.93-side+.435*(billow-.5)-.196*pow(saturate(y),3.0);
           float ceiling=.675+.51*billow-y-.233*side*side;
           float a=smoothstep(-.054,.154,shape)*smoothstep(-.02,.14,ceiling)*smoothstep(-.06,.073,y);
           float density=a*_Steam.w*(.47+billow+.24*smoothstep(.31,.65,n))*lerp(1,smoothstep(.82,2.67,d),inside);
           float absorbed=1-exp(-density*stride);
           lighting+=trans*absorbed*saturate(.133+.39*y+.525*billow+.25*(m-.5)+.064*p.z/r);
           trans*=1-absorbed;d+=stride;
       }
       float alpha=1-trans;
       float level=saturate(lighting/max(.01,alpha));
       float3 shade=lerp(float3(.635,.592,.819),float3(.84,.36,.61),_Steam.y);
       float3 bright=lerp(float3(1,.982,.936),float3(1,.85,.925),_Steam.y);
       float3 col=lerp(shade,bright,smoothstep(.03,.84,level));
       col+=.025*smoothstep(.59,.725,level);
       #ifndef UNITY_COLORSPACE_GAMMA
       col=GammaToLinearSpace(col);
       #endif
       return float4(col,alpha);
   }
   ENDCG
  }
 }
}
