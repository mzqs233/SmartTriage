Shader "SmartTriage/MedicalSkinFresnel"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.50, 0.72, 0.75, 0.24)
        _RimColor ("Rim Color", Color) = (0.23, 0.49, 0.53, 1.0)
        _RimPower ("Rim Power", Range(0.5, 6.0)) = 2.0
        _RimStrength ("Rim Strength", Range(0.0, 2.5)) = 0.85
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "SkinDepthPrepass"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct AttributesDepth
            {
                float4 positionOS : POSITION;
            };

            struct VaryingsDepth
            {
                float4 positionCS : SV_POSITION;
            };

            VaryingsDepth vertDepth(AttributesDepth IN)
            {
                VaryingsDepth OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 fragDepth(VaryingsDepth IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ForwardLitFresnel"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                half4 _EmissionColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float ndotv = saturate(dot(N, V));

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float ndotl = saturate(dot(N, L) * 0.45 + 0.55);
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), 28.0) * 0.22;

                float fresnel = pow(1.0 - ndotv, _RimPower);

                // On a bright clinical studio backdrop, blend cleanly from sheer sea-glass center
                // to a crisp anatomical contour rim so silhouette & inner organs both read clearly.
                half3 bodyCol = _BaseColor.rgb * (0.72 + 0.28 * ndotl) + mainLight.color * spec;
                half rimBlend = saturate(fresnel * _RimStrength);
                half3 finalRGB = lerp(bodyCol, _RimColor.rgb, rimBlend) + _EmissionColor.rgb * 0.7;

                half centerAlpha = _BaseColor.a * 0.42;
                half edgeAlpha = saturate(_BaseColor.a + fresnel * 0.62 + length(_EmissionColor.rgb) * 0.22);
                half finalAlpha = lerp(centerAlpha, edgeAlpha, saturate(fresnel * 1.45 + 0.12));

                return half4(finalRGB, saturate(finalAlpha));
            }
            ENDHLSL
        }
    }
}
