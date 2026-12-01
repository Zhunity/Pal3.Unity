// ------------------------------------------------------------------------
//  Copyright (c) 2026, Jiaqi (0x7c13) Liu. All rights reserved.
//  See LICENSE file in the project root for license information.
// ------------------------------------------------------------------------

namespace Pal3.Game.Rendering.Toon
{
#if !UNITY_6000_0_OR_NEWER
    using System;
    using System.Reflection;
    using UnityEngine.Rendering;
#endif
    using UnityEngine;
    using UnityEngine.Rendering.Universal;
    using Camera = UnityEngine.Camera;

#if UNITY_6000_0_OR_NEWER
    public sealed class ToonAmbientOcclusionFeature : ScreenSpaceAmbientOcclusion
    {
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            Camera camera = renderingData.cameraData.camera;
            if (camera.cameraType == CameraType.Game &&
                camera.TryGetComponent(out ToonCameraLighting lighting) &&
                lighting.isActiveAndEnabled && lighting.ContactShadowsEnabled)
            {
                base.AddRenderPasses(renderer, ref renderingData);
            }
        }
    }
#else
    public sealed class ToonAmbientOcclusionFeature : ScriptableRendererFeature
    {
        private ScriptableRendererFeature _innerSsao;

        public override void Create()
        {
            DisposeInner();

            Type ssaoType = typeof(UniversalRendererData).Assembly.GetType(
                "UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (ssaoType == null) return;

            _innerSsao = ScriptableObject.CreateInstance(ssaoType) as ScriptableRendererFeature;
            if (_innerSsao == null) return;

            _innerSsao.hideFlags = HideFlags.HideAndDontSave;
            ConfigureSettings(ssaoType, _innerSsao);
            _innerSsao.Create();

            FieldInfo shaderField = ssaoType.GetField("m_Shader", BindingFlags.Instance | BindingFlags.NonPublic);
            if (shaderField != null && shaderField.GetValue(_innerSsao) == null)
            {
                shaderField.SetValue(_innerSsao,
                    Shader.Find("Hidden/Universal Render Pipeline/ScreenSpaceAmbientOcclusion"));
            }
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (_innerSsao == null) return;

            Camera camera = renderingData.cameraData.camera;
            if (camera.cameraType == CameraType.Game &&
                camera.TryGetComponent(out ToonCameraLighting lighting) &&
                lighting.isActiveAndEnabled && lighting.ContactShadowsEnabled)
            {
                _innerSsao.AddRenderPasses(renderer, ref renderingData);
            }
        }

        protected override void Dispose(bool disposing)
        {
            DisposeInner();
        }

        private void DisposeInner()
        {
            if (_innerSsao == null) return;
            _innerSsao.Dispose();
            CoreUtils.Destroy(_innerSsao);
            _innerSsao = null;
        }

        private static void ConfigureSettings(Type ssaoType, ScriptableRendererFeature instance)
        {
            FieldInfo settingsField = ssaoType.GetField("m_Settings", BindingFlags.Instance | BindingFlags.NonPublic);
            object settings = settingsField?.GetValue(instance);
            if (settings == null) return;

            Type settingsType = settings.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            void SetField(string fieldName, object value)
            {
                FieldInfo field = settingsType.GetField(fieldName, flags);
                if (field == null) return;
                if (field.FieldType.IsEnum && value is int intVal)
                {
                    field.SetValue(settings, Enum.ToObject(field.FieldType, intVal));
                }
                else
                {
                    field.SetValue(settings, value);
                }
            }

            SetField("AOMethod", 0);
            SetField("Downsample", true);
            SetField("AfterOpaque", false);
            SetField("Source", 1);
            SetField("NormalSamples", 2);
            SetField("Intensity", 0.95f);
            SetField("DirectLightingStrength", 0f);
            SetField("Radius", 0.32f);
            SetField("Samples", 1);
            SetField("BlurQuality", 0);
            SetField("Falloff", 60f);
            SetField("SampleCount", -1);
        }
    }
#endif
}
