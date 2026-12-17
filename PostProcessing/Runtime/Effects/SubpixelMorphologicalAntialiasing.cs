using System;

namespace UnityEngine.Rendering.PostProcessing
{
    /// <summary>
    /// This class holds settings for the Subpixel Morphological Anti-aliasing (SMAA) effect.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Serializable]
    public sealed class SubpixelMorphologicalAntialiasing
    {
        enum Pass
        {
            EdgeDetection = 0,
            BlendWeights = 3,
            NeighborhoodBlending = 6,
            EdgeDetectionUltra = 7,
            BlendWeightsUltra = 8
        }

        /// <summary>
        /// Quality presets.
        /// </summary>
        public enum Quality
        {
            /// <summary>
            /// Low quality.
            /// </summary>
            Low = 0,

            /// <summary>
            /// Medium quality.
            /// </summary>
            Medium = 1,

            /// <summary>
            /// High quality.
            /// </summary>
            High = 2,

            /// <summary>
            /// Civitates: the reference code's Ultra preset. Half the edge threshold of High (finds
            /// lower-contrast edges) and twice the search distance (smooths longer shallow edges).
            /// </summary>
            Ultra = 3
        }

        /// <summary>
        /// The quality preset to use for the anti-aliasing filter.
        /// </summary>
        [Tooltip("Lower quality is faster at the expense of visual quality (Low = ~60%, Medium = ~80%). Ultra finds lower-contrast edges and smooths longer shallow edges than High.")]
        public Quality quality = Quality.Ultra;

        /// <summary>
        /// Civitates: contrast-adaptive sharpening in the final pass, after the anti-aliasing
        /// (0 = off). Above about 0.5 the stair steps on smoothed edges start to come back.
        /// </summary>
        [Range(0f, 1f)]
        [Tooltip("Contrast-adaptive sharpening after the anti-aliasing (0 = off). It backs off on edges that already span most of the range between black and white.")]
        public float sharpening = 0.33f;

        /// <summary>
        /// Checks if the effect is supported on the target platform.
        /// </summary>
        /// <returns><c>true</c> if the anti-aliasing filter is supported, <c>false</c> otherwise</returns>
        public bool IsSupported()
        {
            return !RuntimeUtilities.isSinglePassStereoEnabled;
        }

        internal void Render(PostProcessRenderContext context)
        {
            var sheet = context.propertySheets.Get(context.resources.shaders.subpixelMorphologicalAntialiasing);
            sheet.properties.SetTexture("_AreaTex", context.resources.smaaLuts.area);
            sheet.properties.SetTexture("_SearchTex", context.resources.smaaLuts.search);

            var cmd = context.command;
            cmd.BeginSample("SubpixelMorphologicalAntialiasing");

#if UNITY_2017_3_OR_NEWER
            bool dynamicResolutionEnabled = RuntimeUtilities.IsDynamicResolutionEnabled(context.camera);
            cmd.GetTemporaryRT(ShaderIDs.SMAA_Flip, context.width, context.height, 0, FilterMode.Bilinear, context.sourceFormat, RenderTextureReadWrite.Linear, 1, false, RenderTextureMemoryless.None, dynamicResolutionEnabled);
            cmd.GetTemporaryRT(ShaderIDs.SMAA_Flop, context.width, context.height, 0, FilterMode.Bilinear, context.sourceFormat, RenderTextureReadWrite.Linear, 1, false, RenderTextureMemoryless.None, dynamicResolutionEnabled);
#else
            cmd.GetTemporaryRT(ShaderIDs.SMAA_Flip, context.width, context.height, 0, FilterMode.Bilinear, context.sourceFormat, RenderTextureReadWrite.Linear, 1, false);
            cmd.GetTemporaryRT(ShaderIDs.SMAA_Flop, context.width, context.height, 0, FilterMode.Bilinear, context.sourceFormat, RenderTextureReadWrite.Linear, 1, false);
#endif

            bool ultra = quality == Quality.Ultra;
            int edgePass = ultra ? (int)Pass.EdgeDetectionUltra : (int)Pass.EdgeDetection + (int)quality;
            int blendPass = ultra ? (int)Pass.BlendWeightsUltra : (int)Pass.BlendWeights + (int)quality;

            cmd.BlitFullscreenTriangle(context.source, ShaderIDs.SMAA_Flip, sheet, edgePass, true);
            cmd.BlitFullscreenTriangle(ShaderIDs.SMAA_Flip, ShaderIDs.SMAA_Flop, sheet, blendPass);
            cmd.SetGlobalTexture("_BlendTex", ShaderIDs.SMAA_Flop);
            cmd.BlitFullscreenTriangle(context.source, context.destination, sheet, (int)Pass.NeighborhoodBlending);

            cmd.ReleaseTemporaryRT(ShaderIDs.SMAA_Flip);
            cmd.ReleaseTemporaryRT(ShaderIDs.SMAA_Flop);

            cmd.EndSample("SubpixelMorphologicalAntialiasing");
        }
    }
}
