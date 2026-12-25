// Fake volumetric light: an additive cone under a lamp. Bright where you look across the
// beam, fading at the top, towards the floor, at its silhouette and softly where it meets
// geometry (scene depth), so it never shows a hard edge.
Shader "Horror/LightShaft"
{
    Properties
    {
        [HDR] _Color ("Colour (alpha = strength)", Color) = (1, 0.9, 0.75, 0.05)
        _EdgePower ("Edge softness", Range(0.5, 8)) = 2.5
        _FadeTop ("Fade-in at the top", Range(0.01, 1)) = 0.12
        _DepthFade ("Depth fade distance", Range(0.01, 4)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Shaft"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _EdgePower;
                half _FadeTop;
                half _DepthFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.viewWS = GetWorldSpaceViewDir(p.positionWS);
                o.uv = input.uv;
                o.screenPos = ComputeScreenPos(p.positionCS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half facing = abs(dot(normalize(i.normalWS), normalize(i.viewWS)));
                half edge = pow(saturate(facing), _EdgePower);
                half along = i.uv.y;                                  // 0 at the lamp, 1 at the floor
                half fade = saturate(along / _FadeTop) * (1.0h - along) * (1.0h - along);

                float2 suv = i.screenPos.xy / i.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float depth = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                half soft = saturate((sceneDepth - depth) / _DepthFade);

                return half4(_Color.rgb * (_Color.a * edge * fade * soft), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
