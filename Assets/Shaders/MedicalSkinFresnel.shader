Shader "SmartTriage/MedicalSkinFresnel"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.45, 0.78, 0.92, 0.28)
        _RimColor ("Rim Color", Color) = (0.42, 0.88, 1.0, 1.0)
        _RimPower ("Rim Power", Range(0.5, 6.0)) = 2.4
        _RimStrength ("Rim Strength", Range(0.0, 2.5)) = 1.15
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
            Name "ForwardLitFresnel"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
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
                float ndotl = saturate(dot(N, L) * 0.55 + 0.45);
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), 36.0) * 0.45;

                float fresnel = pow(1.0 - ndotv, _RimPower);

                half3 bodyCol = _BaseColor.rgb * (0.45 + 0.55 * ndotl) + mainLight.color * spec;
                half3 rimCol = _RimColor.rgb * fresnel * _RimStrength;
                half3 finalRGB = bodyCol + rimCol + _EmissionColor.rgb;

                // Keep center very clear so internal organs read cleanly, while sculpted rims pop crisply
                half centerAlpha = _BaseColor.a * 0.52;
                half edgeAlpha = saturate(_BaseColor.a + fresnel * 0.68 + length(_EmissionColor.rgb) * 0.25);
                half finalAlpha = lerp(centerAlpha, edgeAlpha, saturate(fresnel * 1.35 + 0.15));

                return half4(finalRGB, saturate(finalAlpha));
            }
            ENDHLSL
        }
    }
}
