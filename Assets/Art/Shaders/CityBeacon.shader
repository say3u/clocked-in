// Red warning light on top of a city tower. Blinks slowly; each light is a bit out of sync with the others.
Shader "Clocked In/City Beacon"
{
    Properties
    {
        _Color("Light Color", Color) = (1, 0.06, 0.04, 1)
        _Intensity("Brightness", Float) = 2.5
        _BlinkSeconds("Blink Every (s)", Float) = 2.2
        _OnPortion("Time On (0-1)", Range(0.05, 1)) = 0.4
        _FogColor("Fog Color", Color) = (0.06, 0.06, 0.066, 1)
        _FogDensity("Fog Density", Float) = 0.0025
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+461" }

        Pass
        {
            Name "Beacon"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                float _BlinkSeconds;
                half _OnPortion;
                half4 _FogColor;
                float _FogDensity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float phase : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                float3 c = TransformObjectToWorld(float3(0, 0, 0));
                o.phase = frac(sin(dot(c.xz, float2(12.9898, 78.233))) * 43758.5453);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = frac(_Time.y / max(_BlinkSeconds, 0.1) + i.phase);
                // soft on/off instead of a hard pop
                half on = smoothstep(0.0, 0.08, t) * (1 - smoothstep(_OnPortion, _OnPortion + 0.08, t));
                half3 col = _Color.rgb * _Intensity * lerp(0.04, 1.0, on);
                float fog = 1 - exp(-distance(i.positionWS, _WorldSpaceCameraPos) * _FogDensity);
                col = lerp(col, _FogColor.rgb, fog * 0.7);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
