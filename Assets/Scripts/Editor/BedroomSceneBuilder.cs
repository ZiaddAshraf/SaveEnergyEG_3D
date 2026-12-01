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
    public static class BedroomSceneBuilder
    {
        private static readonly Color Navy = C("102F3B");
        private static readonly Color Green = C("147D54");
        private static readonly Color Muted = C("526D72");

        private static TMP_FontAsset font;
        private static Sprite rounded, circle, bolt;
        private static Texture2D floorTex;

        private static MenuNavigation navigation;
        private static BedroomLevel level;

        [MenuItem("Save Energy EG/Create Bedroom Gameplay")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before building the scene.");
            if (scene.path != "Assets/Scenes/Level3_Bedroom.unity")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Level3_Bedroom.unity");
            }

            F.ClearCache();
            LoadAssets();
            SetupCamera();
            SetupCanvas();
            SetupWorld();
            PolishGameplayHud.ApplyToCurrentScene(scene, "Level3_Bedroom");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[Save Energy EG 3D] Bedroom 3D diorama scene built and saved successfully!");
        }

        private static void LoadAssets()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/RoundedPanel.png");
            circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Circle.png");
            bolt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Lightning.png");
            floorTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Floor_Bedroom.png");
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

            var existingGameplay = canvasObj.transform.Find("BedroomGameplay");
            if (existingGameplay != null)
            {
                Undo.DestroyObjectImmediate(existingGameplay.gameObject);
            }

            var root = R(canvasObj.transform, "BedroomGameplay", 0, 0, 1600, 900);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Create Bedroom Gameplay UI");

            level = root.gameObject.AddComponent<BedroomLevel>();

            var hud = R(root, "TopHUD", 0, 390, 1520, 105);
            hud.anchorMin = new Vector2(0.5f, 1f);
            hud.anchorMax = new Vector2(0.5f, 1f);
            hud.pivot = new Vector2(0.5f, 1f);
            hud.anchoredPosition = new Vector2(0, -12);

            var titleCard = P(hud, "TitleCard", -580, 2, 250, 56, Color.white);
            T(titleCard, "Brand", "SAVE ENERGY / EG", 0, 13, 230, 16, 12, Green, true, TextAlignmentOptions.Center);
            T(titleCard, "Title", "Bedroom", 0, -9, 230, 26, 20, Navy, true, TextAlignmentOptions.Center);

            var missionCard = P(hud, "MissionCard", -160, 2, 380, 56, Color.white);
            var missionLabel = T(missionCard, "MissionText", "Devices Switched Off: 0 / 5", 0, 0, 360, 36, 15, Navy, true, TextAlignmentOptions.Center);
            Set(level, "missionProgressText", missionLabel);

            Stat(hud, "Score", "SCORE", "scoreText", 120);
            Stat(hud, "Time", "TIME LEFT", "timerText", 285);
            Stat(hud, "Saved", "ENERGY SAVED", "savedText", 450);
            Stat(hud, "Consumption", "CONSUMPTION", "consumptionText", 615);

            var backBtn = B(hud, "BackToLevels", "< Levels", 725, 2, 95, 48, Color.white, Navy);
            Link(backBtn, "LevelSelection");

            Results(root, true);
            Results(root, false);
        }

        private static void SetupWorld()
        {
            foreach (var oldName in new[] { "Bedroom2D", "Bedroom3D" })
            {
                var oldWorld = GameObject.Find(oldName);
                if (oldWorld != null) Undo.DestroyObjectImmediate(oldWorld);
            }

            var world = new GameObject("Bedroom3D");
            Undo.RegisterCreatedObjectUndo(world, "Create Bedroom3D");
            world.transform.position = Vector3.zero;
            Application.runInBackground = true;

            F.SetupLighting(world.transform, new Color(0.92f, 0.94f, 1f), 1.0f, new Color(0.28f, 0.33f, 0.39f));

            // 1. Floor
            var floorMat = F.GetMaterial("BedroomFloor", new Color(0.92f, 0.87f, 0.78f), 0f, 0.3f, null, floorTex, new Vector2(13f, 7.5f));
            var floorRoot = new GameObject("Floor");
            floorRoot.transform.SetParent(world.transform, false);
            F.CreateFloor(floorRoot.transform, "RoomFloor", new Vector3(0f, 0f, -0.75f), 17.8f, 9.5f, floorMat);

            // 2. Cutaway 3D Walls
            var wallMat = F.GetMaterial("BedroomWall", C("DCE3EA"), 0f, 0.15f);
            var trimMat = F.GetMaterial("WallTrim", C("102F3B"), 0.05f, 0.35f);
            var wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(world.transform, false);

            F.CreateWall(wallsRoot.transform, "Wall_North", new Vector3(0f, 0f, 3.55f), 17.8f, 0.8f, 2.85f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_South", new Vector3(0f, 0f, -5.05f), 17.8f, 0.8f, 0.42f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_West", new Vector3(-8.4f, 0f, -0.75f), 0.8f, 9.5f, 2.85f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_East", new Vector3(8.4f, 0f, -0.75f), 0.8f, 9.5f, 2.85f, 2.9f, wallMat, trimMat);

            // 3. Bedroom Furniture
            var furnRoot = new GameObject("Furniture");
            furnRoot.transform.SetParent(world.transform, false);

            // Window on North Wall
            var frameMat = F.GetMaterial("WindowFrame", C("F8FAFC"), 0.05f, 0.4f);
            var glassMat = F.GetMaterial("NightSkyGlass", C("1D3557"), 0.1f, 0.85f, C("3B6998") * 0.45f);
            F.Box(furnRoot.transform, "BedroomWindowFrame", new Vector3(0f, 1.75f, 3.12f), new Vector3(2.4f, 1.25f, 0.08f), frameMat);
            F.Box(furnRoot.transform, "BedroomWindowGlass", new Vector3(0f, 1.75f, 3.09f), new Vector3(2.15f, 1.02f, 0.06f), glassMat);

            // Cozy Bed (North-West)
            CreateBed(furnRoot.transform, new Vector3(-5.2f, 0f, 1.85f));

            // Nightstand (right of bed)
            F.CreateCabinetStand(furnRoot.transform, "Nightstand", new Vector3(-3.3f, 0f, 2.25f), new Vector3(0.75f, 0.58f, 0.75f), C("7F5539"), C("B08968"));

            // Wardrobe (against West wall)
            var ward = F.CreateCabinetStand(furnRoot.transform, "Wardrobe", new Vector3(-7.2f, 0f, 1.8f), new Vector3(1.1f, 2.1f, 1.6f), C("6C4A33"), C("8B6347"));
            ward.name = "Wardrobe";

            // Study Desk & Chair (North-East)
            F.CreateCabinetStand(furnRoot.transform, "Desk", new Vector3(5.4f, 0f, 2.2f), new Vector3(1.65f, 0.74f, 0.85f), C("5E503F"), C("D4A373"));
            CreateChair(furnRoot.transform, new Vector3(5.4f, 0f, 1.2f));

            // Center Bedroom Rug
            F.CreateRug(furnRoot.transform, "BedroomRug", new Vector3(0f, 0f, -0.6f), 4.6f, 2.8f, C("2D4F5C"), C("A9BDB7"));

            // Media Console Stand (South-East)
            F.CreateCabinetStand(furnRoot.transform, "BedroomTVStand", new Vector3(6.2f, 0f, -2.5f), new Vector3(1.55f, 0.54f, 0.65f), C("3A4F5A"), C("6B808A"));

            // Bedside charging table near the foot of the bed.
            F.CreateCabinetStand(furnRoot.transform, "ChargingTable", new Vector3(-6.5f, 0f, 0.45f), new Vector3(0.75f, 0.72f, 0.65f), C("7F5539"), C("B08968"));

            // Decorative Corner Plants
            F.CreatePlant(furnRoot.transform, "PlantNE", new Vector3(7.4f, 0f, 2.4f), 0.95f);

            // 4. 5 Interactive Appliances
            var appRoot = new GameObject("Appliances");
            appRoot.transform.SetParent(world.transform, false);

            var appliances = new EnergyAppliance[5];
            appliances[0] = CreateBedroomCeilingLight(appRoot.transform, new Vector3(0f, 2.65f, 0.95f));
            appliances[1] = CreateBedsideLamp(appRoot.transform, new Vector3(-3.3f, 0.58f, 2.25f));
            appliances[2] = CreateComputer(appRoot.transform, new Vector3(5.4f, 0.74f, 2.2f));
            appliances[3] = CreateBedroomTV(appRoot.transform, new Vector3(6.2f, 0.54f, -2.5f));
            appliances[4] = CreatePhoneCharger(appRoot.transform, new Vector3(-6.5f, 0.72f, 0.45f));

            ApplianceControlPlacement.WallSwitch(appliances[0], new Vector3(7.98f, 1.2f, -3.65f), 90f);
            ApplianceControlPlacement.WallPlug(appliances[4], new Vector3(-7.98f, .72f, .45f), -90f, true);

            var serializedLevel = new SerializedObject(level);
            var arrayProp = serializedLevel.FindProperty("appliances");
            arrayProp.arraySize = appliances.Length;
            for (int i = 0; i < appliances.Length; i++)
            {
                arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = appliances[i];
            }

            // 5. Player Character
            var playerController = F.Create3DPlayer(world.transform, new Vector3(0f, 0f, -3.2f));
            serializedLevel.FindProperty("player").objectReferenceValue = playerController;
            serializedLevel.ApplyModifiedPropertiesWithoutUndo();

        }

        private static void CreateBed(Transform parent, Vector3 posXZ)
        {
            var root = new GameObject("Bed");
            root.transform.SetParent(parent, false);
            root.transform.position = posXZ;
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(1.65f, 0.9f, 2.05f);

            var woodMat = F.GetMaterial("WoodDark", C("69452C"), 0.05f, 0.4f);
            var mattressMat = F.GetMaterial("Mattress", C("F8FAFC"), 0f, 0.2f);
            var blanketMat = F.GetMaterial("BedBlanket", C("147D54"), 0f, 0.2f);
            var pillowMat = F.GetMaterial("BedPillow", C("E2E8F0"), 0f, 0.25f);

            F.Box(root.transform, "Frame", new Vector3(0f, 0.20f, 0f), new Vector3(1.60f, 0.30f, 2.00f), woodMat);
            F.Box(root.transform, "Headboard", new Vector3(0f, 0.62f, 0.94f), new Vector3(1.62f, 0.84f, 0.14f), woodMat);
            F.Box(root.transform, "Mattress", new Vector3(0f, 0.42f, -0.04f), new Vector3(1.48f, 0.22f, 1.84f), mattressMat);
            F.Box(root.transform, "Blanket", new Vector3(0f, 0.46f, -0.32f), new Vector3(1.52f, 0.18f, 1.26f), blanketMat);
            F.Box(root.transform, "PillowL", new Vector3(-0.36f, 0.58f, 0.64f), new Vector3(0.56f, 0.14f, 0.36f), pillowMat);
            F.Box(root.transform, "PillowR", new Vector3(0.36f, 0.58f, 0.64f), new Vector3(0.56f, 0.14f, 0.36f), pillowMat);
        }

        private static void CreateChair(Transform parent, Vector3 posXZ)
        {
            var root = new GameObject("Chair");
            root.transform.SetParent(parent, false);
            root.transform.position = posXZ;
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.radius = 0.35f;
            col.height = 0.9f;

            var seatMat = F.GetMaterial("ChairFabric", C("2A4D59"), 0f, 0.25f);
            var metalMat = F.GetMaterial("MetalDark", C("1B2A30"), 0.6f, 0.5f);
            F.Cyl(root.transform, "Base", new Vector3(0f, 0.04f, 0f), new Vector3(0.54f, 0.04f, 0.54f), metalMat);
            F.Cyl(root.transform, "Stem", new Vector3(0f, 0.24f, 0f), new Vector3(0.08f, 0.20f, 0.08f), metalMat);
            F.Box(root.transform, "Seat", new Vector3(0f, 0.44f, 0f), new Vector3(0.52f, 0.10f, 0.52f), seatMat);
            F.Box(root.transform, "Back", new Vector3(0f, 0.74f, -0.22f), new Vector3(0.50f, 0.54f, 0.08f), seatMat);
        }

        private static EnergyAppliance CreateBedroomCeilingLight(Transform parent, Vector3 pos)
        {
            var go = new GameObject("BedroomCeilingLight");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.center = new Vector3(0f, -2.1f, 0f);
            trig.radius = 2.1f;
            trig.isTrigger = true;

            var cordMat = F.GetMaterial("MetalDark", C("1B2A30"), 0.6f, 0.5f);
            var shadeMat = F.GetMaterial("LampShade", C("F6F3E9"), 0.05f, 0.45f);
            var bulbOnMat = F.GetMaterial("BulbOn", C("FFF3B0"), 0f, 0.9f, C("FFE066") * 2.5f);
            var bulbOffMat = F.GetMaterial("BulbOff", C("5B676D"), 0f, 0.3f);

            var onVis = BuildCeilingLamp(go.transform, "OnVisual", cordMat, shadeMat, bulbOnMat, true);
            var offVis = BuildCeilingLamp(go.transform, "OffVisual", cordMat, shadeMat, bulbOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Bedroom Ceiling Light", 15, onVis, offVis, new Vector3(0f, -0.8f, 0f));
        }

        private static GameObject BuildCeilingLamp(Transform parent, string name, Material cord, Material shade, Material bulb, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Cyl(root.transform, "Cord", new Vector3(0f, 0.35f, 0f), new Vector3(0.05f, 0.35f, 0.05f), cord);
            F.Cyl(root.transform, "Shade", Vector3.zero, new Vector3(0.75f, 0.16f, 0.75f), shade);
            F.Sphere(root.transform, "Bulb", new Vector3(0f, -0.14f, 0f), new Vector3(0.28f, 0.28f, 0.28f), bulb);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, -0.45f, 0f), C("FFF0B3"), 4.0f, 9.5f);
            return root;
        }

        private static EnergyAppliance CreateBedsideLamp(Transform parent, Vector3 pos)
        {
            var go = new GameObject("BedsideLamp");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.85f;
            trig.isTrigger = true;

            var baseMat = F.GetMaterial("LampBase", C("B89778"), 0.2f, 0.5f);
            var shadeOnMat = F.GetMaterial("BedShadeOn", C("FDE68A"), 0f, 0.4f, C("F59E0B") * 1.4f);
            var shadeOffMat = F.GetMaterial("BedShadeOff", C("94A3B8"), 0f, 0.2f);

            var onVis = BuildDeskLamp(go.transform, "OnVisual", baseMat, shadeOnMat, true);
            var offVis = BuildDeskLamp(go.transform, "OffVisual", baseMat, shadeOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Bedside Lamp", 10, onVis, offVis, new Vector3(0f, 0.95f, 0f));
        }

        private static GameObject BuildDeskLamp(Transform parent, string name, Material baseMat, Material shadeMat, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Cyl(root.transform, "Base", new Vector3(0f, 0.04f, 0f), new Vector3(0.28f, 0.04f, 0.28f), baseMat);
            F.Cyl(root.transform, "Stem", new Vector3(0f, 0.16f, 0f), new Vector3(0.06f, 0.12f, 0.06f), baseMat);
            F.Cyl(root.transform, "Shade", new Vector3(0f, 0.34f, 0f), new Vector3(0.38f, 0.15f, 0.38f), shadeMat);
            F.Box(root.transform, "LampBaseSwitch", new Vector3(.2f, .08f, -.05f),
                new Vector3(.08f, .035f, .055f), F.GetMaterial(isOn ? "BedLampSwitchOn" : "BedLampSwitchOff",
                    isOn ? C("41504A") : C("293536"), .1f, .35f));
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 0.45f, -0.25f), C("FCD34D"), 2.4f, 5.0f);
            return root;
        }

        private static EnergyAppliance CreateComputer(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Computer");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.9f;
            trig.isTrigger = true;

            var caseMat = F.GetMaterial("PcCase", C("1E293B"), 0.35f, 0.6f);
            var screenOnMat = F.GetMaterial("PcScreenOn", C("60A5FA"), 0.1f, 0.85f, C("3B82F6") * 1.5f);
            var screenOffMat = F.GetMaterial("PcScreenOff", C("0F172A"), 0.1f, 0.7f);

            var onVis = BuildPC(go.transform, "OnVisual", caseMat, screenOnMat, true);
            var offVis = BuildPC(go.transform, "OffVisual", caseMat, screenOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Computer", 50, onVis, offVis, new Vector3(0f, 1.15f, 0f));
        }

        private static GameObject BuildPC(Transform parent, string name, Material caseMat, Material screenMat, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "MonitorStand", new Vector3(-0.15f, 0.08f, 0f), new Vector3(0.24f, 0.16f, 0.16f), caseMat);
            F.Box(root.transform, "MonitorFrame", new Vector3(-0.15f, 0.40f, 0f), new Vector3(0.86f, 0.52f, 0.07f), caseMat);
            F.Box(root.transform, "Screen", new Vector3(-0.15f, 0.40f, -0.04f), new Vector3(0.78f, 0.44f, 0.02f), screenMat);
            F.Box(root.transform, "Tower", new Vector3(0.52f, 0.26f, 0f), new Vector3(0.28f, 0.52f, 0.46f), caseMat);
            F.Box(root.transform, "TowerLed", new Vector3(0.52f, 0.38f, -0.235f), new Vector3(0.06f, 0.18f, 0.02f), screenMat);
            F.Cyl(root.transform, "ComputerPowerButton", new Vector3(.52f, .15f, -.25f),
                new Vector3(.045f, .015f, .045f), F.GetMaterial(isOn ? "PcButtonOn" : "PcButtonOff",
                    isOn ? C("758D82") : C("4D5A5C"), .15f, .35f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            F.Box(root.transform, "Keyboard", new Vector3(-0.15f, 0.02f, -0.24f), new Vector3(0.50f, 0.03f, 0.16f), caseMat);
            if (isOn) F.AddPointLight(root.transform, new Vector3(-0.15f, 0.45f, -0.45f), C("60A5FA"), 2.0f, 4.5f);
            return root;
        }

        private static EnergyAppliance CreateBedroomTV(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Television");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.85f;
            trig.isTrigger = true;

            var bezelMat = F.GetMaterial("TVBezel", C("172126"), 0.3f, 0.6f);
            var screenOnMat = F.GetMaterial("TVScreenOn", C("4CC9F0"), 0.1f, 0.85f, C("3AAED8") * 1.4f);
            var screenOffMat = F.GetMaterial("TVScreenOff", C("0C1214"), 0.1f, 0.8f);

            var onVis = BuildTV(go.transform, "OnVisual", bezelMat, screenOnMat, true);
            var offVis = BuildTV(go.transform, "OffVisual", bezelMat, screenOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Television", 35, onVis, offVis, new Vector3(0f, 1.25f, 0f));
        }

        private static GameObject BuildTV(Transform parent, string name, Material bezel, Material screen, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "Stand", new Vector3(0f, 0.04f, 0f), new Vector3(0.50f, 0.08f, 0.25f), bezel);
            F.Box(root.transform, "Frame", new Vector3(0f, 0.48f, 0f), new Vector3(1.25f, 0.70f, 0.08f), bezel);
            F.Box(root.transform, "Screen", new Vector3(0f, 0.48f, -0.042f), new Vector3(1.15f, 0.60f, 0.02f), screen);
            F.Box(root.transform, "TelevisionPowerButton", new Vector3(.53f, .13f, -.055f),
                new Vector3(.045f, .025f, .012f), F.GetMaterial(isOn ? "BedroomTvButtonOn" : "BedroomTvButtonOff",
                    isOn ? C("82978D") : C("4D5A5C"), .1f, .35f));
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 0.48f, -0.5f), C("66D9FF"), 2.0f, 4.5f);
            return root;
        }

        private static EnergyAppliance CreatePhoneCharger(Transform parent, Vector3 pos)
        {
            var go = new GameObject("PhoneCharger");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.85f;
            trig.isTrigger = true;

            var dockMat = F.GetMaterial("ChargerDock", C("E2E8F0"), 0.2f, 0.6f);
            var phoneMat = F.GetMaterial("PhoneBody", C("0F172A"), 0.4f, 0.7f);
            var screenOnMat = F.GetMaterial("PhoneScreenOn", C("4ADE80"), 0.1f, 0.8f, C("22C55E") * 1.8f);
            var screenOffMat = F.GetMaterial("PhoneScreenOff", C("1E293B"), 0.1f, 0.6f);

            var onVis = BuildCharger(go.transform, "OnVisual", dockMat, phoneMat, screenOnMat, true);
            var offVis = BuildCharger(go.transform, "OffVisual", dockMat, phoneMat, screenOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Phone Charger", 10, onVis, offVis, new Vector3(0f, 0.95f, 0f));
        }

        private static GameObject BuildCharger(Transform parent, string name, Material dock, Material phone, Material screen, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "Dock", new Vector3(0f, 0.04f, 0f), new Vector3(0.42f, 0.08f, 0.34f), dock);
            F.Box(root.transform, "PowerAdapter", new Vector3(0.27f, 0.04f, 0.15f), new Vector3(0.14f, 0.08f, 0.11f), dock);
            F.Box(root.transform, "ChargingCable", new Vector3(0.17f, 0.025f, 0.08f), new Vector3(0.22f, 0.025f, 0.025f), phone);
            var p = F.Box(root.transform, "Phone", new Vector3(0f, 0.22f, 0f), new Vector3(0.22f, 0.38f, 0.04f), phone);
            p.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            var s = F.Box(root.transform, "PhoneScreen", new Vector3(0f, 0.22f, -0.022f), new Vector3(0.18f, 0.32f, 0.01f), screen);
            s.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 0.3f, -0.35f), C("4ADE80"), 1.3f, 3.2f);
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

        private static void Results(Transform parent, bool victory)
        {
            string name = victory ? "VictoryPanel" : "GameOverPanel";
            var overlay = P(parent, name, 0, 0, 1600, 900, new Color(0.04f, 0.11f, 0.15f, 0.85f), false);
            overlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            var card = P(overlay, "ResultCard", 0, 0, 660, 520, Color.white);
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            T(card, "Tag", victory ? "★ ALL ROOMS CLEARED! ★ أتممت جميع الغرف" : "TIME'S UP!", 0, 205, 560, 26, 15, victory ? Green : C("B1402A"), true, TextAlignmentOptions.Center);
            T(card, "Heading", victory ? "🎉 YOU WON! / لقد كسبت! 🎉" : "Needs Improvement", 0, 155, 560, 52, 28, Navy, true, TextAlignmentOptions.Center);

            var summary = T(card, "Summary",
                victory
                    ? "🏆 مبروك! لقد فزت بجميع مراحل توفير الطاقة! 🏆\n★ YOU WON! ALL ROOMS ARE ENERGY EFFICIENT! ★\n\n✓ Living Room Cleared   ✓ Kitchen Cleared   ✓ Bedroom Cleared\nOutstanding work! You have mastered household energy saving!"
                    : "Time ran out before all bedroom devices were shut down.\nMake sure to unplug chargers and turn off electronics!",
                0, 48, 560, 130, 16, Muted, false, TextAlignmentOptions.Center);

            Set(level, victory ? "victorySummary" : "gameOverSummary", summary);

            if (victory)
            {
                var nextBtn = B(card, "NextLevel", "Level Selection  >", 0, -55, 380, 50, Green, Color.white);
                Link(nextBtn, "LevelSelection");
                Set(level, "victoryFirstButton", nextBtn.gameObject);

                var retryBtn = B(card, "Retry", "Play Again", -140, -135, 230, 46, C("EAF3EE"), Navy);
                Link(retryBtn, "Level3_Bedroom");

                var menuBtn = B(card, "MainMenu", "Main Menu", 140, -135, 230, 46, C("EAEFF2"), Navy);
                Link(menuBtn, "MainMenu");

                Set(level, "victoryPanel", overlay.gameObject);
            }
            else
            {
                var retryBtn = B(card, "Retry", "Try Again", -130, -75, 240, 50, Green, Color.white);
                Link(retryBtn, "Level3_Bedroom");
                Set(level, "gameOverFirstButton", retryBtn.gameObject);

                var levelsBtn = B(card, "Levels", "Level Selection", 130, -75, 240, 50, C("EAF3EE"), Navy);
                Link(levelsBtn, "LevelSelection");

                var menuBtn = B(card, "MainMenu", "Main Menu", 0, -145, 280, 44, C("EAEFF2"), Navy);
                Link(menuBtn, "MainMenu");

                Set(level, "gameOverPanel", overlay.gameObject);
            }

            overlay.gameObject.SetActive(false);
        }

        private static void Stat(Transform parent, string name, string title, string field, float x)
        {
            var card = P(parent, name + "Card", x, 2, 145, 56, Color.white);
            T(card, "Heading", title, 0, 13, 135, 16, 11, Muted, true, TextAlignmentOptions.Center);
            var value = T(card, "Value", name == "Time" ? "60s" : (name == "Consumption" ? "120" : "0"), 0, -9, 135, 30, 20, Navy, true, TextAlignmentOptions.Center);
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
