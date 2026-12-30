// Glow around the hatching egg, plus cartoon shake marks next to it while it wobbles.
// Drawn on a camera-facing quad centred on the egg (see EggHatchSequence).
// _EggRadius is the egg's half size in the quad's -1..1 space, so both effects hug the egg's outline.
Shader "ViPPet/HatchAura"
{
    Properties
    {
        [Header(Glow)]
        [HDR] _GlowColor ("Glow Color", Color) = (1, 0.85, 0.4, 1)
        _GlowAmount ("Glow Amount", Range(0, 3)) = 0
        _GlowFalloff ("Glow Falloff", Range(0.5, 10)) = 1.8
        _HoleAmount ("Keep Egg Visible", Range(0, 1)) = 1
        _Pulse ("Pulse Amount", Range(0, 1)) = 0.12
        _PulseSpeed ("Pulse Speed", Float) = 9

        [Header(Shake Marks)]
        _MarkColor ("Mark Color", Color) = (0.06, 0.06, 0.09, 1)
        _MarkAmount ("Mark Amount", Range(0, 1)) = 0
        _MarkWidth ("Mark Width", Range(0.005, 0.15)) = 0.05

        [HideInInspector] _EggRadius ("Egg Radius", Vector) = (0.3, 0.4, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+5"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "HatchAura"
            // Premultiplied alpha: the glow adds light, the shake marks are painted on top.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowColor;
                float _GlowAmount;
                float _GlowFalloff;
                float _HoleAmount;
                float _Pulse;
                float _PulseSpeed;
                half4 _MarkColor;
                float _MarkAmount;
                float _MarkWidth;
                float4 _EggRadius;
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

            // A brush-like arc around the egg. q: position in egg sizes (1 = the egg's outline).
            float Arc(float2 q, float radius, float centerAngle, float halfSpan)
            {
                float angle = atan2(q.y, q.x);
                float fromCenter = abs(atan2(sin(angle - centerAngle), cos(angle - centerAngle)));
                // Thick in the middle, pointy at both ends.
                float along = saturate(1.0 - fromCenter / halfSpan);
                float width = _MarkWidth * sqrt(along);

                float d = abs(length(q) - radius);
                float aa = fwidth(d);
                return (1.0 - smoothstep(width - aa, width + aa, d)) * step(0.001, along);
            }

            // A few short arcs on both sides of the egg, like hand-drawn wobble lines.
            float ShakeMarks(float2 q)
            {
                float marks = Arc(q, 1.25, 0.35, 0.2);
                marks = max(marks, Arc(q, 1.45, 0.2, 0.15));
                marks = max(marks, Arc(q, 1.25, -0.4, 0.17));
                marks = max(marks, Arc(q, 1.25, PI - 0.1, 0.22));
                marks = max(marks, Arc(q, 1.45, PI + 0.05, 0.15));
                marks = max(marks, Arc(q, 1.25, PI + 0.5, 0.15));
                return marks;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 q = uv / max(_EggRadius.xy, 0.001);
                float eggDistance = length(q);

                // Soft glow hugging the egg, gone before the quad's edges.
                float glow = exp(-max(eggDistance - 1.0, 0.0) * _GlowFalloff);
                glow *= 1.0 - smoothstep(0.7, 1.0, length(uv));
                // Leave the middle of the egg alone so its glowing cracks stay readable.
                glow *= lerp(1.0, smoothstep(0.55, 1.05, eggDistance), _HoleAmount);
                glow *= 1.0 + sin(_Time.y * _PulseSpeed) * _Pulse;

                half3 color = _GlowColor.rgb * glow * _GlowAmount;

                float marks = ShakeMarks(q) * _MarkAmount;
                color = _MarkColor.rgb * marks + color * (1.0 - marks);

                return half4(color, marks);
            }
            ENDHLSL
        }
    }
}
