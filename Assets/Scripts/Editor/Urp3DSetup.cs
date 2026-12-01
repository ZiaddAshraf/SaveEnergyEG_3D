using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SaveEnergyEG.Editor
{
    public static class Urp3DSetup
    {
        private const string Renderer3DPath = "Assets/Settings/Renderer3D.asset";
        private const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";

        [MenuItem("Save Energy EG/Configure 3D URP Renderer")]
        public static string Configure()
        {
            if (!Directory.Exists("Assets/Settings"))
                Directory.CreateDirectory("Assets/Settings");

            var renderer3D = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer3DPath);
            if (renderer3D == null)
            {
                renderer3D = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer3D, Renderer3DPath);
                EditorUtility.SetDirty(renderer3D);
                AssetDatabase.SaveAssets();
                renderer3D = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer3DPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urpAsset != null && renderer3D != null)
            {
                var so = new SerializedObject(urpAsset);
                var listProp = so.FindProperty("m_RendererDataList");
                if (listProp != null)
                {
                    listProp.arraySize = 1;
                    listProp.GetArrayElementAtIndex(0).objectReferenceValue = renderer3D;
                }
                var defaultIdx = so.FindProperty("m_DefaultRendererIndex");
                if (defaultIdx != null) defaultIdx.intValue = 0;

                var mainShadows = so.FindProperty("m_MainLightShadowsSupported");
                if (mainShadows != null) mainShadows.boolValue = true;
                var addLights = so.FindProperty("m_AdditionalLightsRenderingMode");
                if (addLights != null) addLights.intValue = 1; // PerPixel
                var maxAdd = so.FindProperty("m_AdditionalLightsPerObjectLimit");
                if (maxAdd != null) maxAdd.intValue = 8;

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(urpAsset);

                GraphicsSettings.defaultRenderPipeline = urpAsset;
                QualitySettings.renderPipeline = urpAsset;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Save Energy EG 3D] Configured UniversalRP with 3D UniversalRendererData (" + Renderer3DPath + ").");
            return "Configured 3D URP Renderer successfully.";
        }
    }
}
