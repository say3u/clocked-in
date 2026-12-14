// Goes on a flat panel placed on the inside of an outer wall.
// It "erases" the wall behind it: draws a dark night sky and pushes the depth back to the far plane,
// so the city towers outside (drawn right after) show through as if the wall had a real hole.
// Anything standing in front of the window (desks, the monster) still blocks the view normally.
Shader "Clocked In/Window Portal"
{
    Properties
    {
        _SkyTop("Sky Top", Color) = (0.012, 0.013, 0.018, 1)
        _SkyHorizon("Sky At Horizon", Color) = (0.085, 0.083, 0.09, 1)
        _SkyBelow("Below Horizon (haze)", Color) = (0.05, 0.05, 0.055, 1)
    }

    SubShader
    {
        // after all the normal walls and furniture, before the city towers
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+455" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _SkyTop;
            half4 _SkyHorizon;
            half4 _SkyBelow;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

        Varyings Vert(Attributes input)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            return o;
        }
        ENDHLSL

        // 1) mark the pixels where the window is actually visible (not hidden behind furniture)
        Pass
        {
            Name "Mask"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            ColorMask 0
            Stencil { Ref 64 WriteMask 64 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment MaskFrag
            half4 MaskFrag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        // 2) on those pixels: paint the sky and reset depth so the towers outside can draw there
        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            ZTest Always
            Stencil { Ref 64 ReadMask 64 Comp Equal }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment SkyFrag

            half4 SkyFrag(Varyings i, out float depth : SV_Depth) : SV_Target
            {
                depth = UNITY_RAW_FAR_CLIP_VALUE;
                float y = normalize(i.positionWS - _WorldSpaceCameraPos).y;
                half3 sky = y > 0 ? lerp(_SkyHorizon.rgb, _SkyTop.rgb, saturate(pow(saturate(y * 2.5), 0.6)))
                                  : lerp(_SkyHorizon.rgb, _SkyBelow.rgb, saturate(-y * 4));
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
