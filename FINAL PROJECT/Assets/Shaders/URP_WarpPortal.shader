Shader "Grafkom/URP/WarpPortal"
{
    Properties
    {
        [HDR] _CoreColor ("Core Color", Color) = (0.35, 1.4, 2.2, 1.0)
        [HDR] _RimColor ("Rim Color", Color) = (0.55, 0.25, 1.6, 1.0)
        _SwirlSpeed ("Swirl Speed", Range(-5.0, 5.0)) = 1.6
        _ArmCount ("Spiral Arms", Range(1.0, 12.0)) = 5.0
        _EdgeSoftness ("Edge Softness", Range(0.05, 1.0)) = 0.35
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
            Name "WarpPortal"
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _RimColor;
                float _SwirlSpeed;
                float _ArmCount;
                float _EdgeSoftness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                if (r > 1.0) discard;

                float angle = atan2(p.y, p.x);
                float t = _Time.y * _SwirlSpeed;

                float spiral1 = sin(angle * _ArmCount - r * 14.0 + t * 2.2) * 0.5 + 0.5;
                float spiral2 = sin(angle * (_ArmCount + 2.0) + r * 9.0 - t * 1.4) * 0.5 + 0.5;
                float ripple = sin(r * 24.0 - t * 4.0) * 0.5 + 0.5;

                float energy = saturate(spiral1 * 0.65 + spiral2 * 0.35);
                energy = pow(energy, 1.6) * (0.65 + 0.35 * ripple);

                float edgeMask = smoothstep(1.0, 1.0 - _EdgeSoftness, r);
                float centerGlow = exp(-r * r * 6.5) * 0.9;

                half3 col = lerp(_RimColor.rgb, _CoreColor.rgb, saturate(1.0 - r * 0.85 + centerGlow));
                half alpha = saturate((energy * 0.78 + centerGlow) * edgeMask);
                return half4(col * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
