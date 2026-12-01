using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class Preview3DRenderer
    {
        public static void CaptureAllRooms()
        {
            string outDir = @"D:\SaveEnergyEG_3D\Previews";
            Directory.CreateDirectory(outDir);

            // Warm up shaders before first capture
            Shader.WarmupAllShaders();

            string[] scenes =
            {
                "Assets/Scenes/Level2_Kitchen.unity",
                "Assets/Scenes/Level3_Bedroom.unity",
                "Assets/Scenes/Level1_LivingRoom.unity"
            };

            foreach (var path in scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var cam = Camera.main;
                if (cam == null) continue;

                int w = 1280, h = 720;
                var rt = new RenderTexture(w, h, 24);
                cam.targetTexture = rt;
                cam.Render();
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();

                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);

                string pngPath = Path.Combine(outDir, scene.name + ".png");
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Debug.Log("[Save Energy EG 3D] Captured preview: " + pngPath);
            }
        }
    }
}
