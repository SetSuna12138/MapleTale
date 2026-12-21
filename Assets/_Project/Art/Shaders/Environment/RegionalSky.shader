Shader "MapleTale/RegionalSky"
{
    Properties
    {
        _Day ("Village", 2D) = "white" {}
        _Stars ("Moonless night", 2D) = "black" {}
        _Solar ("Sun direction and daylight", Vector) = (0,0.84,-0.54,1)
        _Fog ("Grove", 2D) = "gray" {}
        _Storm ("Rain clouds", 2D) = "gray" {}
        _Weather ("Forest, clouds, rain, drift", Vector) = (0,0,0,0)
        _Horizon ("Horizon", Color) = (0.6,0.77,0.85,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Day); SAMPLER(sampler_Day);
            TEXTURE2D(_Stars);
            TEXTURE2D(_Fog);
            TEXTURE2D(_Storm);
            CBUFFER_START(UnityPerMaterial)
                float4 _Weather;
                float4 _Solar;
                half4 _Horizon;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.ray = positionOS;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float2 uv = float2(0.5 - atan2(d.z,d.x) * 0.15915494 + _Weather.w,
                    0.5 + asin(clamp(d.y,-1.0,1.0)) * 0.31830989);
                half3 day = SAMPLE_TEXTURE2D(_Day,sampler_Day,uv).rgb;
                half3 grove = SAMPLE_TEXTURE2D(_Fog,sampler_Day,uv).rgb;
                half3 rain = SAMPLE_TEXTURE2D(_Storm,sampler_Day,uv).rgb;
                half3 stars = SAMPLE_TEXTURE2D(_Stars,sampler_Day,float2(uv.x - _Weather.w,uv.y)).rgb;
                float daylight = _Solar.w;
                float dusk = 1.0 - smoothstep(0.012,0.28,abs(_Solar.y));
                float visibility = (1.0 - _Weather.y) * (1.0 - 0.82 * _Weather.x);
                float alignment = dot(d,_Solar.xyz);
                half3 sky = lerp(stars,day,daylight);
                sky = lerp(sky,grove * lerp(0.48,1.0,daylight),_Weather.x * lerp(0.82,0.94,daylight));
                sky = lerp(sky,rain * lerp(0.35,1.0,daylight),_Weather.y * lerp(0.80,0.94,_Weather.x));
                sky *= (1.0 - 0.18 * _Weather.z) * (1.0 - 0.32 * dusk);
                float warmth = dusk * visibility * (0.3 + 0.7 * saturate(alignment));
                half3 twilight = lerp(half3(1.0,0.29,0.08), half3(0.27,0.10,0.32), smoothstep(0.0,0.55,d.y));
                sky = lerp(sky,twilight,warmth * (1.0 - smoothstep(0.1,0.8,d.y)));
                sky = lerp(_Horizon.rgb, sky, smoothstep(-0.04,0.23,d.y));
                float disk = smoothstep(0.99950,0.99966,abs(alignment));
                float halo = pow(saturate(abs(alignment)),160.0);
                half3 glow = alignment > 0.0 ? lerp(half3(1,0.91,0.66),half3(1,0.45,0.15),dusk)
                    : half3(0.62,0.79,1.0);
                sky += glow * (disk + halo * 0.23) * visibility * smoothstep(0.0,0.09,d.y);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
