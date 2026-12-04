Shader "Custom/URP_HologramBeam"
{
    Properties
    {
        [HDR] _BeamColor ("Beam Color", Color) = (0.05, 0.78, 1.0, 1)
        _Opacity ("Beam Opacity", Range(0, 0.6)) = 0.18
        _StripeDensity ("Stripe Density", Float) = 24.0
        _ScrollSpeed ("Scroll Speed", Float) = 1.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "HologramBeam"
            Blend SrcAlpha OneMinusSrcAlpha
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
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BeamColor;
                half _Opacity;
                half _StripeDensity;
                half _ScrollSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half verticalFade = pow(saturate(1.0h - IN.uv.y), 1.6h) * smoothstep(0.0h, 0.08h, IN.uv.y);
                half bands = 0.75h + 0.25h * sin((IN.uv.y * _StripeDensity) - _Time.y * _ScrollSpeed * 4.0h);
                half alpha = verticalFade * bands * _Opacity;
                return half4(_BeamColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
