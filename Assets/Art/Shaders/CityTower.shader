// Blocky city tower seen through the office windows. Unlit (it's far away and it's night).
// Draws a window grid on the sides from world position; only a few windows are lit (the city lost power too).
// Uses its own fog instead of the scene fog, because the scene fog is so thick the city would vanish.
Shader "Clocked In/City Tower"
{
    Properties
    {
        _WallColor("Wall Color", Color) = (0.012, 0.012, 0.015, 1)
        _GlassColor("Dark Window Glass", Color) = (0.02, 0.021, 0.026, 1)
        _WindowColor("Lit Window Color", Color) = (1, 0.74, 0.45, 1)
        _WindowIntensity("Lit Window Brightness", Float) = 1.6
        _LitChance("Lit Window Chance", Range(0, 1)) = 0
        _FloorHeight("Floor Height (m)", Float) = 3.6
        _ColumnWidth("Window Spacing (m)", Float) = 3.2
        _FogColor("Fog Color", Color) = (0.06, 0.06, 0.066, 1)
        _FogDensity("Fog Density", Float) = 0.003
        _HazeTop("Low Haze Starts Below (y)", Float) = -25
        _HazeRange("Low Haze Thickness (m)", Float) = 70
    }

    SubShader
    {
        // drawn after the window portals have opened up the wall
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+460" }

        Pass
        {
            Name "Tower"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WallColor;
                half4 _GlassColor;
                half4 _WindowColor;
                half _WindowIntensity;
                half _LitChance;
                float _FloorHeight;
                float _ColumnWidth;
                half4 _FogColor;
                float _FogDensity;
                float _HazeTop;
                float _HazeRange;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float seed : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                o.seed = Hash(center.xz * 0.013);   // every tower gets its own light pattern
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 p = i.positionWS;

                half3 col = _WallColor.rgb;
                half lit = 0;

                if (abs(n.y) < 0.5)   // sides of the tower: window grid
                {
                    float u = abs(n.x) > abs(n.z) ? p.z : p.x;
                    float2 cell = float2(u / _ColumnWidth, p.y / _FloorHeight);
                    float2 id = floor(cell);
                    float2 f = frac(cell);
                    float inWindow = step(0.18, f.x) * step(f.x, 0.82) * step(0.22, f.y) * step(f.y, 0.82);

                    // different faces of the same tower get different patterns
                    float face = n.x * 3.1 + n.z * 7.7;
                    float h = Hash(id + i.seed * 91.7 + face);
                    lit = inWindow * step(h, _LitChance) * step(0.0001, _LitChance);   // 0 = no lights at all

                    col = lerp(col, _GlassColor.rgb, inWindow);
                    half bright = lerp(0.35, 1.0, Hash(id.yx + i.seed * 13.1 + face));
                    col = lerp(col, _WindowColor.rgb * _WindowIntensity * bright, lit);
                }
                else
                {
                    col *= 0.7;   // roofs
                }

                // distance fog plus thick haze low down (the streets far below are lost in it)
                float dist = distance(p, _WorldSpaceCameraPos);
                float fog = 1 - exp(-dist * _FogDensity);
                float haze = saturate((_HazeTop - p.y) / _HazeRange);
                fog = saturate(fog + haze * 0.85);
                col = lerp(col, _FogColor.rgb, fog * (lit > 0 ? 0.6 : 1.0));   // lights cut through fog a bit

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
