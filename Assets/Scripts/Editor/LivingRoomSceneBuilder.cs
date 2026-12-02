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
    public static class LivingRoomSceneBuilder
    {
        public static void BuildRelease()
        {
            Build();
            CommandLineBuild.BuildWindows();
        }
        private static readonly Color Navy = C("102F3B");
        private static readonly Color Green = C("147D54");
        private static readonly Color Muted = C("526D72");

        private static TMP_FontAsset font;
        private static Sprite rounded, circle, bolt;
        private static Texture2D floorTex;

        private static MenuNavigation navigation;
        private static LivingRoomLevel level;

        [MenuItem("Save Energy EG/Create Living Room Gameplay")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before building the scene.");
            if (scene.path != "Assets/Scenes/Level1_LivingRoom.unity")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Level1_LivingRoom.unity");
            }

            F.ClearCache();
            LoadAssets();
            SetupCamera();
            SetupCanvas();
            SetupWorld();

            PolishGameplayHud.ApplyToCurrentScene(scene, "Level1_LivingRoom");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[Save Energy EG 3D] Living Room 3D diorama scene built and saved successfully!");
        }

        private static void LoadAssets()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/RoundedPanel.png");
            circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Circle.png");
            bolt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Lightning.png");
            floorTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Floor_Tile.png");
        }

        private static void SetupCamera()
        {
            F.SetupCamera(
                position: new Vector3(0f, 13.2f, -14.0f),
                lookAt: new Vector3(0f, 0.25f, -0.55f),
                fov: 40f,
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

            var existingGameplay = canvasObj.transform.Find("LivingRoomGameplay");
            if (existingGameplay != null)
            {
                Undo.DestroyObjectImmediate(existingGameplay.gameObject);
            }

            var root = R(canvasObj.transform, "LivingRoomGameplay", 0, 0, 1600, 900);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Create Living Room Gameplay UI");

            level = root.gameObject.AddComponent<LivingRoomLevel>();

            var hud = R(root, "TopHUD", 0, 390, 1520, 95);
            hud.anchorMin = new Vector2(0.5f, 1f);
            hud.anchorMax = new Vector2(0.5f, 1f);
            hud.pivot = new Vector2(0.5f, 1f);
            hud.anchoredPosition = new Vector2(0, -15);

            T(hud, "Brand", "SAVE ENERGY / EG", -560, 20, 340, 30, 20, Green, true);
            T(hud, "Title", "Living Room", -560, -15, 340, 36, 30, Navy, true);

            var hintCard = P(hud, "ControlsHint", -220, 2, 280, 56, Color.white);
            T(hintCard, "MoveHint", "WASD / Arrows to Move", 0, 10, 270, 20, 14, Muted, true, TextAlignmentOptions.Center);
            T(hintCard, "InteractHint", "E to Interact with Appliances", 0, -10, 270, 20, 14, Navy, true, TextAlignmentOptions.Center);

            Stat(hud, "Score", "SCORE", "scoreText", 0);
            Stat(hud, "Time", "TIME LEFT", "timerText", 175);
            Stat(hud, "Saved", "ENERGY SAVED", "savedText", 350);
            Stat(hud, "Consumption", "CONSUMPTION", "consumptionText", 525);

            var backBtn = B(hud, "BackToLevels", "< Levels", 700, 2, 110, 48, Color.white, Navy);
            Link(backBtn, "LevelSelection");

            Results(root, true);
            Results(root, false);
        }

        private static void SetupWorld()
        {
            foreach (var oldName in new[] { "LivingRoom2D", "LivingRoom3D" })
            {
                var oldWorld = GameObject.Find(oldName);
                if (oldWorld != null) Undo.DestroyObjectImmediate(oldWorld);
            }

            var world = new GameObject("LivingRoom3D");
            Undo.RegisterCreatedObjectUndo(world, "Create LivingRoom3D");
            world.transform.position = Vector3.zero;

            F.SetupLighting(world.transform, new Color(1f, 0.96f, 0.88f), 1.15f, new Color(0.32f, 0.37f, 0.40f));

            // 1. Give the player more walking space around the furniture and wall controls.
            var floorMat = F.GetMaterial("LivingFloor", new Color(0.92f, 0.88f, 0.82f), 0f, 0.25f, null, floorTex, new Vector2(11f, 6.5f));
            var floorRoot = new GameObject("Floor");
            floorRoot.transform.SetParent(world.transform, false);
            F.CreateFloor(floorRoot.transform, "RoomFloor", new Vector3(0f, 0f, -0.55f), 17.2f, 10.5f, floorMat);
            var oakFloor = F.GetMaterial("LoungeOakFloor", C("B69270"), 0f, .3f);
            var paleFloor = F.GetMaterial("LoungePaleFloor", C("C2A17F"), 0f, .3f);
            for (int row = 0; row < 17; row++)
                for (int col = 0; col < 5; col++)
                    F.Box(floorRoot.transform, "OakBoard", new Vector3(-6.8f + col * 3.4f, .004f, -5.2f + row * .58f),
                        new Vector3(3.37f, .008f, .565f), (row + col) % 3 == 0 ? paleFloor : oakFloor);

            // 2. Cutaway 3D Diorama Walls
            var wallMat = F.GetMaterial("LivingWall", C("E8E2D5"), 0f, 0.15f);
            var trimMat = F.GetMaterial("WallTrim", C("102F3B"), 0.05f, 0.35f);
            var wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(world.transform, false);

            F.CreateWall(wallsRoot.transform, "Wall_North", new Vector3(0f, 0f, 4.2f), 17.2f, 0.8f, 2.75f, 2.8f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_South", new Vector3(0f, 0f, -5.3f), 17.2f, 0.8f, 0.42f, 2.8f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_West", new Vector3(-8.2f, 0f, -0.55f), 0.8f, 10.5f, 2.75f, 2.8f, wallMat, trimMat);
            F.CreateWall(wallsRoot.transform, "Wall_East", new Vector3(8.2f, 0f, -0.55f), 0.8f, 10.5f, 2.75f, 2.8f, wallMat, trimMat);

            // Wall art accent on North wall
            var frameMat = F.GetMaterial("ArtFrame", C("69452C"), 0.05f, 0.4f);
            var artMat = F.GetMaterial("ArtCanvas", C("4D8B76"), 0f, 0.2f);
            F.Box(wallsRoot.transform, "WallArtFrame", new Vector3(-4.2f, 1.65f, 3.77f), new Vector3(1.5f, 0.95f, 0.06f), frameMat);
            F.Box(wallsRoot.transform, "WallArtCanvas", new Vector3(-4.2f, 1.65f, 3.74f), new Vector3(1.32f, 0.78f, 0.04f), artMat);
            var artSun = F.GetMaterial("ArtSun", C("F6C779"), 0f, 0.2f);
            var artHorizon = F.GetMaterial("ArtHorizon", C("D9C5A0"), 0f, 0.2f);
            F.Box(wallsRoot.transform, "ArtSun", new Vector3(-4.53f, 1.82f, 3.71f), new Vector3(0.18f, 0.18f, 0.02f), artSun);
            F.Box(wallsRoot.transform, "ArtHorizon", new Vector3(-4.2f, 1.48f, 3.70f), new Vector3(1.02f, 0.07f, 0.02f), artHorizon);
            F.Box(wallsRoot.transform, "ArtHill", new Vector3(-3.93f, 1.57f, 3.70f), new Vector3(0.40f, 0.14f, 0.02f), artHorizon);

            // 3. 3D Furniture
            var furnRoot = new GameObject("Furniture");
            furnRoot.transform.SetParent(world.transform, false);

            F.CreateRug(furnRoot.transform, "Rug", new Vector3(0f, 0f, -0.7f), 5.8f, 3.8f, C("617E78"), C("DED5BF"));
            F.CreateSofa(furnRoot.transform, "Sofa", new Vector3(0f, 0f, -1.6f));
            F.CreateCoffeeTable(furnRoot.transform, "CoffeeTable", new Vector3(0f, 0f, 0.2f));
            F.CreatePlant(furnRoot.transform, "PlantLeft", new Vector3(-2.3f, 0f, -0.35f), 1.0f);
            F.CreatePlant(furnRoot.transform, "PlantCorner", new Vector3(6.8f, 0f, -4.1f), 1.05f);
            F.CreateCabinetStand(furnRoot.transform, "TVStand", new Vector3(0f, 0f, 3.05f), new Vector3(1.75f, 0.56f, 0.65f), C("5C3E2A"), C("8A5D3B"));
            BuildLoungeDetails(furnRoot.transform);
            foreach (var item in new[] { "WallArtFrame", "WallArtCanvas", "ArtSun", "ArtHorizon", "ArtHill" })
            {
                var oldArt = wallsRoot.transform.Find(item);
                if (oldArt != null) UnityEngine.Object.DestroyImmediate(oldArt.gameObject);
            }

            // 4. 3D Appliances
            var appRoot = new GameObject("Appliances");
            appRoot.transform.SetParent(world.transform, false);

            var appliances = new EnergyAppliance[4];
            appliances[0] = CreateTVAppliance(appRoot.transform, new Vector3(0f, 0.56f, 3.05f));
            appliances[1] = CreateLampAppliance(appRoot.transform, new Vector3(2.3f, 2.3f, 3.72f));
            appliances[2] = CreateFanAppliance(appRoot.transform, new Vector3(5.7f, 0f, -2.1f));
            appliances[3] = CreateACAppliance(appRoot.transform, new Vector3(5.2f, 2.0f, 3.68f));

            var serializedLevel = new SerializedObject(level);
            var arrayProp = serializedLevel.FindProperty("appliances");
            arrayProp.arraySize = appliances.Length;
            for (int i = 0; i < appliances.Length; i++)
            {
                arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = appliances[i];
            }

            // 5. 3D Player Character
            var playerController = F.Create3DPlayer(world.transform, new Vector3(-2.0f, 0f, -1.8f));
            serializedLevel.FindProperty("player").objectReferenceValue = playerController;
            serializedLevel.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildLoungeDetails(Transform parent)
        {
            var oak = F.GetMaterial("LoungeOak", C("926E51"), .04f, .35f);
            var cream = F.GetMaterial("LoungeCream", C("EEE7D8"), 0f, .25f);
            var sage = F.GetMaterial("LoungeSage", C("78978A"), 0f, .25f);
            var dark = F.GetMaterial("LoungeCharcoal", C("344C50"), .1f, .3f);
            // A continuous media wall gives the television a natural focal point.
            F.Box(parent, "MediaBackdrop", new Vector3(0f, 1.35f, 3.76f), new Vector3(3.5f, 2.5f, .06f), sage);
            for (int i = 0; i < 11; i++)
                F.Box(parent, "MediaSlat", new Vector3(-1.5f + i * .3f, 1.35f, 3.71f), new Vector3(.045f, 2.45f, .025f), oak);
            foreach (float x in new[] { -1.65f, 1.65f })
                F.CreateCabinetStand(parent, "MediaSideCabinet", new Vector3(x, 0f, 3.05f), new Vector3(1.4f, .56f, .65f), C("926E51"), C("B99A79"));

            // Window, curtains, and a reading corner on the left.
            F.Box(parent, "WindowFrame", new Vector3(-5.3f, 1.65f, 3.73f), new Vector3(2.55f, 1.65f, .13f), cream);
            F.Box(parent, "WindowGlass", new Vector3(-5.3f, 1.65f, 3.65f), new Vector3(2.3f, 1.4f, .03f),
                F.GetMaterial("LoungeWindow", C("A3C7CA"), .1f, .65f));
            F.Box(parent, "WindowMullion", new Vector3(-5.3f, 1.65f, 3.62f), new Vector3(.05f, 1.43f, .035f), cream);
            foreach (float x in new[] { -6.65f, -3.95f })
                F.Box(parent, "Curtain", new Vector3(x, 1.5f, 3.58f), new Vector3(.4f, 2.05f, .12f), sage);
            F.Box(parent, "WindowSill", new Vector3(-5.3f, .8f, 3.5f), new Vector3(2.8f, .09f, .45f), oak);
            var chair = F.CreateSofa(parent, "ReadingSeat", new Vector3(-5.5f, 0f, .5f));
            chair.transform.localScale = new Vector3(.56f, 1f, .85f);
            chair.transform.rotation = Quaternion.Euler(0f, 55f, 0f);
            F.CreateCabinetStand(parent, "ReadingTable", new Vector3(-4f, 0f, .8f), new Vector3(.65f, .55f, .65f), C("926E51"), C("B99A79"));
            F.CreatePlant(parent, "WindowPlant", new Vector3(-7.1f, 0f, 2.55f), .95f);

            // Books and a low storage unit make the far corner feel occupied.
            F.CreateCabinetStand(parent, "Bookcase", new Vector3(-7.05f, 0f, -2.6f), new Vector3(1.1f, 1.5f, .55f), C("926E51"), C("B99A79"));
            foreach (float y in new[] { .5f, 1f, 1.45f })
            {
                F.Box(parent, "Shelf", new Vector3(-7.05f, y, -2.91f), new Vector3(1.08f, .06f, .08f), cream);
                for (int i = 0; i < 4; i++)
                    F.Box(parent, "Book", new Vector3(-7.4f + i * .22f, y - .18f, -2.93f),
                        new Vector3(.15f, .28f, .05f), i % 2 == 0 ? sage : cream);
            }
            F.CreateCabinetStand(parent, "EntryConsole", new Vector3(3.5f, 0f, -3.85f), new Vector3(1.8f, .65f, .55f), C("926E51"), C("B99A79"));
            F.Box(parent, "EntryTray", new Vector3(3.5f, .68f, -3.85f), new Vector3(.5f, .04f, .3f), dark);
            // Television power lead stays plugged in when its own button is off.
            F.Box(parent, "TVSocket", new Vector3(.7f, .72f, 3.77f), new Vector3(.23f, .27f, .055f), cream);
            var lead = F.Box(parent, "TVPowerLead", new Vector3(.7f, .65f, 3.45f), new Vector3(.025f, .025f, .65f), dark);
        }

        private static EnergyAppliance CreateTVAppliance(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Television");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.45f, 0f);
            box.size = new Vector3(1.45f, 0.9f, 0.4f);

            var trig = go.AddComponent<SphereCollider>();
            trig.radius = 1.85f;
            trig.isTrigger = true;

            var bezelMat = F.GetMaterial("TVBezel", C("172126"), 0.3f, 0.6f);
            var screenOnMat = F.GetMaterial("TVScreenOn", C("4CC9F0"), 0.1f, 0.85f, C("3AAED8") * 1.4f);
            var screenOffMat = F.GetMaterial("TVScreenOff", C("0C1214"), 0.1f, 0.8f);
            var ledOnMat = F.GetMaterial("LedGreen", C("4ADE80"), 0f, 0.5f, C("4ADE80") * 1.5f);
            var ledOffMat = F.GetMaterial("LedRed", C("EF4444"), 0f, 0.5f);

            var onVis = BuildTVMesh(go.transform, "OnVisual", bezelMat, screenOnMat, ledOnMat, true);
            var offVis = BuildTVMesh(go.transform, "OffVisual", bezelMat, screenOffMat, ledOffMat, false);
            offVis.SetActive(false);

            var prompt = F.CreateWorldPrompt(go.transform, new Vector3(0f, 1.35f, 0f), font);
            var feedback = F.CreateWorldFeedback(go.transform, new Vector3(0f, 1.85f, 0f), font);

            var comp = go.AddComponent<EnergyAppliance>();
            F.SetField(comp, "applianceName", "Television");
            F.SetField(comp, "energyUnits", 20);
            F.SetField(comp, "onVisual", onVis);
            F.SetField(comp, "offVisual", offVis);
            F.SetField(comp, "promptRoot", prompt.root);
            F.SetField(comp, "promptText", prompt.label);
            F.SetField(comp, "feedbackRoot", feedback.root);
            F.SetField(comp, "feedbackText", feedback.label);
            return comp;
        }

        private static GameObject BuildTVMesh(Transform parent, string name, Material bezel, Material screen, Material led, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "StandFoot", new Vector3(0f, 0.03f, 0f), new Vector3(0.55f, 0.06f, 0.30f), bezel);
            F.Box(root.transform, "Neck", new Vector3(0f, 0.14f, 0.02f), new Vector3(0.14f, 0.18f, 0.10f), bezel);
            F.Box(root.transform, "Frame", new Vector3(0f, 0.54f, 0f), new Vector3(1.42f, 0.78f, 0.09f), bezel);
            F.Box(root.transform, "Screen", new Vector3(0f, 0.54f, -0.046f), new Vector3(1.30f, 0.66f, 0.02f), screen);
            F.Box(root.transform, "PowerLed", new Vector3(0.55f, 0.18f, -0.05f), new Vector3(0.06f, 0.03f, 0.02f), led);
            if (isOn)
            {
                var sky = F.GetMaterial("TVLandscapeSky", C("4A9FB6"), 0f, 0.3f, C("4A9FB6") * 0.2f);
                var ground = F.GetMaterial("TVLandscapeGround", C("3C828B"), 0f, 0.2f);
                var sun = F.GetMaterial("TVLandscapeSun", C("F6C779"), 0f, 0.2f);
                F.Box(root.transform, "Sky", new Vector3(0f, 0.66f, -0.062f), new Vector3(1.26f, 0.39f, 0.015f), sky);
                F.Box(root.transform, "Ground", new Vector3(0f, 0.35f, -0.063f), new Vector3(1.26f, 0.23f, 0.015f), ground);
                F.Box(root.transform, "Sun", new Vector3(0.36f, 0.70f, -0.075f), new Vector3(0.13f, 0.13f, 0.012f), sun);
                F.AddPointLight(root.transform, new Vector3(0f, 0.54f, -0.5f), C("66D9FF"), 1.25f, 3.5f);
            }
            return root;
        }

        private static GameObject CreateStateRoot(Transform parent, string name, Vector3 devicePosition, out Transform deviceAnchor)
        {
            var state = new GameObject(name);
            state.transform.SetParent(parent, false);
            var anchor = new GameObject("DeviceAnchor");
            anchor.transform.SetParent(state.transform, false);
            anchor.transform.position = devicePosition;
            deviceAnchor = anchor.transform;
            return state;
        }

        private static void CreateWallPlate(Transform parent, string name)
        {
            var plate = F.GetMaterial("ControlPlate", C("EEE9DE"), 0.05f, 0.35f);
            var inset = F.GetMaterial("ControlInset", C("35494D"), 0.1f, 0.3f);
            F.Box(parent, name, Vector3.zero, new Vector3(0.30f, 0.42f, 0.07f), plate);
            F.Box(parent, "SwitchInset", new Vector3(0f, 0f, -0.042f), new Vector3(0.17f, 0.26f, 0.015f), inset);
        }

        private static void CreateSwitchRocker(Transform state, bool on)
        {
            var rocker = F.GetMaterial(on ? "RockerOn" : "RockerOff", on ? C("B9E472") : C("82979A"), 0.1f, 0.35f);
            F.Box(state, "WallRocker", new Vector3(0f, on ? 0.045f : -0.045f, -0.065f),
                new Vector3(0.13f, 0.14f, 0.055f), rocker);
        }

        private static EnergyAppliance CreateLampAppliance(Transform parent, Vector3 pos)
        {
            var go = new GameObject("CeilingLight");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(2.9f, 1.2f, 3.77f);

            var trig = go.AddComponent<SphereCollider>();
            trig.center = new Vector3(0f, -0.5f, -0.2f);
            trig.radius = 1.6f;
            trig.isTrigger = true;

            var cordMat = F.GetMaterial("MetalDark", C("1B2A30"), 0.6f, 0.5f);
            var shadeMat = F.GetMaterial("LampShade", C("F6F3E9"), 0.05f, 0.45f);
            var bulbOnMat = F.GetMaterial("LoungeLightOn", C("FFE5BD"), 0f, .5f, C("FFDDA5") * .65f);
            var bulbOffMat = F.GetMaterial("BulbOff", C("5B676D"), 0f, 0.3f);

            CreateWallPlate(go.transform, "LightSwitchPlate");
            var onVis = CreateStateRoot(go.transform, "OnVisual", pos, out var onAnchor);
            var offVis = CreateStateRoot(go.transform, "OffVisual", pos, out var offAnchor);
            BuildCeilingLamp(onAnchor, "CeilingFixture", cordMat, shadeMat, bulbOnMat, true);
            BuildCeilingLamp(offAnchor, "CeilingFixture", cordMat, shadeMat, bulbOffMat, false);
            CreateSwitchRocker(onVis.transform, true);
            CreateSwitchRocker(offVis.transform, false);
            offVis.SetActive(false);

            var prompt = F.CreateWorldPrompt(go.transform, new Vector3(0f, 0.55f, -0.2f), font);
            var feedback = F.CreateWorldFeedback(go.transform, new Vector3(0f, 1.05f, -0.2f), font);

            var comp = go.AddComponent<EnergyAppliance>();
            F.SetField(comp, "applianceName", "Ceiling Light");
            F.SetField(comp, "energyUnits", 10);
            F.SetField(comp, "onVisual", onVis);
            F.SetField(comp, "offVisual", offVis);
            F.SetField(comp, "promptRoot", prompt.root);
            F.SetField(comp, "promptText", prompt.label);
            F.SetField(comp, "feedbackRoot", feedback.root);
            F.SetField(comp, "feedbackText", feedback.label);
            return comp;
        }

        private static GameObject BuildCeilingLamp(Transform parent, string name, Material cord, Material shade, Material bulb, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "WallMount", Vector3.zero, new Vector3(.7f, .35f, .14f), shade);
            F.Box(root.transform, "Diffuser", new Vector3(0f, -.02f, -.09f), new Vector3(.58f, .23f, .055f), bulb);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, -.15f, -.35f), C("FFF0B3"), 1.5f, 6f);
            return root;
        }

        private static EnergyAppliance CreateFanAppliance(Transform parent, Vector3 pos)
        {
            var go = new GameObject("ElectricFan");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(7.73f, 0.65f, pos.z);

            var bodyCollider = new GameObject("FanBodyCollider");
            bodyCollider.transform.SetParent(go.transform, false);
            bodyCollider.transform.position = pos;
            var col = bodyCollider.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.radius = 0.38f;
            col.height = 1.3f;

            var trig = go.AddComponent<SphereCollider>();
            trig.center = new Vector3(-0.3f, -0.2f, 0f);
            trig.radius = 1.45f;
            trig.isTrigger = true;

            var bodyMat = F.GetMaterial("FanBody", C("DCE7EA"), 0.25f, 0.6f);
            var darkMat = F.GetMaterial("MetalDark", C("1B2A30"), 0.6f, 0.5f);
            var bladeOnMat = F.GetMaterial("FanBladeOn", C("38BDF8"), 0.1f, 0.6f, C("0EA5E9") * 0.4f);
            var bladeOffMat = F.GetMaterial("FanBladeOff", C("94A3B8"), 0.1f, 0.4f);

            F.Box(go.transform, "SocketPlate", Vector3.zero, new Vector3(0.08f, 0.32f, 0.32f), bodyMat);
            F.Box(go.transform, "SocketOpening", new Vector3(-0.046f, 0f, 0f), new Vector3(0.015f, 0.18f, 0.18f), darkMat);
            F.Box(go.transform, "CableAlongFloor", new Vector3(-1.02f, -0.55f, 0f), new Vector3(2.04f, 0.035f, 0.035f), darkMat);
            F.Box(go.transform, "CableUpWall", new Vector3(-0.09f, -0.28f, 0f), new Vector3(0.035f, 0.55f, 0.035f), darkMat);

            var onVis = CreateStateRoot(go.transform, "OnVisual", pos, out var onAnchor);
            var offVis = CreateStateRoot(go.transform, "OffVisual", pos, out var offAnchor);
            BuildFanMesh(onAnchor, "Fan", bodyMat, darkMat, bladeOnMat, true, out var rotatingRotor);
            BuildFanMesh(offAnchor, "Fan", bodyMat, darkMat, bladeOffMat, false, out _);
            F.Box(onVis.transform, "PlugInserted", new Vector3(-0.13f, 0f, 0f), new Vector3(0.20f, 0.15f, 0.15f), darkMat);
            F.Box(offVis.transform, "PlugPulled", new Vector3(-0.32f, -0.18f, 0f), new Vector3(0.20f, 0.15f, 0.15f), darkMat);
            offVis.SetActive(false);

            var prompt = F.CreateWorldPrompt(go.transform, new Vector3(-0.2f, 0.85f, 0f), font);
            var feedback = F.CreateWorldFeedback(go.transform, new Vector3(-0.2f, 1.35f, 0f), font);

            var comp = go.AddComponent<EnergyAppliance>();
            F.SetField(comp, "applianceName", "Electric Fan");
            F.SetField(comp, "energyUnits", 15);
            F.SetField(comp, "onVisual", onVis);
            F.SetField(comp, "offVisual", offVis);
            F.SetField(comp, "rotatingPart", rotatingRotor);
            F.SetField(comp, "rotationAxis", Vector3.forward);
            F.SetField(comp, "rotationSpeed", 540f);
            F.SetField(comp, "promptRoot", prompt.root);
            F.SetField(comp, "promptText", prompt.label);
            F.SetField(comp, "feedbackRoot", feedback.root);
            F.SetField(comp, "feedbackText", feedback.label);
            return comp;
        }

        private static GameObject BuildFanMesh(Transform parent, string name, Material body, Material dark, Material blade, bool isOn, out Transform rotor)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Cyl(root.transform, "Base", new Vector3(0f, 0.04f, 0f), new Vector3(0.58f, 0.04f, 0.58f), body);
            F.Cyl(root.transform, "Pole", new Vector3(0f, 0.55f, 0f), new Vector3(0.08f, 0.52f, 0.08f), dark);
            F.Box(root.transform, "Motor", new Vector3(0f, 1.08f, 0.06f), new Vector3(0.24f, 0.24f, 0.30f), body);

            var rotorObj = new GameObject("Blades");
            rotorObj.transform.SetParent(root.transform, false);
            rotorObj.transform.localPosition = new Vector3(0f, 1.08f, -0.14f);
            F.Cyl(rotorObj.transform, "Hub", Vector3.zero, new Vector3(0.14f, 0.05f, 0.14f), dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 3; i++)
            {
                var bladeArm = new GameObject("BladeArm" + i).transform;
                bladeArm.SetParent(rotorObj.transform, false);
                bladeArm.localRotation = Quaternion.Euler(0f, 0f, i * 120f);
                var bladePart = F.Box(bladeArm, "Blade", new Vector3(0f, 0.20f, 0f), new Vector3(0.18f, 0.35f, 0.03f), blade);
                bladePart.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            }
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI * 2f / 16f;
                var rim = F.Box(root.transform, "SafetyGuard" + i,
                    new Vector3(Mathf.Cos(angle) * 0.43f, 1.08f + Mathf.Sin(angle) * 0.43f, -0.24f),
                    new Vector3(0.18f, 0.025f, 0.025f), body);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f);
            }
            rotor = rotorObj.transform;

            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, 1.08f, -0.25f), C("7DD3FC"), 1.5f, 3.8f);
            return root;
        }

        private static EnergyAppliance CreateACAppliance(Transform parent, Vector3 pos)
        {
            var go = new GameObject("AirConditioner");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, 1.2f, 3.77f);

            var trig = go.AddComponent<SphereCollider>();
            trig.center = new Vector3(0f, -0.5f, -0.2f);
            trig.radius = 1.6f;
            trig.isTrigger = true;

            var unitMat = F.GetMaterial("ACBody", C("F1F5F9"), 0.1f, 0.6f);
            var ventOnMat = F.GetMaterial("ACVentOn", C("67E8F9"), 0.1f, 0.7f, C("22D3EE") * 1.4f);
            var ventOffMat = F.GetMaterial("ACVentOff", C("475569"), 0.1f, 0.3f);

            CreateWallPlate(go.transform, "ACSwitchPlate");
            var onVis = CreateStateRoot(go.transform, "OnVisual", pos, out var onAnchor);
            var offVis = CreateStateRoot(go.transform, "OffVisual", pos, out var offAnchor);
            BuildACMesh(onAnchor, "ACUnit", unitMat, ventOnMat, true);
            BuildACMesh(offAnchor, "ACUnit", unitMat, ventOffMat, false);
            CreateSwitchRocker(onVis.transform, true);
            CreateSwitchRocker(offVis.transform, false);
            offVis.SetActive(false);

            var prompt = F.CreateWorldPrompt(go.transform, new Vector3(0f, 0.55f, -0.2f), font);
            var feedback = F.CreateWorldFeedback(go.transform, new Vector3(0f, 1.05f, -0.2f), font);

            var comp = go.AddComponent<EnergyAppliance>();
            F.SetField(comp, "applianceName", "Air Conditioner");
            F.SetField(comp, "energyUnits", 55);
            F.SetField(comp, "onVisual", onVis);
            F.SetField(comp, "offVisual", offVis);
            F.SetField(comp, "promptRoot", prompt.root);
            F.SetField(comp, "promptText", prompt.label);
            F.SetField(comp, "feedbackRoot", feedback.root);
            F.SetField(comp, "feedbackText", feedback.label);
            return comp;
        }

        private static GameObject BuildACMesh(Transform parent, string name, Material body, Material vent, bool isOn)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            F.Box(root.transform, "Housing", Vector3.zero, new Vector3(1.65f, 0.46f, 0.36f), body);
            F.Box(root.transform, "Vent", new Vector3(0f, -0.14f, -0.18f), new Vector3(1.42f, 0.11f, 0.04f), vent);
            F.Box(root.transform, "StatusLed", new Vector3(0.65f, 0.08f, -0.19f), new Vector3(0.08f, 0.05f, 0.02f), vent);
            if (isOn) F.AddPointLight(root.transform, new Vector3(0f, -0.3f, -0.5f), C("A5F3FC"), 2.4f, 5.5f);
            return root;
        }

        private static void Results(RectTransform root, bool won)
        {
            var overlay = P(root, won ? "VictoryPanel" : "GameOverPanel", 0, 0, 1600, 900, new Color(.03f, .12f, .16f, .88f), false);
            overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one; overlay.sizeDelta = Vector2.zero;
            overlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var panel = P(overlay, "ResultCard", 0, 0, 850, 610, C("F5F8F2"));
            T(panel, "Eyebrow", won ? "ALL FOUR APPLIANCES OFF" : "TIME'S UP", 0, 240, 740, 40, 20, Green, true, TextAlignmentOptions.Center);
            T(panel, "Title", won ? "Victory!" : "Game Over", 0, 163, 740, 90, 64, Navy, true, TextAlignmentOptions.Center);
            T(panel, "Message", won ? "Congratulations! You made every switch count." : "Every small action helps. Give it another try!", 0, 85, 760, 55, 25, Muted, false, TextAlignmentOptions.Center);
            var summary = T(panel, "FinalResults", "", 0, -10, 760, 110, 29, Navy, true, TextAlignmentOptions.Center);
            Set(level, won ? "victorySummary" : "gameOverSummary", summary);

            UnityEngine.UI.Button first;
            if (won)
            {
                first = B(panel, "NextLevel", "Next Level  >", 0, -125, 610, 65, Green, Color.white);
                Link(first, "Level2_Kitchen");
                Link(B(panel, "VictoryRetry", "Retry", -158, -205, 294, 60, C("E0F3E7"), Navy), "Level1_LivingRoom");
                Link(B(panel, "VictoryMainMenu", "Main Menu", 158, -205, 294, 60, C("E0F3E7"), Navy), "MainMenu");
            }
            else
            {
                first = B(panel, "GameOverRetry", "Try Again", 0, -125, 610, 65, Green, Color.white);
                Link(first, "Level1_LivingRoom");
                Link(B(panel, "GameOverMainMenu", "Main Menu", 0, -205, 610, 60, C("E0F3E7"), Navy), "MainMenu");
            }
            T(panel, "SimulationNote", "Energy values are simulated for learning.", 0, -267, 750, 30, 18, Muted, false, TextAlignmentOptions.Center);
            Set(level, won ? "victoryPanel" : "gameOverPanel", overlay.gameObject);
            Set(level, won ? "victoryFirstButton" : "gameOverFirstButton", first.gameObject);
            overlay.gameObject.SetActive(false);
        }

        private static void Stat(Transform parent, string name, string title, string field, float x)
        {
            var card = P(parent, name + "Card", x, 2, 160, 56, Color.white);
            T(card, "Heading", title, 0, 13, 150, 16, 11, Muted, true, TextAlignmentOptions.Center);
            var value = T(card, "Value", name == "Time" ? "45s" : (name == "Consumption" ? "100" : "0"), 0, -9, 150, 30, 20, Navy, true, TextAlignmentOptions.Center);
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
