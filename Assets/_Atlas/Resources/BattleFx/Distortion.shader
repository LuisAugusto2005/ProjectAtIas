// Bends the picture behind it (needs the URP Opaque Texture; BattleFx skips it when that is off).
// _Ring 1 = a shock ring on a quad, 0 = heat haze / wind flowing along the mesh.
Shader "Atlas/Battle/Distortion"
{
    Properties
    {
        _Noise("Noise", 2D) = "gray" {}
        _Strength("Strength", Float) = 0.06
        _Ring("Ring", Float) = 1
        _Width("Ring width", Float) = 0.35
        _Scroll("Haze scroll", Vector) = (0,1,0,0)
        _Light("Extra light on the edge (linear HDR)", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+8" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BattleFx.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Scroll, _Light;
                float _Strength, _Ring, _Width;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float2 p = i.uv * 2 - 1;
                float2 offset;
                float mask;
                if (_Ring > 0.5)
                {
                    float r = length(p);
                    float band = saturate(1 - abs(r - (1 - _Width * 0.5)) / (_Width * 0.5));
                    mask = band * band * (3 - 2 * band);
                    offset = p / max(r, 0.001) * mask;
                }
                else
                {
                    float2 n = float2(SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv * 1.5 + _Time.y * _Scroll.xy).r,
                                      SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv * 1.5 + 0.37 + _Time.y * _Scroll.xy).r) - 0.5;
                    mask = smoothstep(0, 0.3, i.uv.y) * smoothstep(0, 0.3, 1 - i.uv.y);
                    offset = n * 2 * mask;
                }
                mask *= SoftEdge(i.positionCS, 0.2);
                offset *= _Strength * float2(_ScreenParams.y / _ScreenParams.x, 1);
                float3 rgb = SampleSceneColor(screen - offset) * Curtain() + _Light.rgb * mask;
                return half4(rgb, saturate(mask * 4));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
