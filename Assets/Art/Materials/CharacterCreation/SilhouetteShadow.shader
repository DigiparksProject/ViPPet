// Soft shadow silhouette drawn on a quad behind the egg.
// _Silhouette is a white-on-black mask (see SilhouetteMask.shader).
// _ShrinkScale scales the shape around _Pivot (the egg's centre in quad UVs): as it shrinks,
// the shape is also blurred into a soft blob, so it reads as being pulled back into the egg.
Shader "ViPPet/SilhouetteShadow"
{
    Properties
    {
        [NoScaleOffset] _Silhouette ("Silhouette", 2D) = "black" {}

        _ShadowColor ("Shadow Color", Color) = (0.12, 0.1, 0.16, 0.7)
        _BlurRadius ("Blur Radius (UV)", Range(0, 0.05)) = 0.012

        _ShrinkScale ("Shrink Scale (XY)", Vector) = (1, 1, 0, 0)
        _Pivot ("Shrink Pivot (UV)", Vector) = (0.5, 0.33, 0, 0)
        _BlobLod ("Blob Blur When Shrunk (mip)", Range(0, 8)) = 5

        _NoiseSpeed ("Smoke Drift Speed", Float) = 0.35
        _Wobble ("Smoke Wobble Amount", Range(0, 0.03)) = 0.004
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "SilhouetteShadow"
            // Keep the destination alpha so the shadow never makes the frame see-through.
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Silhouette); SAMPLER(sampler_Silhouette);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShadowColor;
                float4 _ShrinkScale;
                float4 _Pivot;
                float _BlurRadius;
                float _BlobLod;
                float _NoiseSpeed;
                float _Wobble;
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
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // 9-tap blur of the mask's red channel at the given mip level.
            float SampleMask(float2 uv, float lod)
            {
                float r = _BlurRadius;
                float m = SAMPLE_TEXTURE2D_LOD(_Silhouette, sampler_Silhouette, uv, lod).r * 4.0;
                m += SAMPLE_TEXTURE2D_LOD(_Silhouette, sampler_Silhouette, uv + float2( r, 0), lod).r * 2.0;
                m += SAMPLE_TEXTURE2D_LOD(_Silhouette, sampler_Silhouette, uv + float2(-r, 0), lod).r * 2.0;
                m += SAMPLE_TEXTURE2D_LOD(_Silhouette, sampler_Silhouette, uv + float2(0,  r), lod).r * 2.0;
                m += SAMPLE_TEXTURE2D_LOD(_Silhouette, sampler_Silhouette, uv + float2(0, -r), lod).r * 2.0;
                m += SAMPLE_TEXTURE2D_LOD(_Silhouette, sampler_Silhouette, uv + float2( r,  r), lod).r;
                m += SAMPLE_TEXTURE2D_LOD(_Silhouette, sampler_Silhouette, uv + float2(-r,  r), lod).r;
                m += SAMPLE_TEXTURE2D_LOD(_Silhouette, sampler_Silhouette, uv + float2( r, -r), lod).r;
                m += SAMPLE_TEXTURE2D_LOD(_Silhouette, sampler_Silhouette, uv + float2(-r, -r), lod).r;
                return m / 16.0;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 scale = max(_ShrinkScale.xy, 0.001);
                float smallest = min(scale.x, scale.y);

                // Scale the shape around the egg's centre.
                float2 uv = _Pivot.xy + (input.uv - _Pivot.xy) / scale;

                // Gentle ambient wobble so the shadow feels alive.
                float t = _Time.y * _NoiseSpeed;
                float2 wobble = float2(ValueNoise(input.uv * 4.0 + t), ValueNoise(input.uv * 4.0 - t + 5.2)) - 0.5;
                uv += wobble * (_Wobble * 2.0);

                // The smaller the shape, the blurrier it gets, collapsing into a soft blob.
                float lod = _BlobLod * saturate(1.0 - smallest);
                float mask = SampleMask(uv, lod);

                // Fade out the last bit so it vanishes cleanly into the egg.
                mask *= saturate(smallest * 6.0);

                return half4(_ShadowColor.rgb, _ShadowColor.a * saturate(mask));
            }
            ENDHLSL
        }
    }
}
