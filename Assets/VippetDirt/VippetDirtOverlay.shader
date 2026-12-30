// Dirt layer drawn on top of the Vippet's body when hygiene is low.
// It is a second material on the body renderer and multiplies (darkens) what the toon shader drew,
// so the toon shading underneath is untouched. Added and removed at runtime by VippetDirtLayer.
// Part of the stand-alone VippetDirt feature: delete the VippetDirt folder to remove it.
Shader "ViPPet/VippetDirtOverlay"
{
    Properties
    {
        [Header(Set by VippetDirtLayer at runtime)]
        _Dirtiness ("Dirtiness (0 clean, 0.5 = 30% hygiene, 1 filthy)", Range(0, 1)) = 0

        [Header(Grime  overall greyish brown tint)]
        _GrimeColor ("Grime Tint", Color) = (0.78, 0.70, 0.60, 1)
        _GrimeStrength ("Grime Strength", Range(0, 1)) = 0.7

        [Header(Dirt patches)]
        _PatchColor ("Patch Color", Color) = (0.42, 0.32, 0.22, 1)
        _PatchStrength ("Patch Strength", Range(0, 1)) = 0.85
        _PatchScale ("Patch Size (higher = smaller patches)", Float) = 7
        _PatchSoftness ("Patch Edge Softness", Range(0.01, 0.5)) = 0.1
        _MaxCoverage ("Patch Coverage When Filthy", Range(0, 1)) = 0.65

        [Header(More dirt low on the body)]
        _LowerBodyBias ("Lower Body Bias", Range(0, 1)) = 0.35
        _BodyHeight ("Body Height (m, from the model's pivot)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "VippetDirt"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Blend DstColor Zero     // multiply: only darkens, white = no change
            ZWrite Off
            ZTest LEqual
            Offset -1, -1           // same mesh as the body: win the depth tie
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Dirtiness;
                half4 _GrimeColor;
                half _GrimeStrength;
                half4 _PatchColor;
                half _PatchStrength;
                float _PatchScale;
                half _PatchSoftness;
                half _MaxCoverage;
                half _LowerBodyBias;
                float _BodyHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float  height     : TEXCOORD1;   // 0 at the pivot (feet), 1 at _BodyHeight
            };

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
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Blotchy noise in 0..1: big shapes plus finer, smudgy detail.
            float Fbm(float2 p)
            {
                float v = 0.0;
                v += 0.55 * ValueNoise(p);
                v += 0.30 * ValueNoise(p * 2.13 + 17.1);
                v += 0.15 * ValueNoise(p * 4.37 + 41.7);
                return v;
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = input.uv;
                // World height above the model's pivot. Uses world space so it stays put while the skin animates.
                float pivotY = TransformObjectToWorld(float3(0, 0, 0)).y;
                o.height = (positionWS.y - pivotY) / max(_BodyHeight, 0.001);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float d = saturate(_Dirtiness);

                // Overall grime: fades in over the first half (60% -> 30% hygiene), then stays.
                half grime = _GrimeStrength * saturate(d * 2.0);
                half3 tint = lerp(half3(1, 1, 1), _GrimeColor.rgb, grime);

                // Patches. UV-based so they stick to the skin while it animates.
                float n = Fbm(input.uv * _PatchScale);
                n += (0.5 - saturate(input.height)) * _LowerBodyBias;   // more dirt low down
                float threshold = 1.0 - d * _MaxCoverage;               // more patches as it gets dirtier
                half patch = smoothstep(threshold - _PatchSoftness, threshold + _PatchSoftness, n);
                half patchOpacity = _PatchStrength * saturate(d * 1.5); // faint at first, strong below 30%
                tint *= lerp(half3(1, 1, 1), _PatchColor.rgb, patch * patchOpacity);

                return half4(tint, 1);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
