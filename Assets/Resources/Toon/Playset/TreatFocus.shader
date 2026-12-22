Shader "Neon/Playset/TreatFocus"
{
    Properties { _Mix("Focus",Range(0,1))=0 }
    SubShader
    {
        Pass
        {
            ZWrite Off Cull Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #include "UnityCG.cginc"
            #pragma vertex vert
            #pragma fragment frag
            struct vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            sampler2D _TreatSoft;
            float _Mix;
            vary vert(appdata_base v)
            {
                vary o;
                o.pos=mul(UNITY_MATRIX_P,float4(0,0,-1.16,1));
                o.pos.xy=v.vertex.xy*(2*o.pos.w);
                o.uv=v.vertex.xy+.5;
                #if UNITY_UV_STARTS_AT_TOP
                o.uv.y=1-o.uv.y;
                #endif
                return o;
            }
            half4 frag(vary i):SV_Target
            {
                float2 d=float2(.006,.009);
                float2 uv=clamp(i.uv,.013,.987);
                half3 c=tex2D(_TreatSoft,uv).rgb*2;
                c+=tex2D(_TreatSoft,uv+d).rgb;
                c+=tex2D(_TreatSoft,uv-d).rgb;
                c+=tex2D(_TreatSoft,uv+float2(-d.x,d.y)).rgb;
                c+=tex2D(_TreatSoft,uv+float2(d.x,-d.y)).rgb;
                c*=.166667;
                half vignette=saturate(1.88*dot(i.uv-.5,i.uv-.5));
                c=lerp(c,half3(.102,.038,.135),.35+.43*vignette);
                return half4(c,.93*_Mix);
            }
            ENDCG
        }
    }
    Fallback Off
}
