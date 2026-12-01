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
                position: new Vector3(0f, 11.9f, -12.6f),
                lookAt: new Vector3(0f, 0.35f, -0.55f),
                fov: 42f,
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

            F.SetupLighting(world.transform, C("FFF0D8"), 1.08f, C("6A7068"));

            // 1. Floor
            var floorMat = F.GetMaterial("KitchenFloor", C("E8E4D9"), 0f, 0.18f, null, floorTex, new Vector2(12f, 7f));
            var floorRoot = new GameObject("Floor");
            floorRoot.transform.SetParent(world.transform, false);
            F.CreateFloor(floorRoot.transform, "RoomFloor", new Vector3(0f, 0f, -0.75f), 17.8f, 9.5f, floorMat);
            var floorTileA = F.GetMaterial("KitchenTileWarm", C("E5E0D4"), 0f, .22f);
            var floorTileB = F.GetMaterial("KitchenTileSage", C("D8DED4"), 0f, .22f);
            for (int row = 0; row < 9; row++)
                for (int column = 0; column < 17; column++)
                    F.Box(floorRoot.transform, "FloorTile", new Vector3(-8f + column, .004f, -4.75f + row),
                        new Vector3(.99f, .008f, .99f), (row + column) % 2 == 0 ? floorTileA : floorTileB);

            // 2. Cutaway 3D Walls
            var wallMat = F.GetMaterial("KitchenWall", C("F3EEE3"), 0f, 0.18f);
            var trimMat = F.GetMaterial("KitchenWallTrim", C("526B64"), 0.05f, 0.35f);
            var wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(world.transform, false);

            F.CreateWall(wallsRoot.transform, "Wall_North", new Vector3(0f, 0f, 3.55f), 17.8f, 0.8f, 2.85f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_South", new Vector3(0f, 0f, -5.05f), 17.8f, 0.8f, 0.42f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_West", new Vector3(-8.4f, 0f, -0.75f), 0.8f, 9.5f, 2.85f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_East", new Vector3(8.4f, 0f, -0.75f), 0.8f, 9.5f, 2.85f, 2.9f, wallMat, trimMat);

            // 3. Kitchen Furniture & Counters
            var furnRoot = new GameObject("Furniture");
            furnRoot.transform.SetParent(world.transform, false);

            BuildKitchenFurniture(furnRoot.transform);

            // 4. Kitchen Appliances
            var appRoot = new GameObject("Appliances");
            appRoot.transform.SetParent(world.transform, false);

            var targets = new EnergyAppliance[4];
            targets[0] = CreateMicrowave(appRoot.transform, new Vector3(-4.7f, 0.86f, 2.35f));
            targets[1] = CreateOven(appRoot.transform, new Vector3(6.45f, 0f, 2.35f));
            targets[2] = CreateKitchenLight(appRoot.transform, new Vector3(1.65f, 1.94f, 2.55f));
            targets[3] = CreateKettle(appRoot.transform, new Vector3(3.75f, 0.86f, 2.35f));
            var fridge = CreateFridge(appRoot.transform, new Vector3(-6.6f, 0f, 2.3f));

            ApplianceControlPlacement.WallPlug(targets[0], new Vector3(-4.7f, 1.55f, 3.12f), 0f, true);
            ApplianceControlPlacement.WallSwitch(targets[2], new Vector3(7.98f, 1.2f, -3.55f), 90f);
            ApplianceControlPlacement.WallPlug(targets[3], new Vector3(3.75f, 1.48f, 3.12f), 0f, true);
            ApplianceControlPlacement.WallPlug(fridge, new Vector3(-7.98f, .55f, 2.3f), -90f, true);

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

        private static void BuildKitchenFurniture(Transform parent)
        {
            var cabinet = C("8FAE9F");
            var worktop = C("D6C8AD");
            var wood = F.GetMaterial("KitchenOak", C("946F50"), .05f, .46f);
            var white = F.GetMaterial("KitchenWarmWhite", C("F7F3E9"), 0f, .3f);
            var metal = F.GetMaterial("KitchenBrushedSteel", C("A6B3B1"), .72f, .7f);
            var dark = F.GetMaterial("KitchenCharcoal", C("34454A"), .18f, .42f);
            var tileA = F.GetMaterial("KitchenBacksplashA", C("D9E8E0"), 0f, .45f);
            var tileB = F.GetMaterial("KitchenBacksplashB", C("BBD2C8"), 0f, .45f);

            // One continuous work zone replaces the separated counter islands.
            Transform sink = null;
            foreach (float x in new[] { -4.65f, -2.55f, -.45f, 1.65f, 3.75f })
            {
                var baseCabinet = F.CreateCabinetStand(parent, "BaseCabinet" + x, new Vector3(x, 0f, 2.35f),
                    new Vector3(2.02f, .86f, .8f), cabinet, worktop);
                if (Mathf.Approximately(x, -.45f)) sink = baseCabinet.transform;
            }
            F.CreateCabinetStand(parent, "OvenSideCabinet", new Vector3(5.25f, 0f, 2.35f),
                new Vector3(.98f, .86f, .8f), cabinet, worktop);
            F.CreateCabinetStand(parent, "RightReturnCabinet", new Vector3(7.12f, 0f, 1.22f),
                new Vector3(.82f, .86f, 1.45f), cabinet, worktop);
            F.Box(parent, "ContinuousToeKick", new Vector3(-.15f, .09f, 1.91f),
                new Vector3(11.0f, .16f, .06f), dark);

            // Ceramic backsplash and a window centered on the sink.
            F.Box(parent, "BacksplashGrout", new Vector3(0f, 1.33f, 3.11f),
                new Vector3(13.15f, .83f, .035f), white);
            for (int row = 0; row < 3; row++)
                for (int column = 0; column < 22; column++)
                {
                    float x = -6.28f + column * .60f + (row % 2 == 1 ? .30f : 0f);
                    if (x > 6.3f) continue;
                    F.Box(parent, "GlazedTile", new Vector3(x, 1.06f + row * .27f, 3.075f),
                        new Vector3(.58f, .25f, .022f), (row + column) % 4 == 0 ? tileB : tileA);
                }
            F.Box(parent, "WindowFrame", new Vector3(-.45f, 2.18f, 3.065f),
                new Vector3(2.3f, 1.05f, .10f), wood);
            F.Box(parent, "WindowGlass", new Vector3(-.45f, 2.18f, 3.0f),
                new Vector3(2.08f, .84f, .035f), F.GetMaterial("KitchenWindow", C("89B3B7"), .08f, .65f));
            F.Box(parent, "WindowMullion", new Vector3(-.45f, 2.18f, 2.965f),
                new Vector3(.055f, .88f, .04f), white);
            F.Box(parent, "WindowSill", new Vector3(-.45f, 1.62f, 2.86f),
                new Vector3(2.5f, .08f, .42f), wood);

            foreach (float x in new[] { -4.7f, -2.55f, 1.65f, 3.75f })
            {
                F.Box(parent, "UpperCabinet", new Vector3(x, 2.36f, 2.86f),
                    new Vector3(1.9f, .78f, .48f), F.GetMaterial("KitchenUpperCabinet", cabinet, .05f, .35f));
                F.Box(parent, "UpperCabinetDoor", new Vector3(x, 2.34f, 2.59f),
                    new Vector3(1.75f, .66f, .035f), F.GetMaterial("KitchenUpperDoor", C("A9C5B6"), .05f, .3f));
                F.Box(parent, "UpperDoorHandle", new Vector3(x + .66f, 2.34f, 2.56f),
                    new Vector3(.035f, .22f, .045f), metal);
            }
            F.Box(parent, "OvenHood", new Vector3(6.45f, 2.52f, 2.81f),
                new Vector3(1.55f, .38f, .7f), metal);
            F.Box(parent, "OvenHoodLip", new Vector3(6.45f, 2.29f, 2.51f),
                new Vector3(1.7f, .08f, .1f), dark);

            if (sink != null)
            {
                F.Box(sink, "SinkRim", new Vector3(0f, .89f, -.04f),
                    new Vector3(1.05f, .035f, .58f), metal);
                F.Box(sink, "SinkBasin", new Vector3(0f, .91f, -.04f),
                    new Vector3(.88f, .025f, .43f), dark);
                F.Cyl(sink, "FaucetStem", new Vector3(0f, 1.04f, .29f),
                    new Vector3(.045f, .17f, .045f), metal);
                F.Box(sink, "FaucetSpout", new Vector3(0f, 1.22f, .12f),
                    new Vector3(.07f, .05f, .37f), metal);
            }
            F.CreateRug(parent, "SinkRunner", new Vector3(-.45f, 0f, 1.35f),
                1.85f, .68f, C("55746A"), C("D2DDCA"));

            var island = F.CreateCabinetStand(parent, "PreparationIsland", new Vector3(.25f, 0f, -.85f),
                new Vector3(2.65f, .9f, 1.18f), C("426F69"), worktop);
            F.Box(island.transform, "CuttingBoard", new Vector3(-.35f, .925f, -.05f),
                new Vector3(.65f, .025f, .36f), wood);
            F.Cyl(island.transform, "FruitBowl", new Vector3(.68f, .96f, .12f),
                new Vector3(.3f, .07f, .3f), white);
            foreach (float x in new[] { -.55f, 1.05f })
            {
                F.Cyl(parent, "IslandStoolSeat", new Vector3(x, .48f, -1.88f),
                    new Vector3(.32f, .07f, .32f), wood);
                F.Cyl(parent, "IslandStoolLeg", new Vector3(x, .22f, -1.88f),
                    new Vector3(.045f, .22f, .045f), dark);
            }

            // A small breakfast nook fills the unused corner without blocking travel.
            F.Box(parent, "BreakfastTableTop", new Vector3(-4.45f, .73f, -2.75f),
                new Vector3(1.9f, .1f, 1.02f), wood);
            var tableCollider = new GameObject("BreakfastTableCollision");
            tableCollider.transform.SetParent(parent, false);
            tableCollider.transform.position = new Vector3(-4.45f, 0f, -2.75f);
            var tableBox = tableCollider.AddComponent<BoxCollider>();
            tableBox.center = new Vector3(0f, .37f, 0f);
            tableBox.size = new Vector3(1.9f, .74f, 1.02f);
            foreach (float x in new[] { -5.25f, -3.65f })
                foreach (float z in new[] { -3.15f, -2.35f })
                    F.Box(parent, "BreakfastTableLeg", new Vector3(x, .36f, z),
                        new Vector3(.08f, .72f, .08f), wood);
            foreach (float x in new[] { -5.85f, -3.05f })
            {
                F.Box(parent, "BreakfastChairSeat", new Vector3(x, .43f, -2.75f),
                    new Vector3(.55f, .08f, .55f), F.GetMaterial("KitchenChair", cabinet, .05f, .3f));
                F.Box(parent, "BreakfastChairBack", new Vector3(x + (x < -4f ? -.25f : .25f), .76f, -2.75f),
                    new Vector3(.08f, .62f, .55f), F.GetMaterial("KitchenChair", cabinet, .05f, .3f));
            }
            F.Cyl(parent, "BreakfastCup", new Vector3(-4.45f, .82f, -2.75f),
                new Vector3(.1f, .09f, .1f), white);
        }

        private static EnergyAppliance CreateMicrowave(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Microwave");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.85f;
            trig.isTrigger = true;

            var bodyMat = F.GetMaterial("MwBody", C("D8DCDD"), 0.3f, 0.55f);
            var winOnMat = F.GetMaterial("MwWinOn", C("34403D"), 0.1f, 0.55f, C("B68752") * .35f);
            var winOffMat = F.GetMaterial("MwWinOff", C("1E292D"), 0.1f, 0.55f);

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
            F.Box(root.transform, "ControlPad", new Vector3(.32f, .24f, -.277f),
                new Vector3(.17f, .34f, .025f), F.GetMaterial("MicrowavePad", C("3C4A4B"), .2f, .4f));
            F.Box(root.transform, "ClockDisplay", new Vector3(.32f, .34f, -.296f),
                new Vector3(.11f, .055f, .012f), F.GetMaterial(isOn ? "MicrowaveClockOn" : "MicrowaveClockOff",
                    isOn ? C("A8E1CF") : C("364645"), .1f, .4f,
                    isOn ? C("8FE8D2") * 1.8f : Color.black));
            F.Box(root.transform, "PowerIndicator", new Vector3(.32f, .105f, -.298f),
                new Vector3(.045f, .025f, .012f), F.GetMaterial(isOn ? "MicrowaveIndicatorOn" : "MicrowaveIndicatorOff",
                    isOn ? C("B9E472") : C("394447"), 0f, .3f,
                    isOn ? C("B9E472") * 1.6f : Color.black));
            foreach (float y in new[] { .24f, .17f })
                F.Box(root.transform, "KeypadButton", new Vector3(.32f, y, -.299f),
                    new Vector3(.065f, .028f, .01f), body);
            if (isOn) F.AddPointLight(root.transform, new Vector3(-.08f, .24f, -.37f), C("E8C58E"), .35f, 1.7f);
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
            var heatOnMat = F.GetMaterial("OvenHeatOn", C("A16445"), 0.25f, 0.5f, C("F28747") * 1.2f);
            var heatOffMat = F.GetMaterial("OvenHeatOff", C("333C3F"), 0.25f, 0.5f);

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
            F.Cyl(root.transform, "BurnerL", new Vector3(-0.28f, 0.96f, 0.15f), new Vector3(0.22f, 0.02f, 0.22f), heat);
            F.Cyl(root.transform, "BurnerR", new Vector3(0.28f, 0.96f, -0.15f), new Vector3(0.22f, 0.02f, 0.22f), heat);
            var glass = F.GetMaterial(isOn ? "OvenWindowWarm" : "OvenWindowDark",
                isOn ? C("644638") : C("1B252B"), 0.12f, 0.7f,
                isOn ? C("E58A4D") * .9f : Color.black);
            F.Box(root.transform, "DoorFrame", new Vector3(0f, 0.43f, -0.46f), new Vector3(0.86f, 0.57f, 0.035f), dark);
            F.Box(root.transform, "Window", new Vector3(0f, 0.43f, -0.485f), new Vector3(0.72f, 0.42f, 0.02f), glass);
            F.Box(root.transform, "DoorHandle", new Vector3(0f, 0.75f, -0.52f), new Vector3(0.64f, 0.04f, 0.07f), body);
            F.Box(root.transform, "OvenControlStrip", new Vector3(0f, .84f, -.48f),
                new Vector3(1.04f, .16f, .04f), dark);
            foreach (float x in new[] { -.34f, .34f })
            {
                var knob = F.Cyl(root.transform, "OvenKnob", new Vector3(x, .84f, -.52f),
                    new Vector3(.065f, .025f, .065f), body);
                knob.transform.localRotation = Quaternion.Euler(90f, 0f, isOn ? 40f : 0f);
            }
            F.Box(root.transform, "OvenStatus", new Vector3(0f, .84f, -.515f),
                new Vector3(.045f, .045f, .01f), F.GetMaterial(isOn ? "OvenStatusOn" : "OvenStatusOff",
                    isOn ? C("F2B873") : C("596566"), .05f, .3f,
                    isOn ? C("F2A45D") * 1.8f : Color.black));
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, .7f, -.6f), C("F2A768"), .5f, 2.2f);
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

            var housingMat = F.GetMaterial("KitchenShade", C("7B9A87"), 0.1f, 0.35f);
            var bulbOnMat = F.GetMaterial("KitchenBulbOn", C("F7E9C7"), 0f, 0.65f, C("FFE8AF") * .65f);
            var bulbOffMat = F.GetMaterial("KitchenBulbOff", C("5B676D"), 0f, 0.3f);

            var onVis = BuildLamp(go.transform, "OnVisual", housingMat, bulbOnMat, true);
            var offVis = BuildLamp(go.transform, "OffVisual", housingMat, bulbOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Kitchen Light", 10, onVis, offVis, new Vector3(0f, -0.25f, 0f));
        }

        private static GameObject BuildLamp(Transform parent, string name, Material housing, Material bulb, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "UnderCabinetHousing", Vector3.zero, new Vector3(1.35f, .08f, .18f), housing);
            F.Box(root.transform, "Diffuser", new Vector3(0f, -.045f, -.035f), new Vector3(1.27f, .012f, .1f), bulb);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, -.20f, -.22f), C("FFF0D3"), .9f, 4.5f);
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
            var glowOnMat = F.GetMaterial("KettleOn", C("9ACBBE"), 0.1f, 0.5f, C("80E0CA") * 1.8f);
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
            F.Box(root.transform, "KettleStatus", new Vector3(0f, .085f, -.219f),
                new Vector3(.09f, .035f, .012f), F.GetMaterial(isOn ? "KettleStatusOn" : "KettleStatusOff",
                    isOn ? C("B8F1DC") : C("45514F"), 0f, .35f,
                    isOn ? C("8AE7C9") * 1.8f : Color.black));
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, .1f, -.3f), C("8AE7C9"), .35f, 1.3f);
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
            var ledOnMat = F.GetMaterial("FridgeLedOn", C("A9DFCE"), 0f, 0.5f, C("9BE9D3") * 1.7f);
            var ledOffMat = F.GetMaterial("FridgeLedOff", C("53605E"), 0f, 0.4f);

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
            F.Box(root.transform, "StatusPanel", new Vector3(.28f, 1.56f, -.50f),
                new Vector3(.30f, .17f, .025f), F.GetMaterial("FridgeStatusBezel", C("34464A"), .1f, .5f));
            foreach (float x in new[] { .22f, .31f })
                F.Box(root.transform, "TemperatureReadout", new Vector3(x, 1.56f, -.518f),
                    new Vector3(.055f, .085f, .012f), led);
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
