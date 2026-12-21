Shader "MapleTale/BridgeDragon"
{
    Properties
    {
        _BaseMap ("Scales", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _EmissionMap ("Fissures", 2D) = "black" {}
        _Eye ("Aperture, focus, gaze", Vector) = (0,0,0,0)
        _Veil ("Reveal", Range(0,1)) = 1
        _Threat ("Reach, charge, seconds, recoil", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Eye;
                float4 _Threat;
                float _Veil;
            CBUFFER_END
            struct Attributes
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                half4 mask : COLOR;
            };
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 pos : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tangent : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half3 maskFog : TEXCOORD4;
                float3 world : TEXCOORD5;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = v.pos;
                // Keep the skull rigid. The neck trails the turn, anchored away from the deck.
                float neck = smoothstep(4.0, 18.0, v.pos.x);
                float angle = neck * (0.87 - 0.69 * _Threat.x + 0.13 * _Threat.w
                    + 0.055 * sin(_Threat.z * 1.3 - v.pos.x * 0.21));
                float s, c;
                sincos(angle, s, c);
                float2x2 bend = float2x2(c, s, -s, c);
                float2 pivot = float2(3.0, -3.0);
                v.pos.xz = pivot + mul(bend, v.pos.xz - pivot);
                v.pos.y -= neck * (3.4 * _Threat.x + 1.6 * _Threat.y);
                v.normal.xz = mul(bend, v.normal.xz);
                v.tangent.xz = mul(bend, v.tangent.xz);
                o.world = TransformObjectToWorld(v.pos);
                o.clipPos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.tangent = half4(TransformObjectToWorldDir(v.tangent.xyz), v.tangent.w * GetOddNegativeScale());
                o.maskFog = half3(v.mask.rg, ComputeFogFactor(o.clipPos.z));
                o.uv = v.uv;
                return o;
            }

            half3 Iris(float2 p, half3 lid)
            {
                // Eyelids meet on a curved seam. Most of the travel is in the upper lid.
                float arch = saturate(1 - p.x * p.x);
                float y = p.y + .085 * arch - .045 * p.x;
                float gap = min(.65 * arch * _Eye.x - y, .45 * arch * _Eye.x + y);
                float aperture = smoothstep(.001, .035, gap);
                float2 d = p - _Eye.zw;
                float r = length(d);
                float a = atan2(d.y, d.x + .00001);
                float fibres = .54 + .24 * sin(83*a + 5*sin(9*a) + 8*r) + .16 * sin(137*a - 11*r);
                float slit = lerp(.19, .046, _Eye.y) * saturate(1 - pow(abs(d.y) / .47, 1.6));
                float edge = max(abs(d.x) - slit, abs(d.y) - .47);
                float gold = exp(-22 * abs(edge));
                half3 iris = half3(2.7, .052, .012) * fibres * (1 - smoothstep(.32, .85, r));
                iris += half3(2.4, .36, .025) * gold + half3(.16, .002, .001);
                iris *= smoothstep(-.005, .009, edge) * smoothstep(0, .13, gap);
                float2 glint = d - float2(-.16, .18);
                iris += half3(2.1, 1.35, .84) * exp(-480 * dot(glint, glint));
                lid *= .42 + .58 * smoothstep(0, .04, abs(gap));
                lid += half3(.24, .007, .002) * exp(-45 * abs(gap)) * _Eye.x;
                return lerp(lid, iris, aperture);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float noise = frac(52.982 * frac(dot(floor(i.clipPos.xy), float2(.06711056, .00583715))));
                clip(_Veil - noise);
                half3 n = normalize(i.normal);
                half3 t = normalize(i.tangent.xyz);
                half3 b = cross(n, t) * i.tangent.w;
                half3 detail = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv));
                n = normalize(n * detail.z + (t * detail.x + b * detail.y) * .72);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                Light key = GetMainLight();
                half rim = pow(1 - saturate(dot(view,n)), 3);
                half3 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half cracks = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).r;
                half value = dot(baseColor, half3(.299,.587,.114));
                half3 scales = lerp(baseColor, value * half3(.42,.84,.91), .74);
                half3 skin = scales * (.29 + .48 * saturate(dot(n,key.direction)) * key.color);
                skin += rim * half3(.028,.105,.126) + half3(.005,.012,.014);
                skin += half3(.24,.008,.002) * _Eye.x * exp(-1.7 * length(i.pos));
                half3 color = skin + cracks * half3(.14,.008,.002) * _Eye.x;
                float throat = length((i.pos - float3(-3,-5,-1)) * float3(.20,.32,.22));
                float current = .5 + .5 * sin(throat * 10 + _Threat.z * 6.4);
                float front = smoothstep(0, .35, 4.2 * _Threat.y + throat - 3.3);
                float heat = _Threat.y * (.6 + .4 * current);
                color += half3(2.9,.14,.018) * cracks * heat * front;
                color += half3(1.8,.19,.025) * exp(-throat * throat) * heat * heat;
                if (i.maskFog.x > .5)
                    color = Iris(i.pos.xy, skin * .35 + half3(.012,.025,.028));
                else if (i.maskFog.y > .5)
                    color = skin * .35;
                float wave = smoothstep(27.18, 27.29, _Threat.z) * (1 - smoothstep(27.3, 28.65, _Threat.z));
                color += wave * (half3(.12,.74,.42) * rim + half3(.72,.65,.24) *
                    saturate(dot(n, normalize(float3(.12,.45,1)))) * (.32 + value));
                return half4(MixFog(lerp(unity_FogColor.rgb, color, _Veil), i.maskFog.z), 1);
            }
            ENDHLSL
        }
    }
}
