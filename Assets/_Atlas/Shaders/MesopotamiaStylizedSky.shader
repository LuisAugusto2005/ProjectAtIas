// Céu estilizado para o skybox: degradê quente no horizonte, sol com brilho e nuvens de borda nítida que andam devagar.
// O sol segue a luz direcional principal da cena.
Shader "Atlas/Mesopotamia/Stylized Sky"
{
    Properties
    {
        [Header(Ceu)]
        _ZenithColor("Zenite", Color) = (0.2, 0.42, 0.76, 1)
        _MidColor("Meio do ceu", Color) = (0.52, 0.72, 0.9, 1)
        _HorizonColor("Horizonte", Color) = (1, 0.82, 0.6, 1)
        _GroundColor("Abaixo do horizonte", Color) = (0.82, 0.71, 0.56, 1)
        _HorizonSharpness("Faixa do horizonte", Range(0.5, 8)) = 3.5

        [Header(Sol)]
        _SunColor("Sol", Color) = (1, 0.9, 0.72, 1)
        _SunSize("Tamanho do sol", Range(0.0005, 0.05)) = 0.006
        _SunGlow("Brilho em volta do sol", Range(0, 2)) = 0.7

        [Header(Nuvens)]
        _CloudColor("Nuvens (lado do sol)", Color) = (1, 0.96, 0.9, 1)
        _CloudShadow("Nuvens (sombra)", Color) = (0.74, 0.7, 0.78, 1)
        _CloudCoverage("Quantidade de nuvens", Range(0, 1)) = 0.42
        _CloudScale("Tamanho das nuvens", Float) = 1.4
        _CloudSpeed("Velocidade das nuvens", Float) = 0.006

        _Exposure("Exposicao", Range(0.3, 3)) = 1.05
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor, _MidColor, _HorizonColor, _GroundColor, _SunColor, _CloudColor, _CloudShadow;
                half _HorizonSharpness, _SunSize, _SunGlow, _CloudCoverage, _Exposure;
                float _CloudScale, _CloudSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float sum = 0.0, amp = 0.5;
                for (int o = 0; o < 4; o++) { sum += Noise(p) * amp; p = p * 2.03 + 17.1; amp *= 0.5; }
                return sum / 0.9375;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dir);
                float3 sunDir = normalize(_MainLightPosition.xyz);
                float up = d.y, h = saturate(up);
                float sunDot = dot(d, sunDir);

                // Degradê: zênite -> meio -> faixa quente no horizonte (mais forte do lado do sol)
                float3 sky = lerp(_MidColor.rgb, _ZenithColor.rgb, smoothstep(0.1, 0.8, h));
                sky = lerp(sky, _HorizonColor.rgb, pow(1.0 - h, _HorizonSharpness));
                sky += _HorizonColor.rgb * pow(saturate(sunDot), 5.0) * 0.3 * (1.0 - h);
                float3 col = up < 0.0 ? lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-up * 6.0)) : sky;

                // Sol e brilho
                float sun = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.6, sunDot);
                float glow = pow(saturate(sunDot), 64.0) * _SunGlow + pow(saturate(sunDot), 8.0) * _SunGlow * 0.2;
                col += _SunColor.rgb * (sun * 4.0 + glow);

                // Nuvens: projetadas num "teto", borda nítida para ficar estilizado
                if (up > 0.0)
                {
                    float2 uv = d.xz / (up + 0.2) * _CloudScale + _Time.y * _CloudSpeed * float2(1.0, 0.4);
                    float n = Fbm(uv);
                    float edge = 1.0 - _CloudCoverage;
                    float density = smoothstep(edge, edge + 0.06, n);
                    float inner = smoothstep(edge + 0.04, edge + 0.28, n);
                    float towardSun = saturate(dot(normalize(float3(d.x, 0.001, d.z)), normalize(float3(sunDir.x, 0.001, sunDir.z))) * 0.5 + 0.5);
                    float3 cloud = lerp(_CloudShadow.rgb, _CloudColor.rgb, saturate(towardSun * 0.55 + (1.0 - inner) * 0.6));
                    cloud += _SunColor.rgb * pow(saturate(sunDot), 10.0) * 0.7 * (1.0 - inner); // bordas acesas perto do sol
                    col = lerp(col, cloud, density * smoothstep(0.0, 0.22, up));
                }

                return half4(col * _Exposure, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
