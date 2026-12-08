// The level exit portal (LevelExitPortalVisual). One unlit URP shader, procedural, no textures, four modes:
// 0 vortex: a dark window into space with a log-spiral of light, stars drawn inward and a bright rim;
// 1 dot: a soft round glow (particles); 2 solid: vertex colour (the hologram globe's lines);
// 3 ripples: rings running outward on the floor ("step in here").
// Premultiplied blending: the vortex body covers what is behind it, every glow adds light (HDR, so bloom picks it up).
// Lives in Resources so builds include it without a material asset.
Shader "Atlas/Portal"
{
    Properties
    {
        [Enum(Vortex,0,Dot,1,Solid,2,Ripples,3)] _Mode("Mode", Float) = 0
        [HDR] _Color("Glow", Color) = (0.5, 1.6, 2.2, 1)
        _Deep("Deep", Color) = (0.02, 0.05, 0.16, 1)
        _Open("Open", Range(0, 1)) = 1
        _Spin("Spin", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Portal"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Mode;
                half4 _Color;
                half4 _Deep;
                half _Open;
                half _Spin;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.color = input.color;
                o.uv = input.uv;
                return o;
            }

            float Hash(float2 c) { return frac(sin(dot(c, float2(12.9898, 78.233))) * 43758.5453); }

            half4 Vortex(float2 p)
            {
                float t = _Time.y * _Spin;
                float open = max(_Open, 0.001);
                // The ellipse sits inside the quad (its halo would otherwise be cut by the quad's edges).
                float edge = 1.0 - smoothstep(0.86, 1.0, length(p));
                float r = length(p) * 1.14 / open;
                float a = atan2(p.y, p.x);
                float lr = log(r + 0.04);

                float inside = 1.0 - smoothstep(0.86, 0.98, r);
                // Two counter-turning log spirals: light pours toward the centre.
                float s1 = 0.5 + 0.5 * sin(a * 3.0 + lr * 4.5 + t * 1.7);
                float s2 = 0.5 + 0.5 * sin(a * 5.0 - lr * 7.0 - t * 2.4);
                float swirl = pow(s1 * s2, 1.6) * smoothstep(0.05, 0.85, r);
                // Stars carried inward along the spiral (log(r) shifts with time, so they fall toward the core).
                float2 q = float2(a / 6.28318 * 46.0, lr * 7.0 + t * 1.3);
                float2 cell = floor(q);
                float h = Hash(cell);
                float star = step(0.88, h) * smoothstep(0.32, 0.0, length(frac(q) - 0.5)) * (0.55 + 0.45 * sin(t * 5.0 + h * 60.0));
                float core = exp(-r * r * 9.0);
                float rim = exp(-pow((r - 0.93) / 0.05, 2.0));
                float halo = exp(-pow((r - 0.93) / 0.16, 2.0)) * 0.35;

                float3 glow = _Color.rgb * (swirl * 0.9 + star * 1.4 * inside + core * 1.3) * inside
                            + _Color.rgb * (rim * 2.2 + halo) * (0.85 + 0.15 * sin(t * 3.0 + a * 2.0));
                float3 body = _Deep.rgb * inside;
                float alpha = inside * 0.94;
                return half4((body * alpha + glow) * edge, alpha * edge);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                if (_Mode < 0.5) return Vortex(p);
                if (_Mode < 1.5)
                {
                    float d = exp(-dot(p, p) * 4.5) * input.color.a;
                    return half4(input.color.rgb * _Color.rgb * d, 0);
                }
                if (_Mode < 2.5) return half4(input.color.rgb * _Color.rgb * input.color.a, 0);

                float r = length(p);
                float k = frac(r * 2.2 - _Time.y * 0.55);
                float band = smoothstep(0.0, 0.08, k) * (1.0 - smoothstep(0.08, 0.32, k));
                float fade = (1.0 - smoothstep(0.55, 1.0, r)) * smoothstep(0.08, 0.25, r);
                float centre = exp(-r * r * 14.0) * 0.5;
                return half4(_Color.rgb * (band * fade + centre) * input.color.a * _Open, 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
