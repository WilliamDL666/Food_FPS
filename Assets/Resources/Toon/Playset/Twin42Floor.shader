Shader "Neon/Playset/Twin42Floor"
{
    Properties { _Field ("Edge distances and skylight", 2D) = "white" {} }
    SubShader
    {
        Tags {"RenderType"="Opaque"}
        Pass
        {
            Tags {"LightMode"="ForwardBase"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            sampler2D _Field;
            struct vary { float4 pos:SV_POSITION; float2 p:TEXCOORD0; UNITY_FOG_COORDS(1) SHADOW_COORDS(2) };
            struct InputVert {float4 vertex:POSITION;};
            vary vert(InputVert v)
            {
                float4 p=v.vertex;
                vary o;o.pos=UnityObjectToClipPos(p);o.p=mul(unity_ObjectToWorld,p).xz;
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o,o.pos);return o;
            }
            float mask(float d, float r, float aa) { return 1-smoothstep(r-aa,r+aa,d); }
            half4 frag(vary i):SV_Target
            {
                float2 p=i.p;
                float3 field=tex2D(_Field,p/float2(168,120)+.5).rgb;
                float dist=field.r*6;
                float aa=clamp(.64*length(fwidth(p)),.013,.35);
                float2 q=(p+float2(.48,.3))/2.72;
                float2 grid=frac(q+.5)-.5;
                float2 d=abs(grid),tab=abs(frac(q)-.5);
                float2 seam=tab;
                if(d.y<.15 && tab.x<.1)seam.x=abs(length(float2(tab.x,grid.y-.028))-.076);
                if(d.x<.15 && tab.y<.1)seam.y=abs(length(float2(tab.y,grid.x+.028))-.076);
                float s=min(seam.x,seam.y);
                float fade=saturate(1-aa*4.2);
                half3 jam=half3(.869,.293,.406),mint=half3(.214,.677,.648);
                half3 plum=half3(.496,.335,.692),cocoa=half3(.638,.263,.192);
                half3 cream=half3(1,.812,.526);
                float east=smoothstep(41,58,p.x);
                float north=smoothstep(13,32,p.y)*smoothstep(-38,-10,p.x);
                float south=smoothstep(14,32,-p.y)*smoothstep(-37,-9,p.x);
                float inner=(1-smoothstep(14,27,abs(p.y)))*(1-smoothstep(14,37,abs(p.x)));
                half3 c=lerp(jam,half3(.302,.497,.85),east);
                c=lerp(c,mint,north);
                c=lerp(c,cocoa,south);
                c=lerp(c,plum,inner);
                c*=.921+.144*frac((floor(q.x)+floor(q.y))*.5);
                // 北岸汽水砖、南厂太妃砖，软垫主路上保留奶油缝。
                float2 tiles=p*.64;
                float2 cell=abs(frac(tiles)-.5);
                float grout=.5-max(cell.x,cell.y);
                float check=frac((floor(tiles.x)+floor(tiles.y))*.5)*2;
                half3 sugar=lerp(half3(1,.718,.423),half3(.408,.921,.828),north);
                half3 duo=lerp(c,sugar,check*.58);
                duo*=.91+.09*smoothstep(.001,.016+aa*.45,grout);
                float pattern=max(north,south);
                c=lerp(c,duo,pattern);
                c+=.084*mask(abs(grout-.027),.012,aa*.21)*pattern*fade;
                c*=1-.32*(1-smoothstep(.001,.014,s))*fade*(1-pattern);
                c+=.1*smoothstep(.005,.011,s)*(1-smoothstep(.011,.023,s))*fade*(1-pattern);
                // 路缘糖砖和两圈细边
                float rim=mask(dist,.69,aa);
                half3 curb=lerp(cream,lerp(half3(1,.18,.305),half3(.05,.58,.52),north),
                    .5+.5*sin((p.x+p.y)*1.98));
                c=lerp(c,curb,rim*.9);
                c=lerp(c,cream,.45*mask(abs(dist-1.08),.059,aa));
                // 圈边严格对应可交互半径 7 米。外围扇形刻度与内部白色甜点花边。
                float2 r=p-float2(37,p.y>0?34:-34);
                float t=length(r);
                float a=atan2(r.y,r.x);
                half3 glaze=lerp(half3(1,.509,.071),half3(.092,.883,.612),north);
                c=lerp(c,glaze,mask(t,6.97,aa)*.35);
                c=lerp(c,glaze,mask(abs(t-7),.39,aa));
                c=lerp(c,half3(1,.962,.816),mask(abs(t-7),.145,aa));
                c=lerp(c,cream,mask(abs(t-6.48),.11,aa)*smoothstep(-.2,.25,cos(a*36)));
                c=lerp(c,cream,mask(abs(t-1.8-.129*cos(a*9)),.085,aa));
                c=lerp(c,glaze,mask(t,1.39,aa)*.8);
                float stripe=mask(abs(frac((p.x+2)/3)-.5),.236,aa*.3)*mask(abs(p.y),.156,aa);
                c=lerp(c,cream,stripe*mask(p.x,-22,aa)*smoothstep(1,2,dist)*.87);
                // 转角前的奶油横道只占道口两米。
                float crossing=mask(abs(frac(p.y*.683)-.5),.179,aa*.446)*
                    max(mask(abs(p.x+56),1.46,aa)*mask(abs(p.y),4.5,aa),
                    max(mask(abs(p.x+44),1.21,aa)*mask(abs(abs(p.y)-25),4.79,aa),
                    mask(abs(p.x-25),1.15,aa)*mask(abs(abs(p.y)-41),3.55,aa)));
                c=lerp(c,half3(1,.919,.763),crossing*smoothstep(.93,1.83,dist)*.851);
                half shadow=SHADOW_ATTENUATION(i);
                c*=lerp(half3(.693,.581,.764),half3(1.09,.968,.952),smoothstep(.03,.96,field.g));
                c*=lerp(half3(.71,.605,.814),half3(1.12,1,.967),shadow);
                c*=lerp(half3(1,1,1),half3(.365,.215,.34),saturate(field.b));
                c*=lerp(half3(.42,.30,.45),half3(1,1,1),1-exp(-dist*1.77));
                half4 col=half4(c,1);UNITY_APPLY_FOG(i.fogCoord,col);return col;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
