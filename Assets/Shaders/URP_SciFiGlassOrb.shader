Shader "Custom/URP_SciFiGlassOrb"
{
    Properties
    {
        _TintColor ("Glass Tint", Color) = (0.68, 0.90, 1.0, 1)
        [HDR] _RimColor ("Fresnel Rim Color", Color) = (0.32, 0.92, 1.35, 1)
        _FresnelPower ("Fresnel Power", Range(1.0, 6.0)) = 3.2
        _BaseAlpha ("Center Opacity", Range(0.0, 0.25)) = 0.05
        _RimAlpha ("Rim Opacity", Range(0.1, 0.95)) = 0.62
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
            Name "SciFiGlassOrb"
            Blend SrcAlpha OneMinusSrcAlpha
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
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                half4 _RimColor;
                half _FresnelPower;
                half _BaseAlpha;
                half _RimAlpha;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 normalWS = normalize(IN.normalWS);
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                half ndotv = saturate(dot(normalWS, viewDirWS));
                half fresnel = pow(1.0h - ndotv, _FresnelPower);

                // Subtle top specular highlight band for crisp glass realism
                half topSpec = pow(saturate(normalWS.y * 0.65h + 0.35h), 6.0h) * 0.14h;
                half3 col = lerp(_TintColor.rgb, _RimColor.rgb, fresnel) + half3(topSpec, topSpec, topSpec);
                half alpha = saturate(_BaseAlpha + fresnel * _RimAlpha + topSpec);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
