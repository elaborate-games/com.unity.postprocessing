using System;
using UnityEngine.Serialization;

namespace UnityEngine.Rendering.PostProcessing
{
    /// <summary>
    /// This class holds settings for the Fast Approximate Anti-aliasing (FXAA) effect.
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    [Serializable]
    public sealed class FastApproximateAntialiasing
    {
        /// <summary>
        /// If <c>true</c>, it will use a slightly lower quality but faster variant of FXAA. Highly
        /// recommended on mobile platforms.
        /// </summary>
        [FormerlySerializedAs("mobileOptimized")]
        [Tooltip("Boost performances by lowering the effect quality. This setting is meant to be used on mobile and other low-end platforms but can also provide a nice performance boost on desktops and consoles.")]
        public bool fastMode = false;

        /// <summary>
        /// Set this to <c>true</c> if you need to keep the alpha channel untouched. Else it will
        /// use this channel to store internal data used to speed up and improve visual quality.
        /// </summary>
        [Tooltip("Keep alpha channel. This will slightly lower the effect quality but allows rendering against a transparent background.\nThis setting has no effect if the camera render target has no alpha channel.")]
        public bool keepAlpha = false;

        /// <summary>
        /// Civitates: how strongly FXAA blends away detail smaller than a pixel. 0 (our default)
        /// switches this blend off and leaves only the smoothing along edges, 0.75 is the default
        /// of the FXAA reference code, 1 is what this package used as a fixed value (softest
        /// picture, calmest thin lines).
        /// </summary>
        [Range(0f, 1f)]
        [Tooltip("How strongly FXAA blends away detail smaller than a pixel. 0 = only edges are smoothed, 0.75 = the FXAA default, 1 = softest picture and calmest thin lines (the package's former fixed value).")]
        public float subpixelBlending = 0f;

        /// <summary>
        /// Civitates: contrast-adaptive sharpening after the anti-aliasing (0 = off), as SMAA has it.
        /// </summary>
        [Range(0f, 1f)]
        [Tooltip("Contrast-adaptive sharpening after the anti-aliasing (0 = off).")]
        public float sharpening = 0.25f;
    }
}
