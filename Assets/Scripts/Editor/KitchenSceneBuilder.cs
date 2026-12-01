using System;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using F = SaveEnergyEG.Editor.Diorama3DFactory;

namespace SaveEnergyEG.Editor
{
    public static class KitchenSceneBuilder
    {
        private static readonly Color Navy = C("102F3B");
        private static readonly Color Green = C("147D54");
        private static readonly Color Muted = C("526D72");

        private static TMP_FontAsset font;
        private static Sprite rounded, circle, bolt;
        private static Texture2D floorTex;

        private static MenuNavigation navigation;
        private static KitchenLevel level;

        [MenuItem("Save Energy EG/Create Kitchen Gameplay")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before building the scene.");
            if (scene.path != "Assets/Scenes/Level2_Kitchen.unity")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Level2_Kitchen.unity");
            }

            F.ClearCache();
            LoadAssets();
            SetupCamera();
            SetupCanvas();
            SetupWorld();
            PolishGameplayHud.ApplyToCurrentScene(scene, "Level2_Kitchen");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[Save Energy EG 3D] Kitchen 3D diorama scene built and saved successfully!");
        }

        private static void LoadAssets()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/RoundedPanel.png");
            circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Circle.png");
            bolt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Lightning.png");
            floorTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Floor_Kitchen.png");
        }

        private static void SetupCamera()
        {
            F.SetupCamera(
                position: new Vector3(0f, 13.0f, -13.2f),
                lookAt: new Vector3(0f, 0.25f, -0.7f),
                fov: 39f,
                bgColor: C("0E1A1F"));
        }

        private static void SetupCanvas()
        {
            var canvasObj = GameObject.Find("Save Energy EG UI");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("Save Energy EG UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MenuNavigation));
            }

            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            navigation = canvasObj.GetComponent<MenuNavigation>();

            var oldContent = canvasObj.transform.Find("Content");
            if (oldContent != null) oldContent.gameObject.SetActive(false);

            var bg = canvasObj.transform.Find("Background");
            if (bg != null) bg.gameObject.SetActive(false);

            var existingGameplay = canvasObj.transform.Find("KitchenGameplay");
            if (existingGameplay != null)
            {
                Undo.DestroyObjectImmediate(existingGameplay.gameObject);
            }

            var root = R(canvasObj.transform, "KitchenGameplay", 0, 0, 1600, 900);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Create Kitchen Gameplay UI");

            level = root.gameObject.AddComponent<KitchenLevel>();

            var hud = R(root, "TopHUD", 0, 390, 1520, 105);
            hud.anchorMin = new Vector2(0.5f, 1f);
            hud.anchorMax = new Vector2(0.5f, 1f);
            hud.pivot = new Vector2(0.5f, 1f);
            hud.anchoredPosition = new Vector2(0, -12);

            var titleCard = P(hud, "TitleCard", -580, 2, 250, 56, Color.white);
            T(titleCard, "Brand", "SAVE ENERGY / EG", 0, 13, 230, 16, 12, Green, true, TextAlignmentOptions.Center);
            T(titleCard, "Title", "Kitchen", 0, -9, 230, 26, 20, Navy, true, TextAlignmentOptions.Center);

            var missionCard = P(hud, "MissionCard", -160, 2, 420, 56, Color.white);
            var missionLabel = T(missionCard, "MissionText", "Target Appliances Off: 0 / 4  •  Fridge: ON (Safe)", 0, 0, 400, 36, 14, Navy, true, TextAlignmentOptions.Center);
            Set(level, "missionProgressText", missionLabel);

            Stat(hud, "Score", "SCORE", "scoreText", 120);
            Stat(hud, "Time", "TIME LEFT", "timerText", 285);
            Stat(hud, "Saved", "ENERGY SAVED", "savedText", 450);
            Stat(hud, "Consumption", "CONSUMPTION", "consumptionText", 615);

            var backBtn = B(hud, "BackToLevels", "< Levels", 725, 2, 95, 48, Color.white, Navy);
            Link(backBtn, "LevelSelection");

            var warningRoot = P(root, "WarningBanner", 0, 305, 820, 46, C("FFEAEA"));
            warningRoot.GetComponent<UnityEngine.UI.Image>().color = new Color(0.95f, 0.25f, 0.25f, 0.95f);
            var warnText = T(warningRoot, "WarningText", "FOOD SPOILAGE WARNING! Refrigerator must stay ON!", 0, 0, 800, 32, 16, Color.white, true, TextAlignmentOptions.Center);
            Set(level, "warningBanner", warningRoot.gameObject);
            Set(level, "warningBannerText", warnText);
            warningRoot.gameObject.SetActive(false);

            Results(root, true);
            Results(root, false);
        }

        private static void SetupWorld()
        {
            foreach (var oldName in new[] { "Kitchen2D", "Kitchen3D" })
            {
                var oldWorld = GameObject.Find(oldName);
                if (oldWorld != null) Undo.DestroyObjectImmediate(oldWorld);
            }

            var world = new GameObject("Kitchen3D");
            Undo.RegisterCreatedObjectUndo(world, "Create Kitchen3D");
            world.transform.position = Vector3.zero;

            F.SetupLighting(world.transform, new Color(1f, 0.97f, 0.92f), 1.15f, new Color(0.34f, 0.38f, 0.41f));

            // 1. Floor
            var floorMat = F.GetMaterial("KitchenFloor", new Color(0.95f, 0.92f, 0.88f), 0f, 0.35f, null, floorTex, new Vector2(13f, 7.5f));
            var floorRoot = new GameObject("Floor");
            floorRoot.transform.SetParent(world.transform, false);
            F.CreateFloor(floorRoot.transform, "RoomFloor", new Vector3(0f, 0f, -0.75f), 17.8f, 9.5f, floorMat);

            // 2. Cutaway 3D Walls
            var wallMat = F.GetMaterial("KitchenWall", C("EAE5DC"), 0f, 0.2f);
            var trimMat = F.GetMaterial("WallTrim", C("102F3B"), 0.05f, 0.35f);
            var wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(world.transform, false);

            F.CreateWall(wallsRoot.transform, "Wall_North", new Vector3(0f, 0f, 3.55f), 17.8f, 0.8f, 2.85f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_South", new Vector3(0f, 0f, -5.05f), 17.8f, 0.8f, 0.42f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_West", new Vector3(-8.4f, 0f, -0.75f), 0.8f, 9.5f, 2.85f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_East", new Vector3(8.4f, 0f, -0.75f), 0.8f, 9.5f, 2.85f, 2.9f, wallMat, trimMat);

            // 3. Kitchen Furniture & Counters
            var furnRoot = new GameObject("Furniture");
            furnRoot.transform.SetParent(world.transform, false);

            var cabMat = F.GetMaterial("KitchenCab", C("D8E2DC"), 0.05f, 0.4f);
            var counterBody = C("F4F1EA");
            var counterTop = C("B89778");

            // Overhead Cabinets mounted on north wall center
            F.Box(furnRoot.transform, "CabinetsCenter", new Vector3(0f, 2.15f, 2.82f), new Vector3(4.2f, 0.78f, 0.55f), cabMat);

            // Main Sink Counter
            var sink = F.CreateCabinetStand(furnRoot.transform, "CounterSink", new Vector3(0f, 0f, 2.35f), new Vector3(1.55f, 0.85f, 0.78f), counterBody, counterTop);
            var basinMat = F.GetMaterial("SinkBasin", C("94A3B8"), 0.7f, 0.75f);
            F.Box(sink.transform, "Basin", new Vector3(0f, 0.87f, 0f), new Vector3(0.76f, 0.06f, 0.48f), basinMat);
            F.Box(sink.transform, "Faucet", new Vector3(0f, 1.02f, 0.22f), new Vector3(0.08f, 0.26f, 0.08f), basinMat);

            F.CreateRug(furnRoot.transform, "SinkMat", new Vector3(0f, 0f, 1.45f), 1.45f, 0.75f, C("526B62"), C("B9C9B8"));

            F.CreateCabinetStand(furnRoot.transform, "CounterNorthLeft", new Vector3(-3.2f, 0f, 2.35f), new Vector3(1.75f, 0.85f, 0.78f), counterBody, counterTop);
            F.CreateCabinetStand(furnRoot.transform, "CounterNorthRight", new Vector3(3.2f, 0f, 2.35f), new Vector3(1.75f, 0.85f, 0.78f), counterBody, counterTop);
            F.CreateCabinetStand(furnRoot.transform, "CounterMicrowave", new Vector3(-6.4f, 0f, -2.5f), new Vector3(1.65f, 0.82f, 0.80f), counterBody, counterTop);
            F.CreateCabinetStand(furnRoot.transform, "CounterKettle", new Vector3(6.4f, 0f, -2.5f), new Vector3(1.65f, 0.82f, 0.80f), counterBody, counterTop);

            // Kitchen Island
            var island = F.CreateCabinetStand(furnRoot.transform, "KitchenIsland", new Vector3(0f, 0f, -0.7f), new Vector3(2.25f, 0.88f, 1.05f), C("264653"), C("E9E2D0"));
            var stoolMat = F.GetMaterial("WoodWarm", C("9A6842"), 0.05f, 0.45f);
            F.Cyl(island.transform, "StoolL", new Vector3(-0.6f, 0.30f, -0.72f), new Vector3(0.34f, 0.30f, 0.34f), stoolMat);
            F.Cyl(island.transform, "StoolR", new Vector3(0.6f, 0.30f, -0.72f), new Vector3(0.34f, 0.30f, 0.34f), stoolMat);

            // A single herb planter keeps the wall outlet and corner paths clear.
            F.CreatePlant(furnRoot.transform, "HerbPlant2", new Vector3(4.8f, 0f, 2.5f), 0.9f);

            // 4. Kitchen Appliances
            var appRoot = new GameObject("Appliances");
            appRoot.transform.SetParent(world.transform, false);

            var targets = new EnergyAppliance[4];
            targets[0] = CreateMicrowave(appRoot.transform, new Vector3(-6.4f, 0.82f, -2.5f));
            targets[1] = CreateOven(appRoot.transform, new Vector3(6.6f, 0f, 2.35f));
            targets[2] = CreateKitchenLight(appRoot.transform, new Vector3(0f, 2.65f, 0.95f));
            targets[3] = CreateKettle(appRoot.transform, new Vector3(6.4f, 0.82f, -2.5f));
            var fridge = CreateFridge(appRoot.transform, new Vector3(-6.6f, 0f, 2.3f));

            ApplianceControlPlacement.DeviceButton(targets[0], new Vector3(.28f, .24f, -.30f));
            ApplianceControlPlacement.DeviceButton(targets[1], new Vector3(.34f, .83f, -.53f));
            ApplianceControlPlacement.WallSwitch(targets[2], new Vector3(-7.98f, 1.2f, .45f), -90f);
            ApplianceControlPlacement.DeviceButton(targets[3], new Vector3(0f, .09f, -.43f));
            ApplianceControlPlacement.WallPlug(fridge, new Vector3(-4.8f, 1.05f, 3.12f), 0f);

            var serializedLevel = new SerializedObject(level);
            var arrayProp = serializedLevel.FindProperty("targetAppliances");
            arrayProp.arraySize = targets.Length;
            for (int i = 0; i < targets.Length; i++)
            {
                arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
            }
            serializedLevel.FindProperty("refrigerator").objectReferenceValue = fridge;

            // 5. Player Character
            var playerController = F.Create3DPlayer(world.transform, new Vector3(0f, 0f, -3.2f));
            serializedLevel.FindProperty("player").objectReferenceValue = playerController;
            serializedLevel.ApplyModifiedPropertiesWithoutUndo();

        }

        private static EnergyAppliance CreateMicrowave(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Microwave");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.85f;
            trig.isTrigger = true;

            var bodyMat = F.GetMaterial("MwBody", C("E2E8F0"), 0.3f, 0.6f);
            var winOnMat = F.GetMaterial("MwWinOn", C("FDE047"), 0.1f, 0.7f, C("FACC15") * 1.4f);
            var winOffMat = F.GetMaterial("MwWinOff", C("1E293B"), 0.1f, 0.8f);

            var onVis = BuildMw(go.transform, "OnVisual", bodyMat, winOnMat, true);
            var offVis = BuildMw(go.transform, "OffVisual", bodyMat, winOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Microwave", 25, onVis, offVis, new Vector3(0f, 1.05f, 0f));
        }

        private static GameObject BuildMw(Transform parent, string name, Material body, Material win, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "Shell", new Vector3(0f, 0.24f, 0f), new Vector3(0.86f, 0.48f, 0.54f), body);
            F.Box(root.transform, "DoorGlass", new Vector3(-0.10f, 0.24f, -0.275f), new Vector3(0.52f, 0.34f, 0.02f), win);
            F.Box(root.transform, "Pad", new Vector3(0.28f, 0.24f, -0.275f), new Vector3(0.16f, 0.34f, 0.02f), win);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 0.3f, -0.45f), C("FDE047"), 1.6f, 3.8f);
            return root;
        }

        private static EnergyAppliance CreateOven(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Oven");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.48f, 0f);
            box.size = new Vector3(1.15f, 0.96f, 0.95f);

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.85f;
            trig.isTrigger = true;

            var bodyMat = F.GetMaterial("OvenBody", C("CBD5E1"), 0.5f, 0.6f);
            var darkMat = F.GetMaterial("OvenTop", C("1E293B"), 0.4f, 0.7f);
            var heatOnMat = F.GetMaterial("OvenHeatOn", C("FB923C"), 0.1f, 0.5f, C("F97316") * 1.8f);
            var heatOffMat = F.GetMaterial("OvenHeatOff", C("0F172A"), 0.1f, 0.7f);

            var onVis = BuildOven(go.transform, "OnVisual", bodyMat, darkMat, heatOnMat, true);
            var offVis = BuildOven(go.transform, "OffVisual", bodyMat, darkMat, heatOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Oven", 45, onVis, offVis, new Vector3(0f, 1.65f, 0f));
        }

        private static GameObject BuildOven(Transform parent, string name, Material body, Material dark, Material heat, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "Cabinet", new Vector3(0f, 0.46f, 0f), new Vector3(1.10f, 0.92f, 0.90f), body);
            F.Box(root.transform, "Stovetop", new Vector3(0f, 0.93f, 0f), new Vector3(1.12f, 0.04f, 0.92f), dark);
            F.Cyl(root.transform, "BurnerL", new Vector3(-0.28f, 0.96f, 0.15f), new Vector3(0.28f, 0.02f, 0.28f), heat);
            F.Cyl(root.transform, "BurnerR", new Vector3(0.28f, 0.96f, -0.15f), new Vector3(0.28f, 0.02f, 0.28f), heat);
            var glass = F.GetMaterial(isOn ? "OvenWindowWarm" : "OvenWindowDark",
                isOn ? C("644638") : C("1B252B"), 0.12f, 0.7f,
                isOn ? C("AA6845") * 0.25f : Color.black);
            F.Box(root.transform, "DoorFrame", new Vector3(0f, 0.43f, -0.46f), new Vector3(0.86f, 0.57f, 0.035f), dark);
            F.Box(root.transform, "Window", new Vector3(0f, 0.43f, -0.485f), new Vector3(0.72f, 0.42f, 0.02f), glass);
            F.Box(root.transform, "DoorHandle", new Vector3(0f, 0.75f, -0.52f), new Vector3(0.64f, 0.04f, 0.07f), body);
            F.Cyl(root.transform, "ControlLeft", new Vector3(-0.34f, 0.83f, -0.48f), new Vector3(0.06f, 0.025f, 0.06f), body).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            F.Cyl(root.transform, "ControlRight", new Vector3(0.34f, 0.83f, -0.48f), new Vector3(0.06f, 0.025f, 0.06f), body).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 0.65f, -0.65f), C("FB923C"), 0.8f, 2.5f);
            return root;
        }

        private static EnergyAppliance CreateKitchenLight(Transform parent, Vector3 pos)
        {
            var go = new GameObject("KitchenLight");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.center = new Vector3(0f, -2.1f, 0f);
            trig.radius = 2.1f;
            trig.isTrigger = true;

            var cordMat = F.GetMaterial("MetalDark", C("1B2A30"), 0.6f, 0.5f);
            var shadeMat = F.GetMaterial("KitchenShade", C("147D54"), 0.2f, 0.5f);
            var bulbOnMat = F.GetMaterial("BulbOn", C("FFF3B0"), 0f, 0.9f, C("FFE066") * 2.5f);
            var bulbOffMat = F.GetMaterial("BulbOff", C("5B676D"), 0f, 0.3f);

            var onVis = BuildLamp(go.transform, "OnVisual", cordMat, shadeMat, bulbOnMat, true);
            var offVis = BuildLamp(go.transform, "OffVisual", cordMat, shadeMat, bulbOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Kitchen Light", 10, onVis, offVis, new Vector3(0f, -0.8f, 0f));
        }

        private static GameObject BuildLamp(Transform parent, string name, Material cord, Material shade, Material bulb, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Cyl(root.transform, "Cord", new Vector3(0f, 0.35f, 0f), new Vector3(0.05f, 0.35f, 0.05f), cord);
            F.Cyl(root.transform, "Shade", Vector3.zero, new Vector3(0.85f, 0.16f, 0.85f), shade);
            F.Sphere(root.transform, "Bulb", new Vector3(0f, -0.14f, 0f), new Vector3(0.30f, 0.30f, 0.30f), bulb);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, -0.45f, 0f), C("FFF0B3"), 4.2f, 10f);
            return root;
        }

        private static EnergyAppliance CreateKettle(Transform parent, Vector3 pos)
        {
            var go = new GameObject("ElectricKettle");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.85f;
            trig.isTrigger = true;

            var metalMat = F.GetMaterial("KettleSteel", C("E2E8F0"), 0.7f, 0.8f);
            var darkMat = F.GetMaterial("MetalDark", C("1B2A30"), 0.5f, 0.5f);
            var glowOnMat = F.GetMaterial("KettleOn", C("38BDF8"), 0.1f, 0.7f, C("0EA5E9") * 1.8f);
            var glowOffMat = F.GetMaterial("KettleOff", C("334155"), 0.1f, 0.4f);

            var onVis = BuildKettle(go.transform, "OnVisual", metalMat, darkMat, glowOnMat, true);
            var offVis = BuildKettle(go.transform, "OffVisual", metalMat, darkMat, glowOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Electric Kettle", 20, onVis, offVis, new Vector3(0f, 1.15f, 0f));
        }

        private static GameObject BuildKettle(Transform parent, string name, Material metal, Material dark, Material glow, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Cyl(root.transform, "Base", new Vector3(0f, 0.03f, 0f), new Vector3(0.42f, 0.03f, 0.42f), dark);
            F.Cyl(root.transform, "Ring", new Vector3(0f, 0.07f, 0f), new Vector3(0.38f, 0.02f, 0.38f), glow);
            F.Cyl(root.transform, "Body", new Vector3(0f, 0.28f, 0f), new Vector3(0.34f, 0.21f, 0.34f), metal);
            F.Box(root.transform, "Handle", new Vector3(0.22f, 0.30f, 0f), new Vector3(0.10f, 0.26f, 0.06f), dark);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 0.35f, -0.35f), C("38BDF8"), 1.5f, 3.5f);
            return root;
        }

        private static EnergyAppliance CreateFridge(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Refrigerator");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.0f, 0f);
            box.size = new Vector3(1.25f, 2.0f, 1.05f);

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.95f;
            trig.isTrigger = true;

            var bodyMat = F.GetMaterial("FridgeBody", C("E6F4F1"), 0.3f, 0.7f);
            var handleMat = F.GetMaterial("MetalSilver", C("94A3B8"), 0.8f, 0.8f);
            var ledOnMat = F.GetMaterial("FridgeLedOn", C("4ADE80"), 0f, 0.7f, C("22C55E") * 1.8f);
            var ledOffMat = F.GetMaterial("FridgeLedOff", C("EF4444"), 0f, 0.4f);

            var onVis = BuildFridge(go.transform, "OnVisual", bodyMat, handleMat, ledOnMat, true);
            var offVis = BuildFridge(go.transform, "OffVisual", bodyMat, handleMat, ledOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Refrigerator", 40, onVis, offVis, new Vector3(0f, 2.35f, 0f));
        }

        private static GameObject BuildFridge(Transform parent, string name, Material body, Material handle, Material led, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "Body", new Vector3(0f, 0.98f, 0f), new Vector3(1.18f, 1.96f, 0.98f), body);
            F.Box(root.transform, "Seam", new Vector3(0f, 1.32f, -0.495f), new Vector3(1.16f, 0.03f, 0.02f), handle);
            F.Box(root.transform, "HandleTop", new Vector3(-0.38f, 1.62f, -0.52f), new Vector3(0.06f, 0.38f, 0.05f), handle);
            F.Box(root.transform, "HandleBot", new Vector3(-0.38f, 0.92f, -0.52f), new Vector3(0.06f, 0.56f, 0.05f), handle);
            F.Box(root.transform, "StatusPanel", new Vector3(0.28f, 1.56f, -0.50f), new Vector3(0.24f, 0.12f, 0.02f), led);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 1.5f, -0.7f), C("86EFAC"), 1.4f, 4.0f);
            return root;
        }

        private static EnergyAppliance WireAppliance(GameObject go, string title, int units, GameObject onVis, GameObject offVis, Vector3 promptLocalPos)
        {
            var prompt = F.CreateWorldPrompt(go.transform, promptLocalPos, font);
            var feedback = F.CreateWorldFeedback(go.transform, promptLocalPos + new Vector3(0f, 0.5f, 0f), font);

            var comp = go.AddComponent<EnergyAppliance>();
            F.SetField(comp, "applianceName", title);
            F.SetField(comp, "energyUnits", units);
            F.SetField(comp, "startsOn", true);
            F.SetField(comp, "onVisual", onVis);
            F.SetField(comp, "offVisual", offVis);
            F.SetField(comp, "promptRoot", prompt.root);
            F.SetField(comp, "promptText", prompt.label);
            F.SetField(comp, "feedbackRoot", feedback.root);
            F.SetField(comp, "feedbackText", feedback.label);
            return comp;
        }

        private static void Results(RectTransform root, bool won)
        {
            var overlay = P(root, won ? "VictoryPanel" : "GameOverPanel", 0, 0, 1600, 900, new Color(.03f, .12f, .16f, .88f), false);
            overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one; overlay.sizeDelta = Vector2.zero;
            overlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var panel = P(overlay, "ResultCard", 0, 0, 850, 610, C("F5F8F2"));
            T(panel, "Eyebrow", won ? "KITCHEN ENERGY SAVED" : "KITCHEN MISSION INCOMPLETE", 0, 240, 740, 40, 20, Green, true, TextAlignmentOptions.Center);
            T(panel, "Title", won ? "Victory!" : "Game Over", 0, 163, 740, 90, 64, Navy, true, TextAlignmentOptions.Center);
            T(panel, "Message", won ? "Great job! You cut waste while keeping the fridge running!" : "Remember: Essential appliances like the fridge must stay ON!", 0, 85, 760, 55, 23, Muted, false, TextAlignmentOptions.Center);
            var summary = T(panel, "FinalResults", "", 0, -10, 760, 110, 26, Navy, true, TextAlignmentOptions.Center);
            Set(level, won ? "victorySummary" : "gameOverSummary", summary);

            UnityEngine.UI.Button first;
            if (won)
            {
                first = B(panel, "NextLevel", "Next Level (Bedroom) >", 0, -125, 610, 65, Green, Color.white);
                Link(first, "Level3_Bedroom");
                Link(B(panel, "VictoryRetry", "Retry Kitchen", -158, -205, 294, 60, C("E0F3E7"), Navy), "Level2_Kitchen");
                Link(B(panel, "VictoryMainMenu", "Main Menu", 158, -205, 294, 60, C("E0F3E7"), Navy), "MainMenu");
            }
            else
            {
                first = B(panel, "GameOverRetry", "Try Again", 0, -125, 610, 65, Green, Color.white);
                Link(first, "Level2_Kitchen");
                Link(B(panel, "GameOverMainMenu", "Main Menu", 0, -205, 610, 60, C("E0F3E7"), Navy), "MainMenu");
            }
            T(panel, "SimulationNote", "Energy values are simulated for learning.", 0, -267, 750, 30, 18, Muted, false, TextAlignmentOptions.Center);
            Set(level, won ? "victoryPanel" : "gameOverPanel", overlay.gameObject);
            Set(level, won ? "victoryFirstButton" : "gameOverFirstButton", first.gameObject);
            overlay.gameObject.SetActive(false);
        }

        private static void Stat(Transform parent, string name, string title, string field, float x)
        {
            var card = P(parent, name + "Card", x, 2, 145, 56, Color.white);
            T(card, "Heading", title, 0, 13, 135, 16, 11, Muted, true, TextAlignmentOptions.Center);
            var value = T(card, "Value", name == "Time" ? "60s" : (name == "Consumption" ? "140" : "0"), 0, -9, 135, 30, 20, Navy, true, TextAlignmentOptions.Center);
            Set(level, field, value);
        }

        private static RectTransform R(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(w, h); return rect;
        }

        private static RectTransform P(Transform parent, string name, float x, float y, float w, float h, Color color, bool round = true)
        {
            var rect = R(parent, name, x, y, w, h);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color; image.raycastTarget = false;
            if (round && rounded != null) { image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced; }
            return rect;
        }

        private static TextMeshProUGUI T(Transform parent, string name, string text, float x, float y, float w, float h, float size, Color color, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var label = R(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; label.alignment = align;
            label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.Normal; return label;
        }

        private static UnityEngine.UI.Button B(Transform parent, string name, string label, float x, float y, float w, float h, Color bg, Color fg)
        {
            var rect = P(parent, name, x, y, w, h, bg);
            rect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
            var colors = button.colors; colors.highlightedColor = C("CEE8DC"); colors.selectedColor = C("CEE8DC"); colors.pressedColor = C("A3CDBA"); button.colors = colors;
            T(rect, "Label", label, 0, 0, w - 10, h - 4, 18, fg, true, TextAlignmentOptions.Center); return button;
        }

        private static void Link(UnityEngine.UI.Button button, string scene)
        {
            if (navigation != null)
                UnityEventTools.AddStringPersistentListener(button.onClick, navigation.LoadScene, scene);
        }

        private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value) => F.SetField(target, field, value);
        private static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }
    }
}
