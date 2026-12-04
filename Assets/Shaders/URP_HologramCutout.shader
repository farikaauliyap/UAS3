Shader "Custom/URP_HologramCutout"
{
    Properties
    {
        _BaseMap ("Hologram Texture (RGBA)", 2D) = "white" {}
        [HDR] _HoloColor ("Highlight Cyan Color", Color) = (0.08, 1.35, 1.85, 1)
        _ShadowTint ("Deep Blue Shadow Tint", Color) = (0.02, 0.24, 0.56, 1)
        _ScanlineDensity ("Scanline Density", Float) = 240.0
        _ScanlineSpeed ("Scanline Speed", Float) = 8.0
        _FlickerSpeed ("Flicker Speed", Float) = 14.0
        _FlickerAmount ("Flicker Amount", Range(0, 0.25)) = 0.06
        _BottomFade ("Bottom Projection Fade", Range(0.01, 0.35)) = 0.12
        _Alpha ("Overall Opacity", Range(0.1, 1.0)) = 0.88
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
            Name "HologramCutout"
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _HoloColor;
                half4 _ShadowTint;
                half _ScanlineDensity;
                half _ScanlineSpeed;
                half _FlickerSpeed;
                half _FlickerAmount;
                half _BottomFade;
                half _Alpha;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                if (tex.a < 0.05h) discard;

                half lum = dot(tex.rgb, half3(0.299h, 0.587h, 0.114h));
                half tone = smoothstep(0.06h, 0.95h, lum);

                half scan = 0.82h + 0.18h * sin(IN.uv.y * _ScanlineDensity - _Time.y * _ScanlineSpeed);
                half sweepPos = frac(_Time.y * 0.26h);
                half sweep = smoothstep(0.09h, 0.0h, abs(IN.uv.y - sweepPos)) * 0.42h;
                half flicker = 1.0h - _FlickerAmount * (0.5h + 0.5h * sin(_Time.y * _FlickerSpeed) * cos(_Time.y * (_FlickerSpeed * 0.37h)));
                half bottomMask = smoothstep(0.0h, _BottomFade, IN.uv.y);

                half3 col = lerp(_ShadowTint.rgb, _HoloColor.rgb, tone) * (scan + sweep) * flicker;
                half alpha = saturate(tex.a * _Alpha * bottomMask * (0.74h + 0.26h * tone) * scan);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
