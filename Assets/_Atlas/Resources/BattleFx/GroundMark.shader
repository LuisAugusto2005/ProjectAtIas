// A mark painted on whatever ground is inside a 1 x 1 x 1 box (scaled by the object), read from the depth texture:
// it follows steps and stones. _Mode 0 cracks, 1 rune circle, 2 water ripples, 3 dark pool, 4 shock ring,
// 5 machine (broken rings turning against each other).
Shader "Atlas/Battle/Ground Mark"
{
    Properties
    {
        _Noise("Noise", 2D) = "gray" {}
        _Color("Light (linear HDR)", Vector) = (1,1,1,1)
        _Dark("Darkening", Float) = 0.6
        _Mode("Mode", Float) = 0
        _Grow("Grow 0..1", Float) = 1
        _Alpha("Alpha", Float) = 1
        _Spin("Spin (rad/s)", Float) = 0
        _Seed("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BattleFx.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Dark, _Mode, _Grow, _Alpha, _Spin, _Seed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            float Band(float r, float at, float width) { return smoothstep(width, width * 0.35, abs(r - at)); }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float depth = SampleSceneDepth(screen);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 ws = ComputeWorldSpacePosition(screen, depth, UNITY_MATRIX_I_VP);
                float3 os = TransformWorldToObject(ws);
                float3 normal = normalize(cross(ddy(ws), ddx(ws)) + 1e-8);
                float ground = smoothstep(0.35, 0.65, abs(normal.y)) * smoothstep(0.5, 0.35, abs(os.y));
                float2 p = os.xz * 2;
                float r = length(p);
                clip(min(1 - r, ground - 0.001));

                float angle = atan2(p.y, p.x) + _Time.y * _Spin;
                float light = 0, dark = 0;
                // The pattern shrinks with distance: pick the mip by hand (derivatives break at depth edges).
                float radius = max(length(UNITY_MATRIX_M._m00_m10_m20) * 0.5, 0.1);
                float cells = 0.3 * clamp(radius / 3, 0.45, 1.3);   // small marks have few, wide cracks
                float texel = length(_WorldSpaceCameraPos - ws) * 0.0012 * cells * 256 / radius;
                float lod = clamp(log2(max(texel, 1)), 0, 4);
                float n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * 0.35 + _Seed, lod).r;

                if (_Mode < 0.5)
                {
                    // Cracks run along cell borders, thick at the centre, hairline at the tips, and open outward.
                    float border = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * cells + _Seed + (n - 0.5) * 0.08, lod).b;
                    float reach = _Grow * (0.75 + n * 0.5);
                    float w = 0.13 * saturate(1 - r / max(reach, 0.01));
                    float on = step(0.001, w);
                    float crack = smoothstep(w, w * 0.3, border) * on;
                    light = crack * saturate(1.4 - r);
                    dark = max(smoothstep(w * 2.4, w, border) * on, smoothstep(0.55, 0.0, r + (n - 0.5) * 0.5) * 0.7 * _Grow) * _Dark;
                }
                else if (_Mode < 1.5)
                {
                    // Rings, a stepped meander between them, and spokes inside.
                    float at = max(saturate(_Grow), 0.01);
                    light = Band(r, 0.94 * at, 0.018) + Band(r, 0.72 * at, 0.012) + Band(r, 0.3 * at, 0.01);
                    float2 cell = float2(frac(angle / 6.2831853 * 24), (r / at - 0.75) / 0.16);
                    float key = step(abs(cell.y - 0.12), 0.1) * step(0.2, cell.x) + step(abs(cell.x - 0.28), 0.08) * step(cell.y, 0.85)
                              + step(abs(cell.y - 0.85), 0.1) * step(0.2, cell.x) * step(cell.x, 0.8) + step(abs(cell.x - 0.76), 0.08) * step(0.4, cell.y) * step(cell.y, 0.9);
                    light += saturate(key) * step(0.001, cell.y) * step(cell.y, 0.999) * 0.8;
                    light += step(0.965, abs(cos(angle * 4))) * step(0.3 * at, r) * step(r, 0.72 * at) * 0.6;
                    light += smoothstep(at, 0.2, r) * 0.08;
                    dark = smoothstep(at, at * 0.6, r) * _Dark * 0.6;
                }
                else if (_Mode < 2.5)
                {
                    float wave = sin(r * 26 - _Time.y * 9 + n * 5);
                    light = smoothstep(0.86, 0.99, wave) * smoothstep(_Grow, _Grow * 0.4, r) * 0.35
                          + 0.8 * smoothstep(0.035, 0.0, abs(r - _Grow * (0.86 + n * 0.16))) * step(0.02, _Grow);
                    dark = smoothstep(_Grow, _Grow * 0.8, r + (n - 0.5) * 0.15) * _Dark;
                }
                else if (_Mode < 3.5)
                {
                    float edge = r + (SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * 0.5 + _Time.y * float2(0.09, 0.05), 0).r - 0.5) * 0.5;
                    dark = smoothstep(_Grow, _Grow * 0.55, edge) * _Dark;
                    light = smoothstep(0.1, 0.0, abs(edge - _Grow * 0.8)) * step(0.02, _Grow) * 0.55;
                }
                else if (_Mode > 4.5)
                {
                    float at = max(saturate(_Grow), 0.01), q = r / at;
                    float turn = angle / 6.2831853, back = (atan2(p.y, p.x) - _Time.y * _Spin * 0.6) / 6.2831853;
                    light = Band(q, 0.95, 0.016) * step(0.12, frac(turn * 6)) + Band(q, 0.84, 0.03) * step(0.45, frac(back * 32))
                          + Band(q, 0.62, 0.014) * step(0.3, frac(back * 4)) + Band(q, 0.5, 0.024) * step(0.5, frac(turn * 18)) + Band(q, 0.22, 0.016);
                    light += step(0.994, abs(cos(angle * 3))) * step(0.62, q) * step(q, 0.84) + step(0.9985, abs(cos(angle * 1.5 + 0.6))) * step(0.22, q) * step(q, 0.5) * 0.5;
                    dark = smoothstep(at, at * 0.6, r) * _Dark * 0.6;
                }
                else
                {
                    float front = _Grow * 0.97;
                    float tail = smoothstep(front - 0.24, front, r) * step(r, front);
                    light = tail * tail * tail * (0.1 + n * 0.75) + Band(r, front, 0.014);
                    dark = tail * _Dark * 0.5;
                }
                float k = ground * _Alpha;
                return half4(_Color.rgb * light * k, saturate(dark * k));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
