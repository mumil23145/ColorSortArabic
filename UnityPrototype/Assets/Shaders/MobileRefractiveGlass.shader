Shader "ColorSortArabic/Mobile Refractive Glass"
{
    Properties
    {
        _Tint ("Glass Tint", Color) = (0.68, 0.83, 0.94, 0.38)
        _RimColor ("Edge Reflection", Color) = (0.68, 0.9, 1, 1)
        _RefractionStrength ("Refraction Strength", Range(0, 0.04)) = 0.012
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.72
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "MobileGlass"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _RimColor;
                half _RefractionStrength;
                half _RimStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float4 screenPosition : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.screenPosition = ComputeScreenPos(positionInputs.positionCS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 screenUV = input.screenPosition.xy / max(input.screenPosition.w, 0.0001);
                half3 normalVS = TransformWorldToViewDir(normalize(input.normalWS));
                float2 refractedUV = screenUV + normalVS.xy * _RefractionStrength;
                half3 background = SampleSceneColor(saturate(refractedUV));

                half3 viewDirection = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half facing = saturate(dot(normalize(input.normalWS), viewDirection));
                half rim = pow(1.0h - facing, 3.0h);
                half3 transmitted = background * lerp(half3(1, 1, 1), _Tint.rgb, 0.24h);
                half3 color = lerp(transmitted, _RimColor.rgb, saturate(rim * _RimStrength));
                half alpha = saturate(_Tint.a + rim * 0.48h);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
