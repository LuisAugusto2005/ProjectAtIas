// Água de rio para URP: correnteza seguindo o UV do mesh (x = metros rio abaixo, y = metros para o lado),
// cor que escurece com a profundidade, lodo de rio barrento, espuma na margem, reflexo do céu e refração.
// Precisa de "Depth Texture" (e "Opaque Texture" para a refração) ligados no URP Asset ou na câmera.
Shader "Atlas/Mesopotamia/River Water"
{
    Properties
    {
        [Header(Cor da agua)]
        _ShallowColor("Cor rasa (A = opacidade)", Color) = (0.42, 0.56, 0.44, 0.3)
        _DeepColor("Cor funda (A = opacidade)", Color) = (0.16, 0.29, 0.24, 0.93)
        _SiltColor("Cor do lodo", Color) = (0.48, 0.42, 0.28, 1)
        _SiltAmount("Lodo (rio barrento)", Range(0, 1)) = 0.35
        _DepthMaxDistance("Profundidade ate ficar opaca (m)", Float) = 2.2

        [Header(Correnteza e ondas)]
        _FlowSpeed("Velocidade da correnteza (m por s)", Float) = 0.7
        _WaveScale("Escala das ondulacoes", Float) = 0.45
        _WaveStrength("Forca das ondulacoes", Range(0, 2)) = 0.55
        _WaveHeight("Altura das ondas (m)", Range(0, 0.2)) = 0.035

        [Header(Reflexo e refracao)]
        _Smoothness("Lisura", Range(0, 1)) = 0.9
        _ReflectionStrength("Reflexo do ceu", Range(0, 1)) = 0.65
        _SpecularStrength("Brilho do sol", Range(0, 5)) = 2.5
        [Toggle(_REFRACTION_ON)] _Refraction("Refracao (precisa do Opaque Texture)", Float) = 1
        _RefractionStrength("Distorcao do fundo", Range(0, 0.1)) = 0.025

        [Header(Espuma)]
        _FoamColor("Cor da espuma", Color) = (0.93, 0.91, 0.84, 1)
        _FoamDistance("Largura da espuma na margem (m)", Float) = 0.7
        _FoamStreaks("Rastros de espuma na correnteza", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "RiverWater"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _REFRACTION_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _SiltColor;
                half4 _FoamColor;
                half _SiltAmount;
                float _DepthMaxDistance;
                float _FlowSpeed;
                float _WaveScale;
                half _WaveStrength;
                float _WaveHeight;
                half _Smoothness;
                half _ReflectionStrength;
                half _SpecularStrength;
                half _Refraction;
                half _RefractionStrength;
                float _FoamDistance;
                half _FoamStreaks;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half3 tangentWS : TEXCOORD3;
                half3 bitangentWS : TEXCOORD4;
                half fogFactor : TEXCOORD5;
            };

            float2 Hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return -1.0 + 2.0 * frac(sin(p) * 43758.5453);
            }

            // Ruído de gradiente, mais ou menos entre -0.7 e 0.7
            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = dot(Hash22(i), f);
                float b = dot(Hash22(i + float2(1, 0)), f - float2(1, 0));
                float c = dot(Hash22(i + float2(0, 1)), f - float2(0, 1));
                float d = dot(Hash22(i + float2(1, 1)), f - float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Duas camadas descendo o rio em velocidades diferentes, assim o padrão "evolui" em vez de só deslizar
            float RippleHeight(float2 uv, float t)
            {
                float2 p = uv * _WaveScale;
                float flow = t * _FlowSpeed * _WaveScale;
                float h = Noise(p + float2(-flow, 0));
                h += 0.5 * Noise(p * 2.3 + float2(-flow * 1.6, t * 0.15));
                return h;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y;
                positionWS.y += sin(positionWS.x * 0.9 + t * 1.4) * cos(positionWS.z * 0.75 + t * 1.1) * _WaveHeight;

                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = input.uv;
                o.normalWS = normals.normalWS;
                o.tangentWS = normals.tangentWS;
                o.bitangentWS = normals.bitangentWS;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float2 uv = input.uv;

                // Normal das ondulações por diferenças finitas
                const float e = 0.08;
                float h0 = RippleHeight(uv, t);
                float hx = RippleHeight(uv + float2(e, 0), t);
                float hy = RippleHeight(uv + float2(0, e), t);
                float2 slope = float2(hx - h0, hy - h0) / e;
                float3 normalTS = normalize(float3(-slope * _WaveStrength, 1.0));
                half3 normalWS = normalize(normalTS.x * input.tangentWS + normalTS.y * input.bitangentWS + normalTS.z * input.normalWS);

                // Profundidade: distância entre a superfície da água e o que está atrás dela
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float waterEye = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float depth = max(0.0, sceneEye - waterEye);
                float depthT = saturate(depth / _DepthMaxDistance);
                half edge = saturate(depth / 0.12); // suaviza a linha onde a água encosta na margem

                half3 waterColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);
                waterColor = lerp(waterColor, _SiltColor.rgb, _SiltAmount * depthT);
                half opacity = lerp(_ShallowColor.a, _DeepColor.a, depthT) * edge;

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half shadow = mainLight.shadowAttenuation;
                half3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 ambient = SampleSH(input.normalWS);
                half NdotL = saturate(dot(input.normalWS, mainLight.direction));
                half3 litWater = waterColor * (ambient + mainLight.color * NdotL * lerp(0.35, 1.0, shadow));

            #if defined(_REFRACTION_ON)
                float2 refractUV = screenUV + normalTS.xy * _RefractionStrength * saturate(depth * 0.5);
                float refractEye = LinearEyeDepth(SampleSceneDepth(refractUV), _ZBufferParams);
                if (refractEye < waterEye) refractUV = screenUV; // não puxa para dentro da água o que está na frente dela
                half3 color = lerp(SampleSceneColor(refractUV), litWater, opacity);
                half alpha = 1.0;
            #else
                half3 color = litWater;
                half alpha = opacity;
            #endif

                // Reflexo do céu (fresnel) e brilho do sol
                half3 reflectDir = reflect(-viewDir, normalWS);
                half3 sky = GlossyEnvironmentReflection(reflectDir, 1.0h - _Smoothness, 1.0h);
                half fresnel = 0.02 + 0.98 * pow(1.0 - saturate(dot(normalWS, viewDir)), 5.0);
                half reflection = saturate(fresnel * _ReflectionStrength) * edge;
                color = lerp(color, sky, reflection);

                half3 halfDir = normalize(mainLight.direction + viewDir);
                half spec = pow(saturate(dot(normalWS, halfDir)), exp2(8.0 * _Smoothness + 1.0)) * _SpecularStrength * shadow * edge;
                color += mainLight.color * spec;

                // Espuma: na margem (água rasa) e em rastros longos que descem com a correnteza
                float shore = 1.0 - saturate(depth / _FoamDistance);
                float foamNoise = Noise(uv * 1.7 + float2(-t * _FlowSpeed * 1.2, t * 0.1)) * 0.5 + 0.5;
                half foam = saturate((shore - foamNoise) * 4.0);
                float streak = Noise(float2(uv.x * 0.18 - t * _FlowSpeed * 0.18, uv.y * 1.4));
                foam = max(foam, smoothstep(0.32, 0.5, streak) * _FoamStreaks * (1.0 - shore));
                half3 foamLit = _FoamColor.rgb * (ambient + mainLight.color * lerp(0.4, 1.0, shadow));
                color = lerp(color, foamLit, foam * _FoamColor.a);

            #if !defined(_REFRACTION_ON)
                alpha = saturate(alpha + reflection + spec + foam * _FoamColor.a);
            #endif

                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
