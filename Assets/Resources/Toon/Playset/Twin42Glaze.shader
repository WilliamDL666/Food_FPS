Shader "Neon/Playset/Twin42Glaze"
{
    Properties { _Pendant ("Pendant",Float)=0 _Horizon ("Backdrop",Float)=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            half _Pendant,_Horizon;
            struct MeshIn { float4 vertex:POSITION; float3 normal:NORMAL; half4 col:COLOR; };
            struct Interp {
                float4 pos:SV_POSITION; half3 normal:TEXCOORD0; float3 ws:TEXCOORD1; half3 col:COLOR;
                UNITY_FOG_COORDS(2)
                SHADOW_COORDS(3)
            };
            Interp vert(MeshIn v)
            {
                Interp o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.ws=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.col=v.col.rgb;
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Interp i):SV_Target
            {
                half3 n=normalize(i.normal+half3(.00001,.00001,0));
                half3 eye=normalize(_WorldSpaceCameraPos.xyz-i.ws);
                n=dot(n,eye)<0?-n:n;
                half3 l=normalize(_WorldSpaceLightPos0.xyz);
                half3 h=normalize(l+eye);
                half ndl=dot(l,n);
                half up=n.y*.5+.5;
                half sun=smoothstep(-.53,1,ndl);
                half shadow=SHADOW_ATTENUATION(i);
                half edge=1-saturate(dot(n,eye));
                half glaze=edge*edge*edge;
                half3 key=half3(1.04,.855,.617);
                half3 sky=half3(.801,.742,.994);
                half3 bounce=half3(.894,.422,.629);
                half3 wallLight=lerp(bounce,sky,smoothstep(-.68,.96,n.y));
                float high=smoothstep(.09,7.8,i.ws.y);
                half3 paint=i.col;
                half white=smoothstep(.49,.94,min(paint.r,paint.g));
                half3 shade=wallLight*(.56+.22*high+.145*up);
                half3 dir=sky*(.07+.13*up)+key*sun*(.819-.141*white);
                half3 lit=(shade+dir*shadow)*lerp(half3(.816,.726,.895),half3(1,1,1),shadow);
                half ao=.544+.456*smoothstep(-.11,.68,i.ws.y);
                half broad=pow(saturate(dot(n,h)),12);
                half spot=pow(saturate(dot(n,h)),74);
                half soft=pow(saturate(dot(n,normalize(half3(.07,.72,.4)+eye))),19);
                half3 color=paint*lit*ao;
                color+=((.125*broad+.226*spot)*shadow+.069*soft)*lerp(half3(1,.846,.798),1,white);
                color+=half3(.302,.179,.202)*glaze*(.17+.83*up);
                // 窗内的暖光和独立的糖灯串
                color+=half3(.014,.009,.001)*(.22+.78*up);
                half window=smoothstep(.924,.99,paint.r)*smoothstep(.31,.45,paint.g)*(1-smoothstep(.24,.39,paint.b));
                color=lerp(color,half3(1.51,.738,.272)+.134*high,window*.66);
                half bulb=step(.88,paint.r)*step(.614,paint.g)*(1-step(.36,paint.b))*_Pendant;
                color=lerp(color,half3(2.31,1.55,.534)+1.42*pow(saturate(dot(n,eye)),5),bulb);
                half4 result=half4(color,1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                result.rgb=lerp(result.rgb,lerp(color,half3(.951,.432,.79),.3),_Horizon*.84);
                return result;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback "Diffuse"
}
