// 新网格读线性顶点色。旧的贴图模型保留原 UV 和底色。
// 稳定的柔光与边缘高光，避免不同街区的彩灯把奶油染成一整块橙色。
Shader "Neon/MarketGlaze"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _UseTexture ("Textured", Float) = 0
        _Gloss ("Glaze", Range(0,1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct Input {
                float4 pos : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float4 color : COLOR;
                float2 uv : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _UseTexture, _Gloss;
            Varyings vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.normal = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal));
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 key = normalize(half3(-.46,.75,.53));
                half wrap = saturate(dot(key,n)*.65+.48);
                half3 base = lerp(i.color.rgb, tex2D(_MainTex,i.uv).rgb, _UseTexture);
                half3 light = lerp(half3(.40,.29,.48),half3(1.18,1.07,.93),wrap);
                half rim = pow(1-saturate(abs(n.z)),3) * saturate(n.x*.65+n.y*.75+.3);
                half spec = pow(saturate(dot(normalize(key+half3(0,0,1)),n)),42);
                half4 c = half4(base*light + half3(1,.52,.27)*rim*.53 + spec*_Gloss,1);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
