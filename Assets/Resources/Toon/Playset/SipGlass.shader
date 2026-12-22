Shader "Neon/Playset/TeaGlass"
{
    Properties { _Wave("Surface tilt",Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "DisableBatching"="True" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        struct v2f { float4 p:SV_POSITION; float3 obj:TEXCOORD0; float3 eye:TEXCOORD1; };
        float4 _Wave;
        v2f vert(appdata_base v){
            v2f o;
            o.p=UnityObjectToClipPos(v.vertex);
            o.obj=v.vertex.xyz;
            o.eye=ObjSpaceViewDir(v.vertex);
            return o;
        }
        half4 backtea(v2f i):SV_Target{
            float h=saturate(i.obj.y*10);
            return half4(lerp(half3(.67,.188,.07),half3(1,.59,.24),h),.95);
        }
        half4 tea(v2f i):SV_Target{
            float3 n=normalize(float3(i.obj.x,-.005,i.obj.z));
            float3 v=normalize(i.eye);
            float edge=1-saturate(dot(n,v));
            float w=i.obj.y-.063-dot(i.obj.xz,_Wave.xy)-.0016*sin(i.obj.x*64+_Wave.z);
            float milk=1-smoothstep(-.003,.002,w);
            float edgeTea=1-smoothstep(.0003,.0028,abs(w));
            float s=dot(normalize(v.xz),float2(n.z,-n.x));
            half shine=(1-smoothstep(.024,.066,abs(s+.64)))*smoothstep(.016,.025,i.obj.y)*(1-smoothstep(.078,.094,i.obj.y));
            shine+=.63*(1-smoothstep(.005,.029,abs(s-.69)))*smoothstep(.046,.053,i.obj.y)*(1-smoothstep(.079,.091,i.obj.y));
            half4 c=half4(lerp(half3(1,.77,.52),half3(1,.45,.129),milk),lerp(.23,.18,milk));
            float gloss=saturate(.78*pow(edge,1.9)+shine*.76+edgeTea*.26);
            c.rgb=lerp(c.rgb,half3(1,.983,.85),gloss);
            c.a=saturate(c.a+gloss);
            return c;
        }
        ENDCG
        Pass {
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment backtea
            ENDCG
        }
        Pass {
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment tea
            ENDCG
        }
    }
    Fallback Off
}

