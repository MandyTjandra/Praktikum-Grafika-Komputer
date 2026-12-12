Shader "Grafkom/URP/PlanetAtmosphere"
{
    Properties
    {
        [HDR] _AtmosphereColor ("Atmosphere Color", Color) = (0.25, 0.72, 1.4, 1.0)
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 3.2
        _Intensity ("Intensity", Range(0.0, 4.0)) = 1.35
        _SunDirection ("Sun Direction", Vector) = (0.4, 0.6, -0.5, 0.0)
        _NightSideMin ("Night Side Minimum", Range(0.0, 1.0)) = 0.18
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
            Name "AtmosphereRim"
            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _AtmosphereColor;
                half _FresnelPower;
                half _Intensity;
                float4 _SunDirection;
                half _NightSideMin;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                half ndotv = saturate(dot(N, V));
                half rim = pow(1.0h - ndotv, _FresnelPower);

                float3 sunDir = normalize(_SunDirection.xyz);
                half sunTerm = saturate(dot(N, sunDir) * 0.5h + 0.5h);
                half dayMask = lerp(_NightSideMin, 1.0h, sunTerm);

                half alpha = saturate(rim * _Intensity * dayMask * _AtmosphereColor.a);
                half3 col = _AtmosphereColor.rgb * (rim * _Intensity * dayMask);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
