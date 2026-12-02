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

        public static void BuildAndVerify()
        {
            Build();
            BedroomVerificationTest.VerifyAll();
            Phase9MissionRulesTests.VerifyAll();
        }

        public static void BuildVerifyAndWindows()
        {
            BuildAndVerify();
            CommandLineBuild.BuildWindows();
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
                position: new Vector3(0f, 11.8f, -12.7f),
                lookAt: new Vector3(0f, 0.35f, -0.65f),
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
            var missionLabel = T(missionCard, "MissionText", "Devices Switched Off: 0 / 7", 0, 0, 360, 36, 15, Navy, true, TextAlignmentOptions.Center);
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

            F.SetupLighting(world.transform, C("FFF0DD"), 1.05f, C("667078"));

            // 1. Floor
            var floorMat = F.GetMaterial("BedroomFloor", C("A98A6D"), 0f, .28f, null, floorTex, new Vector2(12f, 7f));
            var floorRoot = new GameObject("Floor");
            floorRoot.transform.SetParent(world.transform, false);
            F.CreateFloor(floorRoot.transform, "RoomFloor", new Vector3(0f, 0f, -0.75f), 17.8f, 9.5f, floorMat);
            var plankA = F.GetMaterial("BedroomPlankOak", C("A98767"), .02f, .28f);
            var plankB = F.GetMaterial("BedroomPlankHoney", C("B49473"), .02f, .28f);
            for (int row = 0; row < 16; row++)
                for (int column = 0; column < 5; column++)
                    F.Box(floorRoot.transform, "FloorPlank", new Vector3(-7.1f + column * 3.55f, .004f, -5.1f + row * .58f),
                        new Vector3(3.49f, .008f, .56f), (row + column) % 3 == 0 ? plankB : plankA);

            // 2. Cutaway 3D Walls
            var wallMat = F.GetMaterial("BedroomWall", C("EEE9DE"), 0f, .18f);
            var accentMat = F.GetMaterial("BedroomAccentWall", C("65817B"), 0f, .18f);
            var trimMat = F.GetMaterial("BedroomWallTrim", C("415D5B"), .05f, .35f);
            var wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(world.transform, false);

            F.CreateWall(wallsRoot.transform, "Wall_North", new Vector3(0f, 0f, 3.55f), 17.8f, 0.8f, 2.85f, 2.9f, accentMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_South", new Vector3(0f, 0f, -5.05f), 17.8f, 0.8f, 0.42f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_West", new Vector3(-8.4f, 0f, -0.75f), 0.8f, 9.5f, 2.85f, 2.9f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_East", new Vector3(8.4f, 0f, -0.75f), 0.8f, 9.5f, 2.85f, 2.9f, wallMat, trimMat);

            // 3. Bedroom Furniture
            var furnRoot = new GameObject("Furniture");
            furnRoot.transform.SetParent(world.transform, false);

            BuildBedroomFurniture(furnRoot.transform);

            // 4. Eight interactive appliances. The pump must stay on.
            var appRoot = new GameObject("Appliances");
            appRoot.transform.SetParent(world.transform, false);

            var appliances = new EnergyAppliance[8];
            appliances[0] = CreateBedroomCeilingLight(appRoot.transform, new Vector3(0f, 2.28f, 3.04f));
            appliances[1] = CreateBedsideLamp(appRoot.transform, new Vector3(-2.85f, .65f, 2.3f));
            appliances[2] = CreateComputer(appRoot.transform, new Vector3(4.2f, .78f, 2.2f));
            appliances[3] = CreateBedroomTV(appRoot.transform, new Vector3(-4.6f, .55f, -2.75f));
            appliances[4] = CreatePhoneCharger(appRoot.transform, new Vector3(-6.35f, .65f, 2.3f));
            appliances[5] = CreateAquariumPump(appRoot.transform, new Vector3(6.8f, .8f, 2.25f));
            appliances[6] = CreateBedroomFan(appRoot.transform, new Vector3(-1.85f, 0f, .95f));
            appliances[7] = CreateBedroomAC(appRoot.transform, new Vector3(7.88f, 2.25f, -.2f));

            ApplianceControlPlacement.WallSwitch(appliances[0], new Vector3(7.98f, 1.15f, -3.65f), 90f);
            ApplianceControlPlacement.WallPlug(appliances[4], new Vector3(-7.98f, .8f, 2.3f), -90f, true);
            ApplianceControlPlacement.WallPlug(appliances[5], new Vector3(7.98f, .85f, 2.25f), 90f, true);
            ApplianceControlPlacement.RemoteControl(appliances[3], new Vector3(-4.6f, .77f, -.25f));
            ApplianceControlPlacement.WallPlug(appliances[6], new Vector3(-1.85f, .68f, 3.12f), 0f, true);
            ApplianceControlPlacement.WallSwitch(appliances[7], new Vector3(7.98f, 1.18f, -1.25f), 90f);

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

        private static void BuildBedroomFurniture(Transform parent)
        {
            var oak = F.GetMaterial("BedroomOak", C("765942"), .04f, .36f);
            var lightOak = F.GetMaterial("BedroomLightOak", C("B58B68"), .04f, .4f);
            var cream = F.GetMaterial("BedroomCream", C("E9E4D8"), 0f, .25f);
            var metal = F.GetMaterial("BedroomBrass", C("BFA67E"), .5f, .65f);
            var sage = F.GetMaterial("BedroomSage", C("819D91"), 0f, .25f);
            var shadow = F.GetMaterial("BedroomCharcoal", C("2B3E43"), .12f, .4f);

            // A layered window and curtains form the back wall's visual focus.
            F.Box(parent, "WindowFrame", new Vector3(0f, 1.92f, 3.045f), new Vector3(2.65f, 1.32f, .13f), cream);
            F.Box(parent, "NightWindow", new Vector3(0f, 1.92f, 2.97f), new Vector3(2.38f, 1.06f, .025f),
                F.GetMaterial("BedroomNightGlass", C("244458"), .08f, .65f, C("315A70") * .25f));
            F.Box(parent, "WindowCross", new Vector3(0f, 1.92f, 2.94f), new Vector3(.045f, 1.1f, .035f), cream);
            F.Box(parent, "WindowSill", new Vector3(0f, 1.25f, 2.86f), new Vector3(2.85f, .09f, .42f), lightOak);
            foreach (float x in new[] { -1.36f, 1.36f })
            {
                F.Box(parent, "CurtainPanel", new Vector3(x, 1.76f, 2.91f), new Vector3(.48f, 1.62f, .10f), sage);
                F.Cyl(parent, "CurtainTie", new Vector3(x, 1.35f, 2.80f), new Vector3(.27f, .035f, .12f), metal);
            }

            CreateBed(parent, new Vector3(-4.6f, 0f, 1.68f));
            F.CreateCabinetStand(parent, "LeftNightstand", new Vector3(-6.35f, 0f, 2.3f),
                new Vector3(.72f, .65f, .72f), C("765942"), C("B58B68"));
            F.CreateCabinetStand(parent, "RightNightstand", new Vector3(-2.85f, 0f, 2.3f),
                new Vector3(.72f, .65f, .72f), C("765942"), C("B58B68"));
            F.Box(parent, "BedWallPanel", new Vector3(-4.6f, 1.67f, 3.045f),
                new Vector3(3.25f, .72f, .05f), F.GetMaterial("BedroomWallPanel", C("7B988B"), 0f, .2f));
            foreach (float x in new[] { -5.45f, -4.6f, -3.75f })
                F.Box(parent, "BedWallSlat", new Vector3(x, 1.67f, 3.005f), new Vector3(.055f, .72f, .035f), lightOak);

            var wardrobe = F.CreateCabinetStand(parent, "Wardrobe", new Vector3(-7.12f, 0f, -.62f),
                new Vector3(1.12f, 2.2f, 1.75f), C("765942"), C("B58B68"));
            F.Box(wardrobe.transform, "WardrobeDoor", new Vector3(0f, 1.1f, -.89f),
                new Vector3(1.02f, 2.04f, .055f), lightOak);
            F.Box(wardrobe.transform, "WardrobeDoorSeam", new Vector3(0f, 1.1f, -.928f),
                new Vector3(.025f, 2.03f, .015f), oak);
            foreach (float x in new[] { -.13f, .13f })
                F.Box(wardrobe.transform, "WardrobeHandle", new Vector3(x, 1.1f, -.95f),
                    new Vector3(.025f, .22f, .04f), metal);

            F.CreateRug(parent, "BedroomRug", new Vector3(.35f, 0f, -.65f),
                6.2f, 3.2f, C("425D60"), C("CAD5C7"));
            F.Box(parent, "RugCenterPattern", new Vector3(.35f, .016f, -.65f),
                new Vector3(4.8f, .006f, 1.65f), F.GetMaterial("BedroomRugPattern", C("A8BDB0"), 0f, .12f));
            F.Box(parent, "BedBench", new Vector3(-4.6f, .42f, -.25f), new Vector3(1.75f, .42f, .6f), oak);
            F.Box(parent, "BedBenchCushion", new Vector3(-4.6f, .67f, -.25f), new Vector3(1.82f, .12f, .66f), sage);

            // Study zone and shelves share one side of the room.
            F.CreateCabinetStand(parent, "StudyDesk", new Vector3(4.18f, 0f, 2.2f),
                new Vector3(2.5f, .78f, .93f), C("765942"), C("B58B68"));
            CreateChair(parent, new Vector3(4.15f, 0f, 1.08f));
            foreach (float y in new[] { 1.76f, 2.29f })
                F.Box(parent, "WallShelf", new Vector3(4.18f, y, 2.88f), new Vector3(2.65f, .075f, .38f), lightOak);
            foreach (float x in new[] { 3.45f, 3.72f, 4.02f, 4.84f })
                F.Box(parent, "StudyBook", new Vector3(x, 1.96f, 2.88f), new Vector3(.16f, .32f, .2f),
                    x > 4.5f ? sage : cream);
            F.Box(parent, "Pinboard", new Vector3(2.1f, 1.86f, 3.04f),
                new Vector3(.78f, .68f, .05f), oak);
            F.Box(parent, "PinboardNote", new Vector3(2.1f, 1.86f, 3.005f),
                new Vector3(.48f, .4f, .012f), cream);

            F.CreateCabinetStand(parent, "TVConsole", new Vector3(-4.6f, 0f, -2.75f),
                new Vector3(1.72f, .55f, .75f), C("765942"), C("B58B68"));
            F.Box(parent, "TVConsoleShelf", new Vector3(-4.6f, .25f, -2.32f),
                new Vector3(1.55f, .035f, .04f), shadow);
            F.CreateCabinetStand(parent, "AquariumCabinet", new Vector3(6.8f, 0f, 2.25f),
                new Vector3(1.42f, .8f, .9f), C("415D5B"), C("B58B68"));

            F.Box(parent, "ArtFrame", new Vector3(-2.15f, 1.9f, 3.04f),
                new Vector3(.75f, .95f, .08f), oak);
            F.Box(parent, "ArtCanvas", new Vector3(-2.15f, 1.9f, 2.99f),
                new Vector3(.64f, .83f, .02f), cream);
            F.Box(parent, "ArtLandscape", new Vector3(-2.15f, 1.72f, 2.97f),
                new Vector3(.6f, .28f, .015f), sage);
            F.CreatePlant(parent, "FloorPlant", new Vector3(-7.25f, 0f, -3.3f), .9f);

            AddFixedCord(parent, "BedsideLampCord", new Vector3(-2.85f, .7f, 2.53f),
                new Vector3(-2.85f, .7f, 3.12f), false);
            AddFixedCord(parent, "ComputerCord", new Vector3(4.7f, .83f, 2.48f),
                new Vector3(4.7f, .72f, 3.12f), false);
            AddFixedCord(parent, "TelevisionCord", new Vector3(-4.6f, .58f, -3.08f),
                new Vector3(-4.6f, .47f, -4.79f), false);
        }

        private static void AddFixedCord(Transform parent, string name, Vector3 from, Vector3 socket, bool onEastWall)
        {
            var plate = F.GetMaterial("BedroomSocketPlate", C("EAE7DD"), 0f, .4f);
            var opening = F.GetMaterial("BedroomSocketOpening", C("34454A"), .1f, .25f);
            var cord = F.GetMaterial("BedroomPowerCord", C("27383D"), 0f, .2f);
            var socketObject = new GameObject(name + "Socket").transform;
            socketObject.SetParent(parent, false);
            socketObject.position = socket;
            socketObject.rotation = Quaternion.Euler(0f, onEastWall ? 90f : 0f, 0f);
            F.Box(socketObject, "SocketPlate", Vector3.zero, new Vector3(.25f, .3f, .055f), plate);
            F.Box(socketObject, "SocketOpening", new Vector3(0f, 0f, -.036f), new Vector3(.12f, .13f, .012f), opening);
            var direction = socket - from;
            var cable = F.Box(parent, name, (from + socket) * .5f,
                new Vector3(direction.magnitude, .025f, .025f), cord);
            cable.transform.rotation = Quaternion.FromToRotation(Vector3.right, direction);
        }

        private static void CreateBed(Transform parent, Vector3 posXZ)
        {
            var root = new GameObject("Bed");
            root.transform.SetParent(parent, false);
            root.transform.position = posXZ;
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, .45f, 0f);
            col.size = new Vector3(2.5f, .9f, 2.55f);

            var woodMat = F.GetMaterial("WoodDark", C("69452C"), 0.05f, 0.4f);
            var mattressMat = F.GetMaterial("Mattress", C("F8FAFC"), 0f, 0.2f);
            var blanketMat = F.GetMaterial("BedBlanket", C("147D54"), 0f, 0.2f);
            var pillowMat = F.GetMaterial("BedPillow", C("E2E8F0"), 0f, 0.25f);

            F.Box(root.transform, "Frame", new Vector3(0f, .20f, 0f), new Vector3(2.48f, .30f, 2.52f), woodMat);
            F.Box(root.transform, "Headboard", new Vector3(0f, .63f, 1.2f), new Vector3(2.5f, .88f, .16f), woodMat);
            F.Box(root.transform, "Mattress", new Vector3(0f, .42f, -.02f), new Vector3(2.32f, .23f, 2.35f), mattressMat);
            F.Box(root.transform, "Blanket", new Vector3(0f, .51f, -.42f), new Vector3(2.34f, .16f, 1.52f), blanketMat);
            F.Box(root.transform, "BlanketFold", new Vector3(0f, .61f, .25f), new Vector3(2.34f, .04f, .24f),
                F.GetMaterial("BedroomBlanketFold", C("69957D"), 0f, .22f));
            F.Box(root.transform, "PillowL", new Vector3(-.55f, .62f, .78f), new Vector3(.82f, .15f, .43f), pillowMat);
            F.Box(root.transform, "PillowR", new Vector3(.55f, .62f, .78f), new Vector3(.82f, .15f, .43f), pillowMat);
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

            var housingMat = F.GetMaterial("BedroomSconceHousing", C("425D60"), .1f, .4f);
            var bulbOnMat = F.GetMaterial("BedroomSconceOn", C("FFE5AE"), 0f, .65f, C("FFD99B") * 1.2f);
            var bulbOffMat = F.GetMaterial("BedroomSconceOff", C("586461"), 0f, .3f);

            var onVis = BuildCeilingLamp(go.transform, "OnVisual", housingMat, bulbOnMat, true);
            var offVis = BuildCeilingLamp(go.transform, "OffVisual", housingMat, bulbOffMat, false);
            offVis.SetActive(false);

            return WireAppliance(go, "Bedroom Main Light", 15, onVis, offVis, new Vector3(0f, -.8f, 0f));
        }

        private static GameObject BuildCeilingLamp(Transform parent, string name, Material housing, Material bulb, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            foreach (float x in new[] { -2.65f, 2.65f })
            {
                F.Box(root.transform, "WallSconceMount", new Vector3(x, 0f, 0f),
                    new Vector3(.55f, .29f, .12f), housing);
                F.Box(root.transform, "WallSconceDiffuser", new Vector3(x, -.025f, -.075f),
                    new Vector3(.47f, .2f, .045f), bulb);
                if (isOn) F.AddPointLight(root.transform, new Vector3(x, -.12f, -.28f), C("FFE2AE"), 1.5f, 5.5f);
            }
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
            if (isOn)
            {
                F.Box(root.transform, "DesktopWindow", new Vector3(-.15f, .4f, -.055f),
                    new Vector3(.56f, .32f, .012f), F.GetMaterial("BedroomDesktopWindow", C("D7E6E3"), 0f, .3f));
                F.Box(root.transform, "DesktopHeader", new Vector3(-.15f, .53f, -.064f),
                    new Vector3(.56f, .055f, .012f), F.GetMaterial("BedroomDesktopHeader", C("5F8F9B"), 0f, .3f));
                foreach (float y in new[] { .43f, .36f, .29f })
                    F.Box(root.transform, "DesktopLine", new Vector3(-.2f, y, -.064f),
                        new Vector3(.31f, .018f, .012f), F.GetMaterial("BedroomDesktopText", C("839C9D"), 0f, .25f));
            }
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
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Face the bed on the north side.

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
            if (isOn)
            {
                F.Box(root.transform, "TVHorizon", new Vector3(0f, .34f, -.06f),
                    new Vector3(1.11f, .25f, .012f), F.GetMaterial("BedroomTVHorizon", C("3A7274"), 0f, .22f));
                F.Box(root.transform, "TVSun", new Vector3(.3f, .57f, -.061f),
                    new Vector3(.12f, .12f, .012f), F.GetMaterial("BedroomTVSun", C("F6D99A"), 0f, .25f, C("F6D99A") * .4f));
            }
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 0.48f, -0.5f), C("66D9FF"), 2.0f, 4.5f);
            return root;
        }

        private static EnergyAppliance CreateBedroomFan(Transform parent, Vector3 pos)
        {
            var go = new GameObject("BedroomFan");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 105f, 0f); // Aim airflow at the bed.
            var obstacle = new GameObject("BedroomFanObstacle");
            obstacle.transform.SetParent(parent, false);
            obstacle.transform.position = pos;
            var obstacleCollider = obstacle.AddComponent<CapsuleCollider>();
            obstacleCollider.center = new Vector3(0f, .56f, 0f);
            obstacleCollider.radius = .32f;
            obstacleCollider.height = 1.12f;
            var trigger = go.AddComponent<SphereCollider>();
            trigger.radius = 1.8f;
            trigger.isTrigger = true;
            var body = F.GetMaterial("BedroomFanBody", C("E6E9E4"), .15f, .5f);
            var metal = F.GetMaterial("BedroomFanMetal", C("344950"), .45f, .55f);
            var spinning = F.GetMaterial("BedroomFanBladeOn", C("84D8DE"), .1f, .55f, C("6BCBD4") * .3f);
            var still = F.GetMaterial("BedroomFanBladeOff", C("B6C5C5"), .1f, .4f);
            var on = BuildBedroomFan(go.transform, "OnVisual", body, metal, spinning, true, out var rotor);
            var off = BuildBedroomFan(go.transform, "OffVisual", body, metal, still, false, out _);
            off.SetActive(false);
            var appliance = WireAppliance(go, "Electric Fan", 18, on, off, Vector3.up);
            F.SetField(appliance, "rotatingPart", rotor);
            F.SetField(appliance, "rotationAxis", Vector3.forward);
            F.SetField(appliance, "rotationSpeed", 480f);
            return appliance;
        }

        private static GameObject BuildBedroomFan(Transform parent, string name, Material body, Material metal,
            Material blade, bool isOn, out Transform rotor)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Cyl(root.transform, "WeightedBase", new Vector3(0f, .06f, 0f), new Vector3(.54f, .06f, .54f), body);
            F.Cyl(root.transform, "BaseInset", new Vector3(0f, .125f, 0f), new Vector3(.32f, .015f, .32f), metal);
            F.Cyl(root.transform, "AdjustablePole", new Vector3(0f, .57f, 0f), new Vector3(.055f, .51f, .055f), metal);
            F.Box(root.transform, "Motor", new Vector3(0f, 1.1f, .13f), new Vector3(.34f, .32f, .42f), metal);
            F.Box(root.transform, "MotorSide", new Vector3(0f, 1.1f, .35f), new Vector3(.21f, .22f, .12f), body);
            var rotorRoot = new GameObject("Rotor").transform;
            rotorRoot.SetParent(root.transform, false);
            rotorRoot.localPosition = new Vector3(0f, 1.1f, -.1f);
            for (int i = 0; i < 3; i++)
            {
                var arm = new GameObject("BladeArm").transform;
                arm.SetParent(rotorRoot, false);
                arm.localRotation = Quaternion.Euler(0f, 0f, i * 120f);
                F.Box(arm, "Blade", new Vector3(0f, .22f, 0f), new Vector3(.19f, .38f, .025f), blade);
            }
            F.Cyl(rotorRoot, "Hub", Vector3.zero, new Vector3(.13f, .035f, .13f), metal)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI * 2f / 16f;
                float x = Mathf.Sin(angle) * .43f;
                float y = 1.1f + Mathf.Cos(angle) * .43f;
                foreach (float depth in new[] { -.32f, .04f })
                {
                    var guard = F.Box(root.transform, "SafetyCageRim", new Vector3(x, y, depth),
                        new Vector3(.18f, .028f, .028f), body);
                    guard.transform.localRotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);
                }
                if (i % 4 == 0)
                    F.Box(root.transform, "CageBrace", new Vector3(x, y, -.14f),
                        new Vector3(.035f, .035f, .38f), body);
            }
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 1.1f, -.3f), C("9CE7E3"), .65f, 2f);
            rotor = rotorRoot;
            return root;
        }

        private static EnergyAppliance CreateBedroomAC(Transform parent, Vector3 pos)
        {
            var go = new GameObject("BedroomAirConditioner");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var trigger = go.AddComponent<SphereCollider>();
            trigger.radius = 2f;
            trigger.isTrigger = true;
            var shell = F.GetMaterial("BedroomACShell", C("F2F0E9"), .08f, .55f);
            var ventOn = F.GetMaterial("BedroomACVentOn", C("82DBE4"), .05f, .5f, C("59CBDC") * .9f);
            var ventOff = F.GetMaterial("BedroomACVentOff", C("798B8C"), .05f, .3f);
            var on = BuildBedroomAC(go.transform, "OnVisual", shell, ventOn, true);
            var off = BuildBedroomAC(go.transform, "OffVisual", shell, ventOff, false);
            off.SetActive(false);
            return WireAppliance(go, "Air Conditioner", 60, on, off, Vector3.down * .4f);
        }

        private static GameObject BuildBedroomAC(Transform parent, string name, Material shell, Material vent, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "Housing", Vector3.zero, new Vector3(1.55f, .46f, .34f), shell);
            F.Box(root.transform, "AirOutlet", new Vector3(0f, -.16f, -.19f), new Vector3(1.35f, .09f, .035f), vent);
            F.Box(root.transform, "PowerIndicator", new Vector3(.58f, .09f, -.19f),
                new Vector3(.055f, .055f, .012f), vent);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, -.26f, -.38f), C("A8EDF0"), 1.4f, 3f);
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
            var screenOnMat = F.GetMaterial("PhoneScreenOn", C("527F79"), .1f, .8f, C("6BAE9D") * .55f);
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
            if (isOn) F.Box(root.transform, "ChargingIndicator", new Vector3(0f, .27f, -.04f),
                new Vector3(.065f, .10f, .012f), F.GetMaterial("BedroomChargingIndicator", C("C2DEC5"), 0f, .4f, C("A8DBB3") * .7f));
            return root;
        }

        private static EnergyAppliance CreateAquariumPump(Transform parent, Vector3 pos)
        {
            var go = new GameObject("AquariumPump");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var trigger = go.AddComponent<SphereCollider>();
            trigger.radius = 1.85f;
            trigger.isTrigger = true;

            var on = BuildAquarium(go.transform, "OnVisual", true);
            var off = BuildAquarium(go.transform, "OffVisual", false);
            off.SetActive(false);
            return WireAppliance(go, "Aquarium Pump", 8, on, off, new Vector3(0f, 1f, 0f));
        }

        private static GameObject BuildAquarium(Transform parent, string name, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var frame = F.GetMaterial("BedroomTankFrame", C("32464A"), .35f, .6f);
            var water = F.GetMaterial("BedroomTankWater", C("559CAB"), .1f, .7f, C("39758A") * .25f);
            var gold = F.GetMaterial("BedroomFish", C("E6A15E"), .05f, .45f);
            var pump = F.GetMaterial("BedroomPumpCase", C("263A40"), .15f, .5f);
            var indicator = F.GetMaterial(isOn ? "BedroomPumpOn" : "BedroomPumpOff",
                isOn ? C("9EE8C4") : C("455957"), 0f, .4f,
                isOn ? C("76DBB0") * 1.5f : Color.black);

            F.Box(root.transform, "TankBase", new Vector3(0f, .055f, 0f), new Vector3(1.1f, .11f, .57f), frame);
            F.Box(root.transform, "Water", new Vector3(0f, .18f, 0f), new Vector3(1.02f, .12f, .50f), water);
            foreach (float x in new[] { -.53f, .53f })
                F.Box(root.transform, "TankSide", new Vector3(x, .35f, 0f), new Vector3(.045f, .58f, .57f), frame);
            foreach (float z in new[] { -.27f, .27f })
                F.Box(root.transform, "TankRim", new Vector3(0f, .65f, z), new Vector3(1.1f, .055f, .045f), frame);
            F.Box(root.transform, "TankBack", new Vector3(0f, .38f, .28f), new Vector3(1.02f, .52f, .025f), water);
            foreach (float x in new[] { -.26f, .02f })
                F.Sphere(root.transform, "Fish", new Vector3(x, .37f, -.12f), new Vector3(.15f, .085f, .06f), gold);
            F.Box(root.transform, "FilterPump", new Vector3(.41f, .38f, .18f), new Vector3(.14f, .4f, .14f), pump);
            F.Box(root.transform, "PumpIndicator", new Vector3(.41f, .55f, .10f),
                new Vector3(.065f, .04f, .012f), indicator);
            if (isOn)
            {
                foreach (float y in new[] { .27f, .39f, .52f })
                    F.Sphere(root.transform, "AirBubble", new Vector3(.33f, y, -.10f),
                        new Vector3(.06f, .06f, .06f),
                        F.GetMaterial("BedroomAirBubble", C("BCE6E5"), 0f, .7f, C("78C5D0") * .25f));
                F.AddPointLight(root.transform, new Vector3(0f, .45f, -.25f), C("8BCDDD"), .7f, 2.5f);
            }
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
