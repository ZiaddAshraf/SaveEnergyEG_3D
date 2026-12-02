using System.IO;
using UnityEditor;
using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class RoomSelectionAssetPrep
    {
        [MenuItem("Save Energy EG/Prepare Room Selection Art")]
        public static void Prepare()
        {
            const string starPath = "Assets/Resources/RoomSelectionStar.png";
            if (!File.Exists(starPath))
            {
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var points = new Vector2[10];
                for (int i = 0; i < points.Length; i++)
                {
                    float angle = Mathf.PI * (i / 5f - .5f);
                    float radius = i % 2 == 0 ? 58f : 25f;
                    points[i] = new Vector2(64 + Mathf.Cos(angle) * radius, 64 + Mathf.Sin(angle) * radius);
                }
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                        if (Inside(points, x + (sx + .5f) * .5f, y + (sy + .5f) * .5f)) hits++;
                    texture.SetPixel(x, y, new Color(1, 1, 1, hits / 4f));
                }
                texture.Apply();
                File.WriteAllBytes(starPath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }

            AssetDatabase.Refresh();
            SetSprite(starPath);
            const string checkPath = "Assets/Resources/RoomSelectionCheck.png";
            if (!File.Exists(checkPath))
            {
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                    {
                        var point = new Vector2(x + (sx + .5f) * .5f, y + (sy + .5f) * .5f);
                        if (DistanceToSegment(point, new Vector2(11, 31), new Vector2(27, 18)) < 5f ||
                            DistanceToSegment(point, new Vector2(27, 18), new Vector2(54, 49)) < 5f) hits++;
                    }
                    texture.SetPixel(x, y, new Color(1, 1, 1, hits / 4f));
                }
                texture.Apply();
                File.WriteAllBytes(checkPath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.Refresh();
            }
            SetSprite(checkPath);
            foreach (string room in new[] { "LivingRoom", "Kitchen", "Bedroom" })
                SetSprite("Assets/Resources/RoomPreviews/" + room + ".png");
            AssetDatabase.SaveAssets();
        }

        private static bool Inside(Vector2[] points, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                if ((points[i].y > y) != (points[j].y > y) &&
                    x < (points[j].x - points[i].x) * (y - points[i].y) / (points[j].y - points[i].y) + points[i].x)
                    inside = !inside;
            return inside;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            var direction = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(point - start, direction) / direction.sqrMagnitude);
            return Vector2.Distance(point, start + direction * t);
        }

        private static void SetSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new IOException("Missing room selection art: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
