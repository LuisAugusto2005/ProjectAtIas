// The flood: a wall of water with drawn foam lines, a foaming crest and light through the thin top.
// uv.x runs along the front; uv.y climbs the hollow face (0 at its foot), reaches the lip at 0.6 and goes down the back.
Shader "Atlas/Battle/Wave"
{
    Properties
    {
        _Noise("Noise", 2D) = "gray" {}
        _Deep("Deep (linear)", Vector) = (0.01,0.1,0.2,1)
        _Shallow("Shallow (linear HDR)", Vector) = (0.1,0.7,0.9,1)
        _Foam("Foam (linear HDR)", Vector) = (1.1,1.2,1.25,1)
        _Dissolve("Dissolve 0..1", Float) = 0
        _Alpha("Alpha", Float) = 0.93
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+12" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BattleFx.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Shallow, _Foam;
                float _Dissolve, _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float a1 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * 2.2, i.uv.y * 0.9 - t * 0.5)).r;
                // Long streaks drawn up the face toward the lip.
                float streak = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * 3.4 + a1 * 0.12, i.uv.y * 0.45 - t * 0.7)).r;
                float lace = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, float2(i.uv.x * 5 + a1 * 0.25, i.uv.y * 2.4 - t * 0.9)).b;
                float edge = min(smoothstep(0, 0.1, i.uv.x), smoothstep(0, 0.1, 1 - i.uv.x));
                clip(edge * 1.4 + a1 - 0.75 - _Dissolve * 1.6);

                float3 N = normalize(i.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                N *= dot(N, view) < 0 ? -1 : 1;
                Light sun = GetMainLight();
                float3 light = SampleSH(N) * 0.8 + sun.color * (0.35 + 0.4 * saturate(dot(N, sun.direction)));
                float fres = pow(max(1 - saturate(dot(N, view)), 1e-4), 3);

                light = max(light, 0.25) * lerp(1, Curtain(), 0.45);
                float high = saturate(1 - abs(i.uv.y - 0.6) / 0.6);          // 1 at the lip
                float face = step(i.uv.y, 0.6);
                float3 rgb = lerp(_Deep.rgb, _Shallow.rgb, saturate(high * high * 0.95 + (a1 - 0.5) * 0.35)) * light;
                rgb += _Shallow.rgb * (fres * 0.35 + face * pow(high, 4) * 0.45);   // light through the thin top
                float bands = smoothstep(0.6, 0.72, streak) * smoothstep(0.05, 0.5, high);
                float torn = (a1 - 0.5) * 0.3 + (streak - 0.5) * 0.35;
                float crest = smoothstep(0.86, 0.98, high + torn * 0.5);
                float base = smoothstep(0.1, 0.02, i.uv.y + torn * 0.12);
                float foam = saturate(crest + base * 0.9 + bands * 0.55 + smoothstep(0.07, 0.02, lace) * smoothstep(0.6, 0.95, high + torn) * 0.45);
                rgb = lerp(rgb, _Foam.rgb * light * 1.15, foam);
                float alpha = lerp(_Alpha, 1, foam) * smoothstep(0, 0.25, SoftEdge(i.positionCS, 0.5) + 0.05);
                return half4(rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
