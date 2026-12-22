Shader "Neon/Playset/Twin42Token"
{
    Properties { _MainTex ("Badge",2D)="white" {} _Tint ("Color", Color)=(1,1,1,1) _Halo ("Ring",Float)=0 }
    SubShader
    {
        Tags {"Queue"="Transparent+3" "RenderType"="Transparent"}
        ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Tint;
            half _Halo;
            half4 frag(v2f_img i):SV_Target
            {
                if(_Halo>.5)
                {
                    float2 xy=i.uv-.5;float d=length(xy);
                    half core=1-smoothstep(.003,.017,abs(d-.377));
                    half rad=1-smoothstep(.001,.094,abs(d-.38));
                    half dots=smoothstep(.944,.99,cos(atan2(xy.y,xy.x)*16))*(1-smoothstep(.004,.015,abs(d-.443)));
                    return half4(_Tint.rgb*1.12+core*.42,(core*.86+rad*.42+dots)*_Tint.a);
                }
                return tex2D(_MainTex,i.uv)*_Tint;
            }
            ENDCG
        }
    }
}
