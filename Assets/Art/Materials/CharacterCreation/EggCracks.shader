// Cracks drawn on top of the egg while it hatches. EggHatchSequence adds this as an extra material
// on the egg's renderer, so it is drawn on the exact same mesh.
// _CrackAmount spreads the cracks out from _CrackOrigin, _GlowAmount makes them glow, and
// _ShellLight floods the whole shell with light right before it bursts.
Shader "ViPPet/EggCracks"
{
    Properties
    {
        _CrackAmount ("Crack Amount", Range(0, 1)) = 0
        _GlowAmount ("Glow Amount", Range(0, 1)) = 0
        _ShellLight ("Shell Light", Range(0, 1)) = 0

        [Header(Cracks)]
        _CrackColor ("Crack Color", Color) = (0.05, 0.04, 0.07, 1)
        _CrackScale ("Crack Density", Float) = 3
        _FineCrackScale ("Fine Crack Density", Float) = 6.5
        _CrackWidth ("Crack Width", Range(0.01, 0.3)) = 0.12
        _Seed ("Seed", Float) = 0

        [Header(Glow)]
        [HDR] _GlowColor ("Glowing Crack Color", Color) = (1.5, 1.35, 0.75, 1)
        [HDR] _HaloColor ("Glow Around Cracks", Color) = (1, 0.78, 0.25, 1)
        _HaloWidth ("Glow Width", Range(0, 1)) = 0.35
        _GlowShellLighten ("Shell Lightening While Glowing", Range(0, 1)) = 0.3

        [Header(Burst)]
        _ShellTint ("Lit Shell Color", Color) = (1, 0.78, 0.6, 1)
        [HDR] _BurstCrackColor ("Lit Crack Color", Color) = (1, 0.5, 0.15, 1)

        [Header(Uncracked Bright Parts)]
        [NoScaleOffset] _BaseMap ("Egg Texture (set by script)", 2D) = "black" {}
        _ProtectBrightness ("Brightness Threshold (above 1 = off)", Range(0, 1.1)) = 0.7

        [HideInInspector] _BoundsCenter ("Bounds Center", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BoundsInvScale ("Bounds Inverse Scale", Float) = 1
        [HideInInspector] _CrackOrigin ("Crack Origin", Vector) = (0, 0.3, 1, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+1"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "EggCracks"
            // Premultiplied alpha: cracks and the lit shell cover the egg, the glow around the cracks adds light.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            // Same mesh as the egg, so pull it slightly towards the camera to never z-fight with it.
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float _CrackAmount;
                float _GlowAmount;
                float _ShellLight;
                half4 _CrackColor;
                float _CrackScale;
                float _FineCrackScale;
                float _CrackWidth;
                float _Seed;
                half4 _GlowColor;
                half4 _HaloColor;
                float _HaloWidth;
                float _GlowShellLighten;
                half4 _ShellTint;
                half4 _BurstCrackColor;
                float _ProtectBrightness;
                float4 _BoundsCenter;
                float _BoundsInvScale;
                float4 _CrackOrigin;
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
                // Object position scaled so the egg spans roughly -1..1. Keeps the cracks the same
                // size on any egg mesh, and stuck to the shell while it wobbles.
                float3 shellPos : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.shellPos = (input.positionOS.xyz - _BoundsCenter.xyz) * _BoundsInvScale;
                return output;
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            // Cellular noise: the cell borders are the cracks.
            // x: distance to the nearest border, y: random id shared by that whole border.
            float2 CrackCells(float3 p)
            {
                float3 cell = floor(p);
                float3 inCell = p - cell;
                float nearest = 8.0;
                float second = 8.0;
                float3 nearestCell = 0;
                float3 secondCell = 0;

                [unroll] for (int z = -1; z <= 1; z++)
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float3 offset = float3(x, y, z);
                    float3 toPoint = offset + Hash33(cell + offset + _Seed) - inCell;
                    float d = dot(toPoint, toPoint);

                    if (d < nearest)
                    {
                        second = nearest;
                        secondCell = nearestCell;
                        nearest = d;
                        nearestCell = cell + offset;
                    }
                    else if (d < second)
                    {
                        second = d;
                        secondCell = cell + offset;
                    }
                }

                // The sum of both cells is the same on either side of the border, so the whole border shares the id.
                float id = Hash13(nearestCell + secondCell + 17.0 + _Seed);
                return float2(sqrt(second) - sqrt(nearest), id);
            }

            // One layer of cracks. spread: how far the cracks have travelled from their origin.
            // delay: how much later some cracks start than others, so they branch out unevenly.
            float CrackLayer(float3 shellPos, float scale, float spread, float delay, out float halo)
            {
                float2 cells = CrackCells(shellPos * scale);
                float border = cells.x;

                float distanceFromOrigin = distance(shellPos, _CrackOrigin.xyz);
                float reached = saturate((spread - cells.y * delay - distanceFromOrigin) * 12.0);

                float aa = fwidth(border);
                float crack = 1.0 - smoothstep(_CrackWidth - aa, _CrackWidth + aa, border);
                halo = (1.0 - smoothstep(0.0, _CrackWidth + _HaloWidth, border)) * reached;
                return crack * reached;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 p = input.shellPos;

                // Big cracks first, then a finer web on top of them.
                float spread = _CrackAmount * 2.2;
                float fineSpread = saturate((_CrackAmount - 0.4) / 0.6) * 2.2;

                float halo;
                float fineHalo;
                float cracks = CrackLayer(p, _CrackScale, spread, 0.45, halo);
                float fineCracks = CrackLayer(p, _FineCrackScale, fineSpread, 0.9, fineHalo);

                // Bright parts of the egg texture (the horns) stay in one piece.
                half3 eggColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half brightness = dot(eggColor, half3(0.299, 0.587, 0.114));
                half keep = 1.0 - smoothstep(_ProtectBrightness - 0.05, _ProtectBrightness + 0.05, brightness);

                float crackMask = saturate(max(cracks, fineCracks * 0.85)) * keep;
                float glow = saturate(max(halo, fineHalo * 0.6)) * keep;

                // The shell lightens a bit while the cracks glow, then floods with light before bursting.
                float shell = saturate(_GlowAmount * _GlowShellLighten + _ShellLight);
                half3 color = _ShellTint.rgb * shell;
                float alpha = shell;

                // Cracks are dark at first, then glow, then turn warm orange when the whole shell is lit.
                half3 crackColor = lerp(_CrackColor.rgb, _GlowColor.rgb, _GlowAmount);
                crackColor = lerp(crackColor, _BurstCrackColor.rgb, _ShellLight);
                color = crackColor * crackMask + color * (1.0 - crackMask);
                alpha = crackMask + alpha * (1.0 - crackMask);

                // Light bleeding out of the cracks.
                color += _HaloColor.rgb * glow * _GlowAmount * (1.0 - crackMask);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
