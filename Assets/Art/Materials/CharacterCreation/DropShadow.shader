// Soft round shadow on the ground under an egg. Drawn on a quad lying flat at the egg's base.
// _Opacity is driven per egg (it fades when the egg hops or starts to glow).
Shader "ViPPet/DropShadow"
{
    Properties
    {
        _Color ("Shadow Color", Color) = (0.04, 0.05, 0.09, 0.6)
        _Softness ("Softness", Range(0.01, 1)) = 0.65
        _CoreDarkness ("Darker Middle", Range(0, 1)) = 0.35
        _Opacity ("Opacity", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "DropShadow"
            // Keep the destination alpha so the shadow never makes the frame see-through.
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Softness;
                float _CoreDarkness;
                float _Opacity;
            CBUFFER_END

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

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float r = length(input.uv);
                // Soft edge, and a bit darker where the egg touches the ground.
                float shadow = 1.0 - smoothstep(1.0 - _Softness, 1.0, r);
                shadow *= lerp(1.0 - _CoreDarkness, 1.0, saturate(1.0 - r * 1.6));
                return half4(_Color.rgb, _Color.a * shadow * _Opacity);
            }
            ENDHLSL
        }
    }
}
