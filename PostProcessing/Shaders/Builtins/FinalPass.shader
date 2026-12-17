Shader "Hidden/PostProcessing/FinalPass"
{
    HLSLINCLUDE

        #pragma multi_compile __ FXAA FXAA_LOW
        #pragma multi_compile __ FXAA_KEEP_ALPHA FXAA_NO_ALPHA

        #pragma vertex VertUVTransform
        #pragma fragment Frag

        #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/StdLib.hlsl"
        #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/Colors.hlsl"
        #include "Packages/com.unity.postprocessing/PostProcessing/Shaders/Builtins/Dithering.hlsl"

        // PS3 and XBOX360 aren't supported in Unity anymore, only use the PC variant
        #define FXAA_PC 1

        #if FXAA_KEEP_ALPHA || FXAA_NO_ALPHA
            // Luma hasn't been encoded in alpha
            #define FXAA_GREEN_AS_LUMA 1
        #else
            // Luma is encoded in alpha after the first Uber pass
            #define FXAA_GREEN_AS_LUMA 0
        #endif

        #if FXAA_LOW
            #define FXAA_QUALITY__PRESET 12
            #define FXAA_QUALITY_EDGE_THRESHOLD 0.166
            #define FXAA_QUALITY_EDGE_THRESHOLD_MIN 0.0625
        #else
            #define FXAA_QUALITY__PRESET 28
            #define FXAA_QUALITY_EDGE_THRESHOLD 0.063
            #define FXAA_QUALITY_EDGE_THRESHOLD_MIN 0.0312
        #endif

        // Civitates: the sub-pixel blend is a slider on the layer (stock: fixed at 1.0)
        float _FxaaSubpixelBlending;
        #define FXAA_QUALITY_SUBPIX _FxaaSubpixelBlending

        #include "FastApproximateAntialiasing.hlsl"

        TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
        float4 _MainTex_TexelSize;

        // Civitates: contrast-adaptive sharpening (after AMD FidelityFX CAS, cross-shaped variant)
        // for the modes None and SMAA, where _MainTex is the finished picture. 0 = off.
        // The weight of the four neighbours follows the headroom the pixel's surroundings have
        // towards black and white: a soft edge is sharpened fully, an edge that already runs from
        // dark to bright (white plaster next to a black beam) hardly at all, so it grows no halo.
        // Works on roughly perceptual values (square root of linear).
        float _Sharpening;

        half3 SharpenEncode(half3 c)
        {
            #if defined(UNITY_COLORSPACE_GAMMA)
                return c;
            #else
                return sqrt(max(c, 0.0));
            #endif
        }

        half3 SharpenTap(float2 uv)
        {
            // Explicit mip level: this runs inside a branch
            return SharpenEncode(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb);
        }

        half3 Sharpen(half3 color, float2 uv)
        {
            float2 t = _MainTex_TexelSize.xy;
            half3 e = SharpenEncode(color);
            half3 b = SharpenTap(uv + float2(0.0, -t.y));
            half3 d = SharpenTap(uv + float2(-t.x, 0.0));
            half3 f = SharpenTap(uv + float2(t.x, 0.0));
            half3 h = SharpenTap(uv + float2(0.0, t.y));

            half3 mn = min(min(min(d, e), min(f, b)), h);
            half3 mx = max(max(max(d, e), max(f, b)), h);

            // One amount for all channels, from the channel with the least headroom: on a coloured
            // edge (orange roof against green ground) one channel can be nearly flat, and sharpening
            // that channel alone brought the stair steps back and fringed the edge.
            half3 headroom = saturate(min(mn, 1.0 - mx) / max(mx, 1e-4));
            half amount = sqrt(min(headroom.r, min(headroom.g, headroom.b)));
            half w = amount * (-1.0 / 5.0);
            half3 sharp = max((b + d + f + h) * w + e, 0.0) / (1.0 + 4.0 * w);

            #if !defined(UNITY_COLORSPACE_GAMMA)
                sharp *= sharp;
            #endif

            return lerp(color, sharp, _Sharpening);
        }

        float4 Frag(VaryingsDefault i) : SV_Target
        {
            half4 color = 0.0;

            // Fast Approximate Anti-aliasing
            #if FXAA || FXAA_LOW
            {
                #if FXAA_HLSL_4 || FXAA_HLSL_5
                    FxaaTex mainTex;
                    mainTex.tex = _MainTex;
                    mainTex.smpl = sampler_MainTex;
                #else
                    FxaaTex mainTex = _MainTex;
                #endif

                color = FxaaPixelShader(
                    i.texcoord,                 // pos
                    0.0,                        // fxaaConsolePosPos (unused)
                    mainTex,                    // tex
                    mainTex,                    // fxaaConsole360TexExpBiasNegOne (unused)
                    mainTex,                    // fxaaConsole360TexExpBiasNegTwo (unused)
                    _MainTex_TexelSize.xy,      // fxaaQualityRcpFrame
                    0.0,                        // fxaaConsoleRcpFrameOpt (unused)
                    0.0,                        // fxaaConsoleRcpFrameOpt2 (unused)
                    0.0,                        // fxaaConsole360RcpFrameOpt2 (unused)
                    FXAA_QUALITY_SUBPIX,
                    FXAA_QUALITY_EDGE_THRESHOLD,
                    FXAA_QUALITY_EDGE_THRESHOLD_MIN,
                    0.0,                        // fxaaConsoleEdgeSharpness (unused)
                    0.0,                        // fxaaConsoleEdgeThreshold (unused)
                    0.0,                        // fxaaConsoleEdgeThresholdMin (unused)
                    0.0                         // fxaaConsole360ConstDir (unused)
                );

                #if FXAA_KEEP_ALPHA
                {
                    color.a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoordStereo).a;
                }
                #endif
            }
            #else
            {
                color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.texcoordStereo);

                UNITY_BRANCH
                if (_Sharpening > 0.0)
                    color.rgb = Sharpen(color.rgb, i.texcoordStereo);
            }
            #endif

            color.rgb = Dither(color.rgb, i.texcoord);
            return color;
        }

    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
                #pragma exclude_renderers gles vulkan webgpu switch

                #pragma multi_compile __ STEREO_INSTANCING_ENABLED STEREO_DOUBLEWIDE_TARGET
                #pragma target 5.0

            ENDHLSL
        }
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
                #pragma exclude_renderers gles vulkan webgpu switch

                #pragma multi_compile __ STEREO_INSTANCING_ENABLED STEREO_DOUBLEWIDE_TARGET
                #pragma target 3.0

            ENDHLSL
        }
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
                #pragma only_renderers gles3

                #pragma multi_compile __ STEREO_INSTANCING_ENABLED STEREO_DOUBLEWIDE_TARGET
                #pragma target 3.0

            ENDHLSL
        }
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
                #pragma only_renderers gles vulkan webgpu switch

                #pragma multi_compile __ STEREO_DOUBLEWIDE_TARGET //not supporting STEREO_INSTANCING_ENABLED
            ENDHLSL
        }
    }
}
