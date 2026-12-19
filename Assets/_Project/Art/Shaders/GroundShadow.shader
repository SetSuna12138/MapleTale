Shader "MapleTale/GroundShadow"
{
    Properties
    {
        _Color ("Shadow", Color) = (0.12, 0.075, 0.16, 0.48)
        _Opacity ("Opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Opacity;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = uv * 2 - 1;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float falloff = saturate(1 - dot(i.uv, i.uv));
                return half4(_Color.rgb, _Color.a * _Opacity * falloff * falloff);
            }
            ENDHLSL
        }
    }
}
