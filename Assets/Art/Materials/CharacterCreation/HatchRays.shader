// Light rays bursting out of the hatching egg, a bright core that grows into a "sun",
// and a warm fill that overexposes the whole screen right before it flashes white.
// Drawn additively on a camera-facing quad centred on the egg that covers the screen (see EggHatchSequence).
// Lengths and sizes are in the quad's radius: 0 = centre, 1 = edge.
Shader "ViPPet/HatchRays"
{
    Properties
    {
        [Header(Rays)]
        [HDR] _RayColor ("Ray Color", Color) = (1, 1, 1, 1)
        [HDR] _RayColor2 ("Second Ray Color", Color) = (1, 0.85, 0.15, 1)
        _RayAmount ("Ray Amount", Range(0, 3)) = 0
        _RayLength ("Ray Length", Range(0, 1.5)) = 0.3
        _RayCount ("Ray Count", Float) = 9
        _RayCount2 ("Second Ray Count", Float) = 13
        _RayWidth ("Ray Width", Range(0.05, 1)) = 0.5
        _RaySpin ("Spin (turns per second)", Float) = 0.015
        _Seed ("Seed", Float) = 0

        [Header(Core)]
        [HDR] _CoreColor ("Core Color", Color) = (1, 0.97, 0.85, 1)
        _CoreAmount ("Core Amount", Range(0, 3)) = 0
        _CoreSize ("Core Size", Range(0.001, 1)) = 0.05

        [Header(Fill)]
        [HDR] _FillColor ("Fill Color", Color) = (1, 0.55, 0.3, 1)
        _FillAmount ("Fill Amount", Range(0, 2)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "HatchRays"
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RayColor;
                half4 _RayColor2;
                float _RayAmount;
                float _RayLength;
                float _RayCount;
                float _RayCount2;
                float _RayWidth;
                float _RaySpin;
                float _Seed;
                half4 _CoreColor;
                float _CoreAmount;
                float _CoreSize;
                half4 _FillColor;
                float _FillAmount;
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

            float Hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            // One ring of wedge-shaped rays, each with its own width and length.
            // turn: 0-1 around the circle, r: distance from the centre, pixel: size of a pixel in the same units as r.
            float RayRing(float turn, float r, float pixel, float count, float spin, float seed)
            {
                count = max(1.0, round(count));
                float x = (turn + spin) * count;
                float id = floor(x);
                // Wrap the id so the rays line up all the way around the circle.
                id -= count * floor(id / count);

                float shift = (Hash11(id + seed) - 0.5) * 0.5;
                float halfWidth = _RayWidth * lerp(0.3, 0.5, Hash11(id + seed + 17.31));
                float rayLength = _RayLength * lerp(0.55, 1.0, Hash11(id + seed + 41.97));

                // Anti-aliasing worked out from the radius, as derivatives of the angle break where it wraps around.
                float aa = pixel * count / max(TWO_PI * r, 0.0001);
                float d = abs(frac(x) - 0.5 - shift);
                float ray = 1.0 - smoothstep(halfWidth - aa, halfWidth + aa, d);

                // Fade out towards the tip.
                return ray * (1.0 - smoothstep(rayLength * 0.55, rayLength, r));
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float r = length(uv);
                float turn = atan2(uv.y, uv.x) / TWO_PI + 0.5;
                float pixel = max(fwidth(uv.x), fwidth(uv.y));
                float spin = _Time.y * _RaySpin;

                // Two rings of rays turning in opposite directions: white ones, with yellow ones in between.
                float rays = RayRing(turn, r, pixel, _RayCount, spin, _Seed);
                float rays2 = RayRing(turn, r, pixel, _RayCount2, -spin * 0.7, _Seed + 5.7) * (1.0 - rays);
                half3 color = (_RayColor.rgb * rays + _RayColor2.rgb * rays2) * _RayAmount;

                // Bright core: a soft disc around the egg that grows into the sun of the flash.
                color += _CoreColor.rgb * exp(-r / max(_CoreSize, 0.001)) * _CoreAmount;

                // Warm light washing out the whole screen.
                color += _FillColor.rgb * _FillAmount;

                // Fade out before the quad's edges (the quad is bigger than the screen).
                color *= 1.0 - smoothstep(0.92, 1.0, r);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
