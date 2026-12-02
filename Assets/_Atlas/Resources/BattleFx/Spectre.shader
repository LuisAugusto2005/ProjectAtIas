// Solid bodies made of power: serpents, crystals, bricks, rocks. Lit, with a glowing rim, optional scales,
// glowing veins, and a dissolve with a burning edge. Vertex colour multiplies the body.
Shader "Atlas/Battle/Spectre"
{
    Properties
    {
        _Noise("Noise", 2D) = "gray" {}
        _Body("Body (linear)", Vector) = (0.2,0.2,0.2,1)
        _RimColor("Rim (linear HDR)", Vector) = (0,0,0,0)
        _RimPower("Rim power", Float) = 3
        _Veins("Veins (linear HDR)", Vector) = (0,0,0,0)
        _Scales("Scales", Float) = 0
        _Dissolve("Dissolve 0..1", Float) = 0
        _Flat("Faceted", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "BattleFx.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Body, _RimColor, _Veins;
                float _RimPower, _Scales, _Dissolve, _Flat;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; float3 positionOS : TEXCOORD3; half fog : TEXCOORD4; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = v.positionOS.xyz;
                o.uv = v.uv;
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 q = i.positionOS.xz * 0.6 + i.positionOS.y * float2(0.37, 0.53);
                float4 n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, q);
                float keep = n.r * 0.7 + n.a * 0.3;
                float burn = _Dissolve * 1.15 - 0.05;
                clip(keep - burn);

                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 facet = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)) + 1e-8);
                facet *= dot(facet, view) < 0 ? -1 : 1;
                float3 smoothN = normalize(i.normalWS + 1e-5);
                smoothN *= dot(smoothN, view) < 0 ? -1 : 1;
                float3 N = normalize(lerp(smoothN, facet, _Flat));

                Light sun = GetMainLight();
                float3 light = SampleSH(N) + sun.color * saturate(dot(N, sun.direction)) * 0.8;
                light = max(light, 0.35);
                float3 body = _Body.rgb * i.color.rgb;
                if (_Scales > 0)
                {
                    // Overlapping scales: each row shifted half a scale, dark under the lip of the one before.
                    float2 s = i.uv * float2(10, _Scales);
                    s.x += 0.5 * fmod(floor(s.y), 2);
                    float2 f = frac(s) - float2(0.5, 0);
                    float d = length(f * float2(1, 0.85));
                    body *= lerp(0.35, 1.25, smoothstep(0.62, 0.3, d));
                }
                float rim = pow(max(1 - saturate(dot(N, view)), 1e-4), _RimPower);
                float vein = smoothstep(0.1, 0.02, n.b);
                float3 glow = _RimColor.rgb * rim + _Veins.rgb * vein;
                glow += (_RimColor.rgb * 2 + _Veins.rgb) * smoothstep(0.1, 0.0, keep - burn) * step(0.001, _Dissolve);
                // Drawn with the world, under the curtain: the glow must come out of it whole, the body half.
                float3 curtain = max(Curtain(), 0.06);
                float3 rgb = body * light / sqrt(curtain) + glow / curtain;
                rgb = MixFog(rgb, i.fog);
                return half4(rgb, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
