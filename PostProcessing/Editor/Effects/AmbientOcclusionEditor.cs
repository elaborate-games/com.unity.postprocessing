using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    [PostProcessEditor(typeof(AmbientOcclusion))]
    internal sealed class AmbientOcclusionEditor : PostProcessEffectEditor<AmbientOcclusion>
    {
        SerializedParameterOverride m_Mode;
        private SerializedParameterOverride m_Intensity, m_IntensityVolumetric;
        SerializedParameterOverride m_Color;
        SerializedParameterOverride m_AmbientOnly;
        SerializedParameterOverride m_ThicknessModifier;
        SerializedParameterOverride m_ZBias;
        SerializedParameterOverride m_DirectLightingStrength;
        SerializedParameterOverride m_Quality;
        SerializedParameterOverride m_SampleCount;
        SerializedParameterOverride m_Resolution;
        SerializedParameterOverride m_Radius;
        SerializedParameterOverride m_SoftFoliageStart, m_SoftFoliageEnd;

        public override void OnEnable()
        {
            m_Mode = FindParameterOverride(x => x.mode);
            m_Intensity = FindParameterOverride(x => x.intensity);
            m_IntensityVolumetric = FindParameterOverride(x => x.intensityVolumetric);
            m_Color = FindParameterOverride(x => x.color);
            m_AmbientOnly = FindParameterOverride(x => x.ambientOnly);
            m_ThicknessModifier = FindParameterOverride(x => x.thicknessModifier);
            m_ZBias = FindParameterOverride(x => x.zBias);
            m_DirectLightingStrength = FindParameterOverride(x => x.directLightingStrength);
            m_Quality = FindParameterOverride(x => x.quality);
            m_SampleCount = FindParameterOverride(x => x.sampleCount);
            m_Resolution = FindParameterOverride(x => x.resolution);
            m_Radius = FindParameterOverride(x => x.radius);
            m_SoftFoliageStart = FindParameterOverride(x => x.softFoliageStart);
            m_SoftFoliageEnd = FindParameterOverride(x => x.softFoliageEnd);
        }

        public override void OnInspectorGUI()
        {
            PropertyField(m_Mode);
            int aoMode = m_Mode.value.intValue;

            if (RuntimeUtilities.scriptableRenderPipelineActive && (aoMode == (int) AmbientOcclusionMode.ScalableAmbientObscurance ||
                                                                    aoMode == (int) AmbientOcclusionMode.MultiScaleVolumentricAndScalableAmbientObscurance))
            {
                EditorGUILayout.HelpBox("Scalable ambient obscurance doesn't work with scriptable render pipelines.", MessageType.Warning);
                return;
            }

            var isScaleableOn = aoMode == (int) AmbientOcclusionMode.ScalableAmbientObscurance ||
                                aoMode == (int) AmbientOcclusionMode.MultiScaleVolumentricAndScalableAmbientObscurance;
            var isVolumetricOn = aoMode == (int) AmbientOcclusionMode.MultiScaleVolumetricObscurance ||
                                 aoMode == (int) AmbientOcclusionMode.MultiScaleVolumentricAndScalableAmbientObscurance;

            if (isScaleableOn)
                PropertyField(m_Intensity);
            if (isVolumetricOn)
                PropertyField(m_IntensityVolumetric);

            if (isScaleableOn)
            {
                PropertyField(m_Radius);
                PropertyField(m_Quality);
                PropertyField(m_SampleCount);
                PropertyField(m_Resolution);
                PropertyField(m_SoftFoliageStart);
                PropertyField(m_SoftFoliageEnd);
            }

            if (isVolumetricOn)
            {
                if (!SystemInfo.supportsComputeShaders)
                {
                    EditorGUILayout.HelpBox("Multi-scale volumetric obscurance requires compute shader support which is not available on this platform.", MessageType.Error);
                }
                if (EditorUtilities.isTargetingOpenGLES)
                {
                    EditorGUILayout.HelpBox("\"Multi-scale volumetric obscurance requires compute shader support which is not available for OpenGLES.", MessageType.Warning);
                }
                else if (EditorUtilities.isTargetingWebGL)
                {
                    EditorGUILayout.HelpBox("Multi-scale volumetric obscurance requires compute shader support (WebGPU) when running on Web.", MessageType.Warning);
                }

                PropertyField(m_ThicknessModifier);
                PropertyField(m_ZBias);

                if (RuntimeUtilities.scriptableRenderPipelineActive)
                    PropertyField(m_DirectLightingStrength);
            }

            PropertyField(m_Color);
            PropertyField(m_AmbientOnly);

            if (m_AmbientOnly.overrideState.boolValue && m_AmbientOnly.value.boolValue && !RuntimeUtilities.scriptableRenderPipelineActive)
                EditorGUILayout.HelpBox("Ambient-only only works with cameras rendering in Deferred + HDR", MessageType.Info);
        }
    }
}