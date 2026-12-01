using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SaveEnergyEG.Editor
{
    /// <summary>
    /// Procedural 3D diorama asset and mesh factory for Save Energy EG 3D.
    /// Creates and persists URP Lit materials under Assets/Materials/Diorama/
    /// and constructs stylized 3D rooms, furniture, appliances, and characters.
    /// </summary>
    public static class Diorama3DFactory
    {
        private const string MatDir = "Assets/Materials/Diorama";
        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

        public static void ClearCache() => MatCache.Clear();

        public static Material GetMaterial(string key, Color baseColor, float metallic = 0.05f, float smoothness = 0.35f, Color? emission = null, Texture2D texture = null, Vector2? tiling = null)
        {
            if (MatCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            if (!Directory.Exists(MatDir))
                Directory.CreateDirectory(MatDir);

            string assetPath = $"{MatDir}/{key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (texture != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
                Vector2 tile = tiling ?? Vector2.one;
                mat.mainTextureScale = tile;
                if (mat.HasProperty("_BaseMap_ST"))
                    mat.SetVector("_BaseMap_ST", new Vector4(tile.x, tile.y, 0f, 0f));
            }

            if (emission.HasValue && emission.Value.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            MatCache[key] = mat;
            return mat;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public static void SetupCamera(Vector3 position, Vector3 lookAt, float fov, Color bgColor)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camObj = new GameObject("Main Camera");
                cam = camObj.AddComponent<Camera>();
                camObj.tag = "MainCamera";
            }

            cam.orthographic = false;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.transform.position = position;
            cam.transform.LookAt(lookAt);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;
        }

        public static void SetupLighting(Transform parent, Color lightColor, float intensity, Color ambientColor)
        {
            var existing = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            foreach (var l in existing)
            {
                if (l != null && l.type == LightType.Directional)
                    Object.DestroyImmediate(l.gameObject);
            }

            var lightGo = new GameObject("SunLight");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.rotation = Quaternion.Euler(54f, -30f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = lightColor;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.65f;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientColor;
            RenderSettings.fog = false;
        }

        public static GameObject CreateFloor(Transform parent, string name, Vector3 centerXZ, float width, float depth, Material mat)
        {
            var floor = Box(parent, name, new Vector3(centerXZ.x, -0.1f, centerXZ.z), new Vector3(width, 0.2f, depth), mat, withCollider: false);
            return floor;
        }

        public static GameObject CreateWall(Transform parent, string name, Vector3 centerXZ, float width, float depth, float visualHeight, float colliderHeight, Material wallMat, Material trimMat, bool addBaseboard = true)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = new Vector3(centerXZ.x, 0f, centerXZ.z);

            var col = wall.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, colliderHeight * 0.5f, 0f);
            col.size = new Vector3(width, colliderHeight, depth);

            Box(wall.transform, "Mesh", new Vector3(0f, visualHeight * 0.5f, 0f), new Vector3(width, visualHeight, depth), wallMat, withCollider: false);

            if (addBaseboard && trimMat != null)
            {
                Box(wall.transform, "Baseboard", new Vector3(0f, 0.09f, 0f), new Vector3(width + 0.04f, 0.18f, depth + 0.04f), trimMat, withCollider: false);
            }

            return wall;
        }

        public static GameObject CreateRug(Transform parent, string name, Vector3 posXZ, float width, float depth, Color outerColor, Color innerColor)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(posXZ.x, 0f, posXZ.z);

            var outerMat = GetMaterial("RugOuter_" + ColorUtility.ToHtmlStringRGB(outerColor), outerColor, 0f, 0.1f);
            var innerMat = GetMaterial("RugInner_" + ColorUtility.ToHtmlStringRGB(innerColor), innerColor, 0f, 0.1f);

            Box(root.transform, "Base", new Vector3(0f, 0.012f, 0f), new Vector3(width, 0.024f, depth), outerMat, withCollider: false);
            Box(root.transform, "Inner", new Vector3(0f, 0.016f, 0f), new Vector3(width * 0.82f, 0.025f, depth * 0.78f), innerMat, withCollider: false);
            return root;
        }

        public static GameObject CreatePlant(Transform parent, string name, Vector3 posXZ, float scale = 1f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(posXZ.x, 0f, posXZ.z);
            root.transform.localScale = Vector3.one * scale;

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.radius = 0.34f;
            col.height = 1.1f;

            var potMat = GetMaterial("PlantPot", Hex("B86341"), 0.05f, 0.45f);
            var soilMat = GetMaterial("PlantSoil", Hex("3C281E"), 0f, 0.15f);
            var leafDark = GetMaterial("LeafDark", Hex("1F6E4A"), 0f, 0.3f);
            var leafBright = GetMaterial("LeafBright", Hex("3FA163"), 0f, 0.35f);

            Cyl(root.transform, "Pot", new Vector3(0f, 0.22f, 0f), new Vector3(0.46f, 0.22f, 0.46f), potMat);
            Cyl(root.transform, "Rim", new Vector3(0f, 0.43f, 0f), new Vector3(0.52f, 0.04f, 0.52f), potMat);
            Cyl(root.transform, "Soil", new Vector3(0f, 0.44f, 0f), new Vector3(0.42f, 0.02f, 0.42f), soilMat);

            Sphere(root.transform, "Foliage1", new Vector3(0f, 0.74f, 0f), new Vector3(0.56f, 0.52f, 0.56f), leafDark);
            Sphere(root.transform, "Foliage2", new Vector3(-0.18f, 0.68f, 0.14f), new Vector3(0.36f, 0.36f, 0.36f), leafBright);
            Sphere(root.transform, "Foliage3", new Vector3(0.18f, 0.72f, -0.12f), new Vector3(0.34f, 0.34f, 0.34f), leafBright);
            Sphere(root.transform, "FoliageTop", new Vector3(0f, 0.96f, 0f), new Vector3(0.34f, 0.32f, 0.34f), leafBright);

            return root;
        }

        public static GameObject CreateSofa(Transform parent, string name, Vector3 posXZ)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(posXZ.x, 0f, posXZ.z);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.48f, 0f);
            col.size = new Vector3(2.25f, 0.96f, 0.95f);

            var fabric = GetMaterial("SofaFabric", Hex("2F6C74"), 0f, 0.2f);
            var cushion = GetMaterial("SofaCushion", Hex("3C828B"), 0f, 0.22f);
            var pillow = GetMaterial("SofaPillow", Hex("F6C779"), 0f, 0.25f);
            var wood = GetMaterial("WoodDark", Hex("69452C"), 0.05f, 0.4f);

            Box(root.transform, "Base", new Vector3(0f, 0.24f, 0f), new Vector3(2.15f, 0.24f, 0.88f), fabric);
            Box(root.transform, "CushionL", new Vector3(-0.52f, 0.42f, 0.06f), new Vector3(0.95f, 0.16f, 0.72f), cushion);
            Box(root.transform, "CushionR", new Vector3(0.52f, 0.42f, 0.06f), new Vector3(0.95f, 0.16f, 0.72f), cushion);
            Box(root.transform, "Backrest", new Vector3(0f, 0.65f, -0.34f), new Vector3(2.15f, 0.62f, 0.22f), fabric);
            Box(root.transform, "ArmL", new Vector3(-1.02f, 0.48f, 0f), new Vector3(0.22f, 0.56f, 0.88f), fabric);
            Box(root.transform, "ArmR", new Vector3(1.02f, 0.48f, 0f), new Vector3(0.22f, 0.56f, 0.88f), fabric);
            Box(root.transform, "PillowL", new Vector3(-0.74f, 0.60f, -0.14f), new Vector3(0.28f, 0.26f, 0.16f), pillow);
            Box(root.transform, "PillowR", new Vector3(0.74f, 0.60f, -0.14f), new Vector3(0.28f, 0.26f, 0.16f), pillow);

            foreach (var lx in new[] { -0.95f, 0.95f })
                foreach (var lz in new[] { -0.34f, 0.34f })
                    Box(root.transform, "Leg", new Vector3(lx, 0.06f, lz), new Vector3(0.1f, 0.12f, 0.1f), wood);

            return root;
        }

        public static GameObject CreateCoffeeTable(Transform parent, string name, Vector3 posXZ)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(posXZ.x, 0f, posXZ.z);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.26f, 0f);
            col.size = new Vector3(1.35f, 0.52f, 0.74f);

            var wood = GetMaterial("WoodWarm", Hex("9A6842"), 0.05f, 0.45f);
            var legMat = GetMaterial("MetalDark", Hex("1B2A30"), 0.6f, 0.5f);
            var bookMat = GetMaterial("BookGreen", Hex("147D54"), 0f, 0.35f);
            var mugMat = GetMaterial("CeramicCream", Hex("F6F3E9"), 0.05f, 0.7f);

            Box(root.transform, "Top", new Vector3(0f, 0.42f, 0f), new Vector3(1.32f, 0.08f, 0.70f), wood);
            Box(root.transform, "Shelf", new Vector3(0f, 0.16f, 0f), new Vector3(1.12f, 0.05f, 0.52f), wood);
            foreach (var lx in new[] { -0.56f, 0.56f })
                foreach (var lz in new[] { -0.26f, 0.26f })
                    Box(root.transform, "Leg", new Vector3(lx, 0.20f, lz), new Vector3(0.07f, 0.40f, 0.07f), legMat);

            Box(root.transform, "Book", new Vector3(-0.22f, 0.49f, 0.04f), new Vector3(0.30f, 0.05f, 0.22f), bookMat);
            Cyl(root.transform, "Mug", new Vector3(0.28f, 0.52f, -0.06f), new Vector3(0.11f, 0.06f, 0.11f), mugMat);
            return root;
        }

        public static GameObject CreateCabinetStand(Transform parent, string name, Vector3 posXZ, Vector3 size, Color bodyColor, Color topColor)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(posXZ.x, 0f, posXZ.z);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, size.y * 0.5f, 0f);
            col.size = size;

            var bodyMat = GetMaterial("Cab_" + ColorUtility.ToHtmlStringRGB(bodyColor), bodyColor, 0.05f, 0.35f);
            var topMat = GetMaterial("Top_" + ColorUtility.ToHtmlStringRGB(topColor), topColor, 0.08f, 0.5f);
            var handleMat = GetMaterial("MetalSilver", Hex("C6D3D6"), 0.75f, 0.7f);

            Box(root.transform, "Body", new Vector3(0f, (size.y - 0.08f) * 0.5f, 0f), new Vector3(size.x, size.y - 0.08f, size.z), bodyMat);
            Box(root.transform, "Top", new Vector3(0f, size.y - 0.04f, 0f), new Vector3(size.x + 0.06f, 0.08f, size.z + 0.06f), topMat);
            Box(root.transform, "HandleL", new Vector3(-size.x * 0.2f, size.y * 0.5f, -size.z * 0.51f), new Vector3(0.16f, 0.04f, 0.04f), handleMat);
            if (size.x > 1.0f)
                Box(root.transform, "HandleR", new Vector3(size.x * 0.2f, size.y * 0.5f, -size.z * 0.51f), new Vector3(0.16f, 0.04f, 0.04f), handleMat);

            return root;
        }

        public static PlayerController Create3DPlayer(Transform parent, Vector3 posXZ)
        {
            var playerObj = new GameObject("Player");
            playerObj.transform.SetParent(parent, false);
            playerObj.transform.position = new Vector3(posXZ.x, 0f, posXZ.z);

            var rb = playerObj.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var col = playerObj.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.radius = 0.32f;
            col.height = 1.3f;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(playerObj.transform, false);

            var shirtMat = GetMaterial("PlayerShirt", Hex("264653"), 0.04f, 0.28f);
            var pantsMat = GetMaterial("PlayerPants", Hex("A3D2F5"), 0.02f, 0.25f);
            var shoeMat = GetMaterial("PlayerShoes", Hex("F6F3E9"), 0.05f, 0.4f);
            var skinMat = GetMaterial("PlayerSkin", Hex("F2C29B"), 0f, 0.3f);
            var hairMat = GetMaterial("PlayerHair", Hex("2A1F1D"), 0f, 0.25f);
            var badgeMat = GetMaterial("PlayerBadge", Hex("B9E472"), 0.1f, 0.5f, Hex("6FA832") * 0.5f);
            var eyeMat = GetMaterial("PlayerEyes", Hex("0B171B"), 0.1f, 0.8f);

            // Legs with hip pivots
            var leftLegPivot = new GameObject("LeftLeg").transform;
            leftLegPivot.SetParent(visual.transform, false);
            leftLegPivot.localPosition = new Vector3(-0.12f, 0.44f, 0f);
            Box(leftLegPivot, "LegMesh", new Vector3(0f, -0.18f, 0f), new Vector3(0.14f, 0.34f, 0.15f), pantsMat);
            Box(leftLegPivot, "Shoe", new Vector3(0f, -0.39f, 0.04f), new Vector3(0.15f, 0.10f, 0.22f), shoeMat);

            var rightLegPivot = new GameObject("RightLeg").transform;
            rightLegPivot.SetParent(visual.transform, false);
            rightLegPivot.localPosition = new Vector3(0.12f, 0.44f, 0f);
            Box(rightLegPivot, "LegMesh", new Vector3(0f, -0.18f, 0f), new Vector3(0.14f, 0.34f, 0.15f), pantsMat);
            Box(rightLegPivot, "Shoe", new Vector3(0f, -0.39f, 0.04f), new Vector3(0.15f, 0.10f, 0.22f), shoeMat);

            // Torso (Black T-Shirt)
            Box(visual.transform, "Torso", new Vector3(0f, 0.72f, 0f), new Vector3(0.42f, 0.50f, 0.28f), shirtMat);
            Box(visual.transform, "EcoBadge", new Vector3(0f, 0.76f, 0.15f), new Vector3(0.14f, 0.14f, 0.04f), badgeMat);
            Box(visual.transform, "BackBadge", new Vector3(0f, 0.77f, -0.15f), new Vector3(0.19f, 0.15f, 0.025f), badgeMat);

            // Arms with shoulder pivots (short t-shirt sleeves + bare forearms)
            var leftArmPivot = new GameObject("LeftArm").transform;
            leftArmPivot.SetParent(visual.transform, false);
            leftArmPivot.localPosition = new Vector3(-0.28f, 0.90f, 0f);
            Box(leftArmPivot, "Sleeve", new Vector3(0f, -0.06f, 0f), new Vector3(0.13f, 0.14f, 0.14f), shirtMat);
            Box(leftArmPivot, "Forearm", new Vector3(0f, -0.18f, 0f), new Vector3(0.10f, 0.14f, 0.10f), skinMat);
            Sphere(leftArmPivot, "Hand", new Vector3(0f, -0.28f, 0f), new Vector3(0.11f, 0.11f, 0.11f), skinMat);

            var rightArmPivot = new GameObject("RightArm").transform;
            rightArmPivot.SetParent(visual.transform, false);
            rightArmPivot.localPosition = new Vector3(0.28f, 0.90f, 0f);
            Box(rightArmPivot, "Sleeve", new Vector3(0f, -0.06f, 0f), new Vector3(0.13f, 0.14f, 0.14f), shirtMat);
            Box(rightArmPivot, "Forearm", new Vector3(0f, -0.18f, 0f), new Vector3(0.10f, 0.14f, 0.10f), skinMat);
            Sphere(rightArmPivot, "Hand", new Vector3(0f, -0.28f, 0f), new Vector3(0.11f, 0.11f, 0.11f), skinMat);

            // Head, hair, eyes (+Z is forward!)
            Sphere(visual.transform, "Head", new Vector3(0f, 1.18f, 0f), new Vector3(0.38f, 0.38f, 0.38f), skinMat);
            Sphere(visual.transform, "Hair", new Vector3(0f, 1.24f, -0.04f), new Vector3(0.41f, 0.34f, 0.40f), hairMat);
            Cyl(visual.transform, "Cap", new Vector3(0f, 1.39f, 0f), new Vector3(0.23f, 0.07f, 0.23f), shirtMat);
            Sphere(visual.transform, "EyeL", new Vector3(-0.08f, 1.19f, 0.17f), new Vector3(0.055f, 0.065f, 0.04f), eyeMat);
            Sphere(visual.transform, "EyeR", new Vector3(0.08f, 1.19f, 0.17f), new Vector3(0.055f, 0.065f, 0.04f), eyeMat);

            var ctrl = playerObj.AddComponent<PlayerController>();
            SetField(ctrl, "visualTransform", visual.transform);
            SetField(ctrl, "leftLeg", leftLegPivot);
            SetField(ctrl, "rightLeg", rightLegPivot);
            SetField(ctrl, "leftArm", leftArmPivot);
            SetField(ctrl, "rightArm", rightArmPivot);
            return ctrl;
        }

        public static (GameObject root, TMP_Text label) CreateWorldPrompt(Transform parent, Vector3 localPos, TMP_FontAsset font)
        {
            var promptObj = new GameObject("Prompt");
            promptObj.transform.SetParent(parent, false);
            promptObj.transform.localPosition = localPos;

            var bgMat = GetMaterial("PromptBg", Hex("0A1D22"), 0f, 0.2f);
            var borderMat = GetMaterial("PromptBorder", Hex("B9E472"), 0.1f, 0.5f, Hex("6AA832") * 0.4f);

            Box(promptObj.transform, "Border", new Vector3(0f, 0f, 0.02f), new Vector3(2.28f, 0.56f, 0.03f), borderMat);
            Box(promptObj.transform, "Backplate", new Vector3(0f, 0f, 0f), new Vector3(2.18f, 0.48f, 0.04f), bgMat);

            var textObj = new GameObject("Label");
            textObj.transform.SetParent(promptObj.transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0f, -0.04f);

            var tmp = textObj.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.text = "[E] Turn Off";
            tmp.fontSize = 3.0f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = new Vector2(2.1f, 0.45f);

            promptObj.SetActive(false);
            return (promptObj, tmp);
        }

        public static (GameObject root, TMP_Text label) CreateWorldFeedback(Transform parent, Vector3 localPos, TMP_FontAsset font)
        {
            var feedbackObj = new GameObject("Feedback");
            feedbackObj.transform.SetParent(parent, false);
            feedbackObj.transform.localPosition = localPos;

            var textObj = new GameObject("PointsText");
            textObj.transform.SetParent(feedbackObj.transform, false);

            var tmp = textObj.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.text = "+10  NICE SAVE!";
            tmp.fontSize = 3.5f;
            tmp.color = Hex("147D54");
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = new Vector2(3.6f, 0.6f);

            feedbackObj.SetActive(false);
            return (feedbackObj, tmp);
        }

        public static Light AddPointLight(Transform parent, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject("ApplianceLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        public static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool withCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!withCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject Cyl(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool withCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            if (!withCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool withCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            if (!withCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public static void SetField(Object target, string field, Object value)
        {
            var data = new SerializedObject(target);
            var prop = data.FindProperty(field);
            if (prop != null) prop.objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetField(Object target, string field, string value)
        {
            var data = new SerializedObject(target);
            var prop = data.FindProperty(field);
            if (prop != null) prop.stringValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetField(Object target, string field, int value)
        {
            var data = new SerializedObject(target);
            var prop = data.FindProperty(field);
            if (prop != null) prop.intValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetField(Object target, string field, float value)
        {
            var data = new SerializedObject(target);
            var prop = data.FindProperty(field);
            if (prop != null) prop.floatValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetField(Object target, string field, bool value)
        {
            var data = new SerializedObject(target);
            var prop = data.FindProperty(field);
            if (prop != null) prop.boolValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetField(Object target, string field, Vector3 value)
        {
            var data = new SerializedObject(target);
            var prop = data.FindProperty(field);
            if (prop != null) prop.vector3Value = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
