// Multiplies the whole picture drawn so far (the world, its water and its own particles) by _AtlasCurtain. The attacks
// draw after it, so they keep their full light while everything else goes dark. Driven by BattleScreenFx.
Shader "Atlas/Battle/Curtain"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+4" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BattleFx.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = float4(v.positionOS.xy * 2, UNITY_NEAR_CLIP_VALUE, 1); // a unit quad over the whole screen
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { return half4(Curtain(), 1); }
            ENDHLSL
        }
    }
    FallBack Off
}
