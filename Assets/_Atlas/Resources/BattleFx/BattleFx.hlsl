// Shared by the battle effect shaders. Colours arrive as raw linear HDR vectors (BattleFx.Linear), never as Color properties.
#ifndef ATLAS_BATTLE_FX
#define ATLAS_BATTLE_FX

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

// r = soft clouds, g = cells, b = distance to the nearest cell border (cracks), a = fine ridges. Tiles. (BattleFx.Noise)
TEXTURE2D(_Noise);
SAMPLER(sampler_Noise);

// What the world behind the attacks is multiplied by right now (BattleScreenFx). Unset = no curtain.
float4 _AtlasCurtain;
float3 Curtain() { return _AtlasCurtain.a > 0.5 ? _AtlasCurtain.rgb : 1; }

// 0 where the surface touches the scene, 1 once it is `distance` metres in front of it.
float SoftEdge(float4 positionCS, float distance)
{
    float2 uv = GetNormalizedScreenSpaceUV(positionCS);
    float scene = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
    float self = LinearEyeDepth(positionCS.z, _ZBufferParams);
    return saturate((scene - self) / max(distance, 0.001));
}

#endif
