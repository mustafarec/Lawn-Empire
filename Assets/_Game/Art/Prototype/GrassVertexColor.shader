Shader "Lawn Empire/Grass Vertex Color"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _UncutColor("Uncut Grass", Color) = (0.20, 0.56, 0.13, 1)
        _CutColor("Cut Grass", Color) = (0.13, 0.34, 0.09, 1)
        _CutMask("Cut Mask", 2D) = "black" {}
        _MaskTexelSize("Mask Texel Size", Vector) = (0.033, 0.022, 30, 45)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            TEXTURE2D(_CutMask);
            SAMPLER(sampler_CutMask);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _UncutColor;
                half4 _CutColor;
                float4 _MaskTexelSize;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;
                half rawCut = SAMPLE_TEXTURE2D_LOD(_CutMask, sampler_CutMask, input.uv, 0).r;
                half cutAmount = smoothstep(0.18h, 0.82h, rawCut);
                input.positionOS.y += lerp(0.055h, 0.012h, cutAmount);
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half rawCut = SAMPLE_TEXTURE2D(_CutMask, sampler_CutMask, input.uv).r;
                half cutAmount = smoothstep(0.18h, 0.82h, rawCut);
                float2 lawnPosition = input.positionWS.xz;

                half broadVariation = sin(lawnPosition.x * 2.7 + sin(lawnPosition.y * 1.9)) * 0.045h;
                half fineVariation = sin(lawnPosition.x * 11.3 + lawnPosition.y * 7.1) * 0.018h;
                half uncutVariation = broadVariation + fineVariation;
                half cutStripe = sin(lawnPosition.x * 2.15) * 0.045h;

                half3 uncutGrass = _UncutColor.rgb * (1.0h + uncutVariation);
                half3 cutGrass = _CutColor.rgb * (1.0h + cutStripe);
                half3 grass = lerp(uncutGrass, cutGrass, cutAmount) * _BaseColor.rgb;

                Light mainLight = GetMainLight();
                half lighting = saturate(dot(normalize(input.normalWS), mainLight.direction)) * 0.48h + 0.52h;
                return half4(grass * mainLight.color * lighting, 1);
            }
            ENDHLSL
        }
    }
}
