// Battle particles. _Smoke 0: light, the vertex alpha carries brightness (BattleFx.Pack) so HDR survives Color32.
// _Smoke 1: lit puff whose alpha eats the cloud away instead of fading it; _Glow lights it from inside.
Shader "Atlas/Battle/Particle"
{
    Properties
    {
        _BaseMap("Shape", 2D) = "white" {}
        _Noise("Noise", 2D) = "gray" {}
        _Boost("Brightness at alpha 1", Float) = 8
        _Smoke("Smoke", Float) = 0
        _Glow("Inner glow (linear HDR)", Vector) = (0,0,0,0)
        _Soft("Soft distance (m)", Float) = 0.25
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+22" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BattleFx.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _Glow;
                float _Boost, _Smoke, _Soft;
            CBUFFER_END

            // uv.z = a stable random per particle (custom vertex stream); 0 on meshes and trails.
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float shape = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).a;
                float soft = SoftEdge(i.positionCS, _Soft);
                if (_Smoke < 0.5)
                {
                    float3 rgb = i.color.rgb * i.color.a * _Boost * shape * soft;
                    return half4(rgb, 0);
                }
                float2 p = i.uv.xy * 2 - 1;
                float ball = saturate(1 - dot(p, p));
                float n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv.xy * 0.45 + i.uv.z * 7.3 + _Time.y * 0.04).r;
                float fine = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv.xy * 1.1 + i.uv.z * 3.1 - _Time.y * 0.03).r;
                float body = sqrt(ball) * 0.8 + (n - 0.5) * 0.9 + (fine - 0.5) * 0.55 - 0.02;
                float cut = 1 - i.color.a;
                float a = smoothstep(cut, cut + 0.3, body) * saturate(i.color.a * 2.5) * soft * smoothstep(0, 0.15, ball);
                // A fake sphere lit from above, so puffs have volume against a bright or a dark sky.
                float up = p.y * 0.5 + 0.5;
                Light sun = GetMainLight();
                float3 light = SampleSH(float3(0, 1, 0)) + sun.color * saturate(sun.direction.y) * 0.45;
                light = max(light, 0.18) * lerp(1, Curtain(), 0.75);
                float3 rgb = i.color.rgb * light * lerp(0.5, 1.15, up * 0.6 + fine * 0.4);
                rgb += _Glow.rgb * smoothstep(0.35, 0.9, body) * i.color.a;
                return half4(rgb * a, a) * 0.85;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
