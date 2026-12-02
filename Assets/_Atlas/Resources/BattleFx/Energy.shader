// Flowing energy on any mesh, line or trail: two scrolling noises eaten away by _Cut, a hot core and a coloured edge.
// _Opacity 0 = pure light, 1 = covers what is behind (dark smoke, night, ghosts).
Shader "Atlas/Battle/Energy"
{
    Properties
    {
        _Noise("Noise", 2D) = "gray" {}
        _Core("Core (linear HDR)", Vector) = (1,1,1,1)
        _Edge("Edge (linear HDR)", Vector) = (1,1,1,1)
        _Tiling("Tiling (layer 1 xy, layer 2 zw)", Vector) = (2,1,3,2)
        _Scroll("Scroll (layer 1 xy, layer 2 zw)", Vector) = (0.3,-1,-0.2,-1.6)
        _FadeV("Fade V (from bottom, from top)", Vector) = (0.1,0.1,0,0)
        _FadeU("Fade U (both sides)", Float) = 0
        _Cut("Cut", Float) = 0.3
        _Sharp("Edge softness", Float) = 0.12
        _Alpha("Alpha", Float) = 1
        _Opacity("Opacity", Float) = 0
        _Rim("Rim (1 = only edges, -1 = soft edges, 0 = flat)", Float) = 0
        _RimPower("Rim power", Float) = 2
        _Displace("Displacement (m)", Float) = 0
        _Shear("Shear (u per v: winds the noise around a funnel)", Float) = 0
        _Soft("Soft distance (m)", Float) = 0.3
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BattleFx.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Core, _Edge, _Tiling, _Scroll, _FadeV;
                float _FadeU, _Cut, _Sharp, _Alpha, _Opacity, _Rim, _RimPower, _Displace, _Shear, _Soft, _Cull;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 viewWS : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                if (_Displace != 0)
                {
                    float n = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, v.uv * _Tiling.xy * 0.5 + _Time.y * _Scroll.xy * 0.5, 0).r - 0.5;
                    p += v.normalOS * n * _Displace;
                }
                float3 ws = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(ws);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 wound = i.uv + float2(i.uv.y * _Shear, 0);
                float n1 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, wound * _Tiling.xy + _Time.y * _Scroll.xy).r;
                float n2 = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, wound * _Tiling.zw + _Time.y * _Scroll.zw).a;
                float n = n1 * 0.65 + n2 * 0.35;
                float mask = 1;
                if (_FadeV.x > 0) mask *= smoothstep(0, _FadeV.x, i.uv.y);
                if (_FadeV.y > 0) mask *= smoothstep(0, _FadeV.y, 1 - i.uv.y);
                if (_FadeU > 0) mask *= smoothstep(0, _FadeU, i.uv.x) * smoothstep(0, _FadeU, 1 - i.uv.x);
                float e = n + mask - 1;
                float a = smoothstep(_Cut, _Cut + _Sharp, e);
                float core = smoothstep(_Cut + _Sharp, _Cut + _Sharp + 0.22, e);
                float facing = saturate(abs(dot(normalize(i.normalWS + 1e-5), normalize(i.viewWS))));
                float rim = pow(max(1 - facing, 1e-4), max(_RimPower, 0.01));
                a *= (_Rim >= 0 ? lerp(1, rim, _Rim) : lerp(1, pow(max(facing, 1e-4), _RimPower), -_Rim)) * _Alpha * i.color.a * SoftEdge(i.positionCS, _Soft);
                float3 rgb = lerp(_Edge.rgb, _Core.rgb, core) * i.color.rgb;
                return half4(rgb * a, saturate(a * _Opacity));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
