// Lit material that places its texture by world position instead of the mesh's UVs.
// Every wall/floor gets the same real-world tile size, no matter how the mesh was unwrapped.
//
// It can also swap to a different texture inside up to 3 boxes ("rooms"). The office walls
// are long meshes that run through several rooms, so this is how the server room and lab
// get concrete walls while the rest of the office stays plaster.
Shader "Clocked In/World Triplanar Lit"
{
    Properties
    {
        [Header(Main)]
        _BaseMap("Color", 2D) = "white" {}
        [Normal] _BumpMap("Normal (GL)", 2D) = "bump" {}
        _RoughnessMap("Roughness", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _TileSize("Tile Size (meters)", Float) = 2
        _Smoothness("Max Smoothness", Range(0, 1)) = 0.6
        _Metallic("Metallic", Range(0, 1)) = 0
        _BumpScale("Bump Strength", Range(0, 2)) = 1
        _BlendSharpness("Corner Blend Sharpness", Range(1, 16)) = 6

        [Header(Room 1)]
        _Room1Min("Room 1 Min (world)", Vector) = (9999, 9999, 9999, 0)
        _Room1Max("Room 1 Max (world)", Vector) = (-9999, -9999, -9999, 0)
        _BaseMap1("Room 1 Color", 2D) = "white" {}
        [Normal] _BumpMap1("Room 1 Normal (GL)", 2D) = "bump" {}
        _RoughnessMap1("Room 1 Roughness", 2D) = "white" {}
        _TileSize1("Room 1 Tile Size", Float) = 2
        _Smoothness1("Room 1 Max Smoothness", Range(0, 1)) = 0.6

        [Header(Room 2)]
        _Room2Min("Room 2 Min (world)", Vector) = (9999, 9999, 9999, 0)
        _Room2Max("Room 2 Max (world)", Vector) = (-9999, -9999, -9999, 0)
        _BaseMap2("Room 2 Color", 2D) = "white" {}
        [Normal] _BumpMap2("Room 2 Normal (GL)", 2D) = "bump" {}
        _RoughnessMap2("Room 2 Roughness", 2D) = "white" {}
        _TileSize2("Room 2 Tile Size", Float) = 2
        _Smoothness2("Room 2 Max Smoothness", Range(0, 1)) = 0.6

        [Header(Room 3)]
        _Room3Min("Room 3 Min (world)", Vector) = (9999, 9999, 9999, 0)
        _Room3Max("Room 3 Max (world)", Vector) = (-9999, -9999, -9999, 0)
        _BaseMap3("Room 3 Color", 2D) = "white" {}
        [Normal] _BumpMap3("Room 3 Normal (GL)", 2D) = "bump" {}
        _RoughnessMap3("Room 3 Roughness", 2D) = "white" {}
        _TileSize3("Room 3 Tile Size", Float) = 2
        _Smoothness3("Room 3 Max Smoothness", Range(0, 1)) = 0.6

        // only here so Unity's shadow/depth passes have the values they look for
        [HideInInspector] _Cutoff("Alpha Cutoff", Float) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        // every pass shares this one material settings block (needed for Unity's SRP Batcher)
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        // one shared sampler (repeat + trilinear/aniso from the main color texture)
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BaseMap);  TEXTURE2D(_BumpMap);  TEXTURE2D(_RoughnessMap);
        TEXTURE2D(_BaseMap1); TEXTURE2D(_BumpMap1); TEXTURE2D(_RoughnessMap1);
        TEXTURE2D(_BaseMap2); TEXTURE2D(_BumpMap2); TEXTURE2D(_RoughnessMap2);
        TEXTURE2D(_BaseMap3); TEXTURE2D(_BumpMap3); TEXTURE2D(_RoughnessMap3);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _TileSize;
            half _Smoothness;
            half _Metallic;
            half _BumpScale;
            half _BlendSharpness;
            float4 _Room1Min, _Room1Max; float _TileSize1; half _Smoothness1;
            float4 _Room2Min, _Room2Max; float _TileSize2; half _Smoothness2;
            float4 _Room3Min, _Room3Max; float _TileSize3; half _Smoothness3;
            half _Cutoff;
        CBUFFER_END

        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half   fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            bool InRoom(float3 p, float4 mn, float4 mx)
            {
                return all(p >= mn.xyz) && all(p <= mx.xyz);
            }

            // Samples one texture set from the 3 world directions and blends them.
            // Uses explicit gradients so it's safe to call inside the room branches.
            void SampleSet(TEXTURE2D_PARAM(baseMap, samp), TEXTURE2D_PARAM(bumpMap, samp2), TEXTURE2D_PARAM(roughMap, samp3),
                           float3 posWS, float3 dx, float3 dy, float tileSize, float3 n, float3 w,
                           out half3 albedo, out half rough, out float3 normalWS)
            {
                float inv = 1.0 / max(tileSize, 0.01);
                float3 p = posWS * inv;
                dx *= inv; dy *= inv;

                // walls facing east/west, floors/ceilings, walls facing north/south
                float2 uvX = p.zy, uvY = p.xz, uvZ = p.xy;

                albedo =
                    SAMPLE_TEXTURE2D_GRAD(baseMap, samp, uvX, dx.zy, dy.zy).rgb * w.x +
                    SAMPLE_TEXTURE2D_GRAD(baseMap, samp, uvY, dx.xz, dy.xz).rgb * w.y +
                    SAMPLE_TEXTURE2D_GRAD(baseMap, samp, uvZ, dx.xy, dy.xy).rgb * w.z;

                rough =
                    SAMPLE_TEXTURE2D_GRAD(roughMap, samp3, uvX, dx.zy, dy.zy).r * w.x +
                    SAMPLE_TEXTURE2D_GRAD(roughMap, samp3, uvY, dx.xz, dy.xz).r * w.y +
                    SAMPLE_TEXTURE2D_GRAD(roughMap, samp3, uvZ, dx.xy, dy.xy).r * w.z;

                // "whiteout" blend: bend each projection's bumps onto the real surface normal
                half3 tX = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(bumpMap, samp2, uvX, dx.zy, dy.zy), _BumpScale);
                half3 tY = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(bumpMap, samp2, uvY, dx.xz, dy.xz), _BumpScale);
                half3 tZ = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(bumpMap, samp2, uvZ, dx.xy, dy.xy), _BumpScale);
                tX = half3(tX.xy + n.zy, abs(tX.z) * n.x);
                tY = half3(tY.xy + n.xz, abs(tY.z) * n.y);
                tZ = half3(tZ.xy + n.xy, abs(tZ.z) * n.z);
                normalWS = normalize(tX.zyx * w.x + tY.xzy * w.y + tZ.xyz * w.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 pos = input.positionWS;
                float3 n = normalize(input.normalWS);
                float3 dx = ddx(pos);
                float3 dy = ddy(pos);

                // how much each of the 3 projections counts, based on which way the surface faces
                float3 w = pow(abs(n), _BlendSharpness);
                w /= (w.x + w.y + w.z);

                // step forward a tiny bit along the normal so a wall face that sits exactly
                // on a room's edge counts as the room it faces
                float3 probe = pos + n * 0.02;

                half3 albedo; half rough; float3 normalWS; half smooth;
                [branch] if (InRoom(probe, _Room1Min, _Room1Max))
                {
                    SampleSet(TEXTURE2D_ARGS(_BaseMap1, sampler_BaseMap), TEXTURE2D_ARGS(_BumpMap1, sampler_BaseMap), TEXTURE2D_ARGS(_RoughnessMap1, sampler_BaseMap),
                              pos, dx, dy, _TileSize1, n, w, albedo, rough, normalWS);
                    smooth = _Smoothness1;
                }
                else if (InRoom(probe, _Room2Min, _Room2Max))
                {
                    SampleSet(TEXTURE2D_ARGS(_BaseMap2, sampler_BaseMap), TEXTURE2D_ARGS(_BumpMap2, sampler_BaseMap), TEXTURE2D_ARGS(_RoughnessMap2, sampler_BaseMap),
                              pos, dx, dy, _TileSize2, n, w, albedo, rough, normalWS);
                    smooth = _Smoothness2;
                }
                else if (InRoom(probe, _Room3Min, _Room3Max))
                {
                    SampleSet(TEXTURE2D_ARGS(_BaseMap3, sampler_BaseMap), TEXTURE2D_ARGS(_BumpMap3, sampler_BaseMap), TEXTURE2D_ARGS(_RoughnessMap3, sampler_BaseMap),
                              pos, dx, dy, _TileSize3, n, w, albedo, rough, normalWS);
                    smooth = _Smoothness3;
                }
                else
                {
                    SampleSet(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), TEXTURE2D_ARGS(_BumpMap, sampler_BaseMap), TEXTURE2D_ARGS(_RoughnessMap, sampler_BaseMap),
                              pos, dx, dy, _TileSize, n, w, albedo, rough, normalWS);
                    smooth = _Smoothness;
                }

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo * _BaseColor.rgb;
                surface.alpha = 1;
                surface.metallic = _Metallic;
                surface.smoothness = (1 - rough) * smooth;
                surface.occlusion = 1;
                surface.normalTS = half3(0, 0, 1);

                InputData data = (InputData)0;
                data.positionWS = pos;
                data.positionCS = input.positionCS;
                data.normalWS = normalWS;
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(pos);
                data.shadowCoord = TransformWorldToShadowCoord(pos);
                data.fogCoord = InitializeInputDataFog(float4(pos, 1.0), input.fogFactor);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.bakedGI = SampleSH(normalWS);
                data.shadowMask = half4(1, 1, 1, 1);

                half4 result = UniversalFragmentPBR(data, surface);
                result.rgb = MixFog(result.rgb, data.fogCoord);
                result.a = 1;
                return result;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - positionWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir)));
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings DepthVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        // used by the ambient occlusion effect
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings NormalsVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            void NormalsFrag(Varyings input, out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 normalWS = normalize(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = saturate(PackNormalOctQuadEncode(normalWS) * 0.5 + 0.5);
                outNormalWS = half4(PackFloat2To888(oct), 0.0);
            #else
                outNormalWS = half4(normalWS, 0.0);
            #endif
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
