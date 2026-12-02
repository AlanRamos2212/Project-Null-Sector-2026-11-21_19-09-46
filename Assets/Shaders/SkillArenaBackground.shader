Shader "NullSector/SkillArenaBackground"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.035, 0.075, 0.18, 1)
        _BottomColor ("Bottom Color", Color) = (0.006, 0.014, 0.045, 1)
        _GlowColor ("Hologram Glow", Color) = (0.02, 0.68, 0.78, 1)
        _RingColor ("Arena Ring", Color) = (0.1, 0.9, 0.95, 1)
        _AccentColor ("Warning Accent", Color) = (0.95, 0.16, 0.58, 1)
        _Aspect ("Aspect", Float) = 4.3
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Background" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _BottomColor;
                float4 _GlowColor;
                float4 _RingColor;
                float4 _AccentColor;
                float _Aspect;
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

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = saturate(input.uv);
                float3 color = lerp(_BottomColor.rgb, _TopColor.rgb, uv.y);

                float2 hazeDelta = (uv - float2(0.48, 0.42)) * float2(_Aspect, 1.0);
                float haze = exp(-dot(hazeDelta, hazeDelta) * 5.0);
                color = lerp(color, _GlowColor.rgb, haze * 0.34);

                float2 ringDelta = (uv - float2(0.55, 0.57)) * float2(_Aspect, 1.0);
                float ringDistance = length(ringDelta);
                float innerRing = 1.0 - smoothstep(0.006, 0.015, abs(ringDistance - 0.26));
                float outerRing = 1.0 - smoothstep(0.006, 0.015, abs(ringDistance - 0.34));
                color = lerp(color, _RingColor.rgb, innerRing * 0.62 + outerRing * 0.28);

                float buildingCell = floor(uv.x * 36.0);
                float buildingPhase = frac(uv.x * 36.0);
                float buildingTop = 0.22 + Hash21(float2(buildingCell, 7.0)) * 0.15;
                float building = step(uv.y, buildingTop) * step(0.05, buildingPhase) * step(buildingPhase, 0.94);
                building *= step(0.13, uv.y);
                color = lerp(color, _BottomColor.rgb * 1.55, building * 0.82);

                float floorMask = 1.0 - smoothstep(0.14, 0.22, uv.y);
                float horizonFade = saturate((0.22 - uv.y) * 5.0);
                float verticalGrid = 1.0 - smoothstep(0.475, 0.495, abs(frac(uv.x * 28.0) - 0.5));
                float horizontalGrid = 1.0 - smoothstep(0.475, 0.495, abs(frac((uv.y - 0.22) * 38.0) - 0.5));
                float floorGrid = (verticalGrid * 0.18 + horizontalGrid * 0.13) * floorMask * horizonFade;
                color += _RingColor.rgb * floorGrid;

                float2 starCell = floor(uv * float2(84.0, 42.0));
                float starHash = Hash21(starCell);
                float2 starLocal = frac(uv * float2(84.0, 42.0)) - 0.5;
                float starDot = (1.0 - smoothstep(0.025, 0.09, length(starLocal))) * step(0.994, starHash);
                color += lerp(_RingColor.rgb, _AccentColor.rgb, step(0.7, starHash)) * starDot * 0.68;

                float accentWave = 1.0 - smoothstep(0.003, 0.013, abs(uv.y - (0.29 + 0.035 * sin(uv.x * 16.0))));
                color = lerp(color, _AccentColor.rgb, accentWave * 0.09);
                color += 0.008 * sin((uv.y * 520.0) + (uv.x * 9.0));

                return half4(saturate(color), 1.0);
            }
            ENDHLSL
        }
    }
}
