Shader "MapleTale/ForestWard"
{
    Properties { _Pulse ("Seconds, strength, ring, tail", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            Cull Off
            ZWrite Off
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Pulse;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float glint : TEXCOORD1; };
            Varyings Vert(float3 pos : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.glint = 0;
                if (_Pulse.w > .5)
                {
                    float t = _Pulse.x;
                    float seed = dot(pos, float3(1.72, 5.31, 2.41));
                    float phase = seed + t * (2.6 + .75 * cos(seed));
                    float fall = (1.62 + .39 * sin(seed)) * t;
                    pos += float3(.72 * sin(phase) - .46*t, -fall + .2*cos(phase*2), .54*cos(phase)+.24*t);
                    float3 blade = float3(uv.x, .35*abs(uv.x) + .12*uv.y*uv.y, uv.y);
                    float s,c;
                    sincos(phase, s, c);
                    blade.xy = mul(float2x2(c,-s,s,c), blade.xy);
                    sincos(phase*.69, s, c);
                    blade.yz = mul(float2x2(c,-s,s,c), blade.yz);
                    pos += blade * (.14 + .055*sin(seed));
                    o.glint = smoothstep(-.2,.65,pos.y) * (.55 + .8*pow(abs(c), 6));
                }
                o.positionCS = TransformObjectToHClip(pos);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Pulse.x;
                if (_Pulse.w > .5)
                {
                    half vein = 1 - smoothstep(0,.05,abs(i.uv.x));
                    half3 leaf = lerp(half3(1.18,.43,.04), half3(1.6,1.28,.4), vein + .23*i.uv.y);
                    return half4(leaf * i.glint * _Pulse.y, 0);
                }
                half3 jade = half3(.095, .98, .54);
                half3 gold = half3(1.6, 1.18, .39);
                half3 light;
                if (_Pulse.z > .5)
                {
                    float a = i.uv.x * 6.2831853;
                    float y = i.uv.y;
                    float ripple = .042*sin(21*a-7*t) + .026*sin(47*a+5*t);
                    float d = y - .68 - ripple;
                    float crest = exp(-abs(d)*65);
                    float trail = exp(-abs(d+.33)*24);
                    float veil = sin(y*3.1415926) * (.54 + .25*sin(78*a+9*y+4*t));
                    light = jade * (.67*veil + .57*trail) + gold * crest;
                }
                else
                {
                    float2 p = i.uv*2-1;
                    float r = length(p);
                    float a = atan2(p.y, p.x + .00001);
                    float rays = pow(saturate(.5+.5*cos(13*a+.6*sin(7*a)+t)), 9);
                    float filaments = pow(saturate(.5+.5*cos(39*a-1.7*t)), 18);
                    float shaft = exp(-abs(p.x)*21) + 1.7*exp(-abs(p.x)*112);
                    float crown = exp(-r*5) * (1.25+rays*3+filaments);
                    float halo = exp(-abs(r-.52*saturate(t*2.7))*63) * saturate(1-t);
                    light = jade * (crown + shaft*.65) + gold * (halo + exp(-r*13)*2 + shaft*.38);
                    light *= 1-smoothstep(.5,1,r);
                }
                return half4(light * _Pulse.y, 0);
            }
            ENDHLSL
        }
    }
}
