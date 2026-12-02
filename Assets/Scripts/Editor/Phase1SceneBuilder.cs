using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using SaveEnergyEG;

namespace SaveEnergyEG.Editor
{
    // An explicit authoring tool: never runs on import or when entering Play Mode.
    public static class Phase1SceneBuilder
    {
        // Art direction: a warm, playful apartment inside a deep night-green shell.
        private static readonly Color Navy = Hex("10272C");
        private static readonly Color Green = Hex("B9E472");
        private static readonly Color Mint = Hex("D9E8D8");
        private static readonly Color Paper = Hex("F6F3E9");
        private static readonly Color Muted = Hex("A9BDB7");
        private static readonly Color Deep = Hex("0A1D22");
        private static readonly Color PanelDark = Hex("14343A");
        private static readonly Color Gold = Hex("F6C779");
        private static readonly string[] Scenes = { "MainMenu", "LevelSelection", "Level1_LivingRoom", "Level2_Kitchen", "Level3_Bedroom" };
        private static readonly string[] Rooms = { "Living Room", "Kitchen", "Bedroom" };
        private static readonly string[] Difficulties = { "Easy", "Medium", "Hard" };
        private static TMP_FontAsset font;
        private static Sprite rounded;
        private static Sprite circle;
        private static Sprite bolt;
        private static MenuNavigation navigation;
        private static RectTransform content;

        [MenuItem("Save Energy EG/Generate Phase 1 Scenes")]
        public static void Generate()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before generating scenes.");
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Generate Phase 1", "This rebuilds the Phase 1 UI in the five scenes. Save a backup before regenerating scenes you have customized.", "Generate", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareAssets();
            for (int index = 0; index < Scenes.Length; index++)
            {
                string path = "Assets/Scenes/" + Scenes[index] + ".unity";
                // Preserve the existing camera, light, scene GUID and unrelated objects.
                var scene = File.Exists(path) ? EditorSceneManager.OpenScene(path) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var previous = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Save Energy EG UI");
                if (previous != null) UnityEngine.Object.DestroyImmediate(previous);
                if (scene.GetRootGameObjects().All(go => go.GetComponent<Camera>() == null))
                {
                    var camera = new GameObject("Main Camera", typeof(Camera));
                    camera.tag = "MainCamera";
                    camera.GetComponent<Camera>().orthographic = true;
                    camera.transform.position = new Vector3(0, 0, -10);
                }
                CreateCanvas(index == 0);
                if (index == 0) MainMenu();
                else if (index == 1) LevelSelection();
                else RoomPreview(index - 2);
                EditorSceneManager.SaveScene(scene, path);
            }
            EditorBuildSettings.scenes = Scenes.Select(name => new EditorBuildSettingsScene("Assets/Scenes/" + name + ".unity", true)).ToArray();
            AssetDatabase.SaveAssets();
            Validate();
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            Debug.Log("SAVE_ENERGY_PHASE1_GENERATED: Five scenes saved and validated.");
        }

        [MenuItem("Save Energy EG/Refresh Menu And Level Select")]
        public static void RefreshFrontEnd()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before refreshing the front end.");
            EditorSceneManager.SaveOpenScenes();
            PrepareAssets();
            for (int index = 0; index < 2; index++)
            {
                string path = "Assets/Scenes/" + Scenes[index] + ".unity";
                var scene = EditorSceneManager.OpenScene(path);
                var previous = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Save Energy EG UI");
                if (previous != null) UnityEngine.Object.DestroyImmediate(previous);
                CreateCanvas(index == 0);
                if (index == 0) MainMenu(); else LevelSelection();
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            Debug.Log("SAVE_ENERGY_FRONT_END_REFRESHED: Main menu and level select rebuilt.");
        }

        [MenuItem("Save Energy EG/Remove Continue From Main Menu")]
        public static void RemoveContinueFromMainMenu()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            var canvas = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Save Energy EG UI");
            if (canvas == null) throw new InvalidOperationException("Main menu canvas not found.");
            var leftHero = canvas.transform.Find("Content/LeftHero");
            var cinematic = canvas.GetComponentInChildren<CinematicMainMenu>(true);
            if (leftHero == null || cinematic == null) throw new InvalidOperationException("Main menu navigation not found.");

            var serialized = new SerializedObject(cinematic);
            var items = serialized.FindProperty("items");
            bool removed = false;
            for (int i = items.arraySize - 1; i >= 0; i--)
            {
                if (items.GetArrayElementAtIndex(i).FindPropertyRelative("Id").stringValue != "Continue") continue;
                items.DeleteArrayElementAtIndex(i);
                removed = true;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var button = leftHero.Find("Btn_Continue");
            if (button != null)
            {
                UnityEngine.Object.DestroyImmediate(button.gameObject);
                removed = true;
            }
            if (removed)
            {
                string[] remaining = { "Btn_SelectRoom", "Btn_Settings", "Btn_HowToPlay", "Btn_Exit" };
                foreach (string name in remaining)
                {
                    var rect = leftHero.Find(name) as RectTransform;
                    if (rect == null) throw new InvalidOperationException("Missing menu item: " + name);
                    rect.anchoredPosition += new Vector2(0f, 60f);
                }
            }

            var play = leftHero.Find("Btn_Play");
            var menuNavigation = canvas.GetComponent<MenuNavigation>();
            if (play == null || menuNavigation == null) throw new InvalidOperationException("Main menu selection cannot be configured.");
            var navSerialized = new SerializedObject(menuNavigation);
            navSerialized.FindProperty("firstSelected").objectReferenceValue = play.gameObject;
            navSerialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("SAVE_ENERGY_CONTINUE_REMOVED: Five main menu items remain.");
        }

        private static void PrepareAssets()
        {
            // Bundled essential resources are committed under UI alongside the sprites.
            // Regenerating scenes never imports or installs packages.
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null) throw new InvalidOperationException("Bundled TMP font was not imported.");
            rounded = Shape("RoundedPanel", 0);
            circle = Shape("Circle", 1);
            bolt = Shape("Lightning", 2);
        }

        private static Sprite Shape(string name, int kind)
        {
            string path = "Assets/UI/" + name + ".png";
            if (!File.Exists(path))
            {
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    float alpha = 0;
                    for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                    {
                        float px = x + (sx + 0.5f) / 2, py = y + (sy + 0.5f) / 2;
                        bool inside;
                        if (kind == 1) inside = Vector2.Distance(new Vector2(px, py), new Vector2(64, 64)) < 63;
                        else if (kind == 0)
                        {
                            float dx = Mathf.Max(Mathf.Abs(px - 64) - 40, 0);
                            float dy = Mathf.Max(Mathf.Abs(py - 64) - 40, 0);
                            inside = dx * dx + dy * dy < 23 * 23;
                        }
                        else inside = InPolygon(px, py, new[] { new Vector2(75, 124), new Vector2(22, 54), new Vector2(56, 54), new Vector2(47, 4), new Vector2(108, 78), new Vector2(73, 78) });
                        if (inside) alpha += .25f;
                    }
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = kind == 0 ? new Vector4(24, 24, 24, 24) : Vector4.zero;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool InPolygon(float x, float y, Vector2[] vertices)
        {
            bool inside = false;
            for (int i = 0, j = vertices.Length - 1; i < vertices.Length; j = i++)
                if ((vertices[i].y > y) != (vertices[j].y > y) && x < (vertices[j].x - vertices[i].x) * (y - vertices[i].y) / (vertices[j].y - vertices[i].y) + vertices[i].x) inside = !inside;
            return inside;
        }

        private static void CreateCanvas(bool isMainMenu = false)
        {
            var root = new GameObject("Save Energy EG UI", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster), typeof(MenuNavigation));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            navigation = root.GetComponent<MenuNavigation>();

            Color bgCol = isMainMenu ? Hex("0D0F13") : Deep;
            var background = Panel(root.transform, "Background", 0, 0, 1600, 900, bgCol, false);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.sizeDelta = Vector2.zero;

            if (isMainMenu)
            {
                var vig = Panel(background, "VignetteOverlay", 0, 0, 1600, 900, Color.white, false);
                vig.anchorMin = Vector2.zero;
                vig.anchorMax = Vector2.one;
                vig.sizeDelta = Vector2.zero;
                var vigImg = vig.GetComponent<UnityEngine.UI.Image>();
                vigImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cinematic_Vignette.png");
                vigImg.raycastTarget = false;
            }
            else
            {
                var aura = Panel(background, "AmbientGlow", 560, 110, 880, 880, Hex("102D31"));
                aura.GetComponent<UnityEngine.UI.Image>().sprite = circle;
                var auraLeft = Panel(background, "AmbientGlowLeft", -680, -320, 620, 620, Hex("0D262B"));
                auraLeft.GetComponent<UnityEngine.UI.Image>().sprite = circle;
            }

            content = Rect(root.transform, "Content", 0, 0, 1440, 820);
            content.gameObject.AddComponent<CanvasGroup>();
            SetReference("menuContent", content.GetComponent<CanvasGroup>());

            if (!isMainMenu)
            {
                var badge = Panel(content, "BrandBadge", -692, 366, 52, 34, Green);
                Label(badge, "BrandMark", "EG", 0, 0, 48, 30, 19, Navy, true, TextAlignmentOptions.Center);
                Label(content, "Brand", "SAVE ENERGY / EG", -436, 366, 430, 36, 22, Paper, true);
                Label(content, "Edition", "THE EVERYDAY ENERGY GAME  •  2026", 310, 366, 430, 36, 15, Muted, false, TextAlignmentOptions.Right);
                var audioBtn = Button(content, "AudioToggle", "SOUND: ON (M)", 635, 366, 170, 38, PanelDark, Green);
                audioBtn.GetComponentInChildren<TextMeshProUGUI>().fontSize = 14;
                UnityEventTools.AddPersistentListener(audioBtn.onClick, navigation.ToggleAudio);
                Panel(content, "HeaderLine", 0, 323, 1440, 2, Hex("25464D"), false);
                Label(content, "Footer", "SMALL CHOICES  /  REAL IMPACT", -430, -377, 550, 32, 16, Muted);
                Label(content, "FooterRight", "BUILT TO PLAY. MADE TO THINK.", 450, -377, 550, 32, 16, Muted, false, TextAlignmentOptions.Right);
            }

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(root.transform, false);
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static UnityEngine.UI.Button CinematicMenuItem(Transform parent, string id, string titleText, string subText, float x, float y, float width, float height, UnityEngine.Events.UnityAction action, out TMP_Text label, out TMP_Text subLabel, out UnityEngine.UI.Image backplate)
        {
            var rect = Rect(parent, "Btn_" + id, x, y, width, height);
            backplate = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            backplate.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cinematic_Backplate.png");
            backplate.type = UnityEngine.UI.Image.Type.Sliced;
            backplate.color = new Color(1f, 1f, 1f, 0f);
            backplate.raycastTarget = true;

            var btn = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = backplate;
            var c = btn.colors;
            c.normalColor = Color.white;
            c.highlightedColor = Color.white;
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            c.fadeDuration = 0.08f;
            btn.colors = c;

            UnityEventTools.AddPersistentListener(btn.onClick, action);

            label = Label(rect, "Label", titleText, 24, 7, width - 40, 28, 24, Hex("A6A094"), true, TextAlignmentOptions.MidlineLeft);
            subLabel = Label(rect, "SubLabel", subText, 24, -14, width - 40, 18, 12, Hex("6E685E"), false, TextAlignmentOptions.MidlineLeft);

            return btn;
        }

        private static void MainMenu()
        {
            var cinematic = content.gameObject.AddComponent<CinematicMainMenu>();

            // LEFT HERO COLUMN: Typography & Vertical Navigation Menu Stack
            var leftHero = Rect(content, "LeftHero", -420, 0, 520, 800);

            // Tag / Eyebrow
            Label(leftHero, "Eyebrow", "AN EVERYDAY ENERGY ODYSSEY", 0, 280, 520, 28, 14, Hex("C5A059"), true, TextAlignmentOptions.Left);

            // Game Title
            var title = Label(leftHero, "Title", "SAVE ENERGY\nEG", 0, 185, 540, 160, 56, Hex("FAF6EE"), true, TextAlignmentOptions.Left);
            title.lineSpacing = -10f;

            // Metallic Divider Rule
            var divRect = Rect(leftHero, "TitleDivider", 0, 115, 500, 10);
            var divImg = divRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            divImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cinematic_Divider.png");
            divImg.raycastTarget = false;

            // Subtitle
            Label(leftHero, "Subtitle", "Small choices. Heroic impact.\nNavigate interactive rooms, extinguish wasted power, and protect tomorrow.", 0, 65, 520, 58, 16, Hex("A6A094"), false, TextAlignmentOptions.Left);

            // Selection Indicator Chevron
            var indRect = Rect(content, "SelectionIndicator", -665, 0, 22, 34);
            var indImg = indRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            indImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cinematic_GoldChevron.png");
            indImg.raycastTarget = false;

            // Vertical Menu Navigation Items
            var playBtn = CinematicMenuItem(leftHero, "Play", "PLAY CAMPAIGN", "START FROM THE BEGINNING", 0, 0, 480, 52, cinematic.ActionPlayCampaign, out var playLbl, out var playSub, out var playBp);
            var roomBtn = CinematicMenuItem(leftHero, "SelectRoom", "SELECT ROOM", "EXPLORE ANY UNLOCKED LEVEL", 0, -60, 480, 52, cinematic.ActionSelectRoom, out var roomLbl, out var roomSub, out var roomBp);
            var settBtn = CinematicMenuItem(leftHero, "Settings", "SETTINGS", "AUDIO & ACCESSIBILITY OPTIONS", 0, -120, 480, 52, cinematic.ActionSettings, out var settLbl, out var settSub, out var settBp);
            var helpBtn = CinematicMenuItem(leftHero, "HowToPlay", "HOW TO PLAY", "CONTROLS & ENERGY STRATEGY", 0, -180, 480, 52, cinematic.ActionHowToPlay, out var helpLbl, out var helpSub, out var helpBp);
            var exitBtn = CinematicMenuItem(leftHero, "Exit", "EXIT", "QUIT APPLICATION", 0, -240, 480, 52, cinematic.ActionExit, out var exitLbl, out var exitSub, out var exitBp);

            cinematic.RegisterItem("Play", playBtn, playBtn.GetComponent<RectTransform>(), playLbl, playSub, playBp, cinematic.ActionPlayCampaign);
            cinematic.RegisterItem("SelectRoom", roomBtn, roomBtn.GetComponent<RectTransform>(), roomLbl, roomSub, roomBp, cinematic.ActionSelectRoom);
            cinematic.RegisterItem("Settings", settBtn, settBtn.GetComponent<RectTransform>(), settLbl, settSub, settBp, cinematic.ActionSettings);
            cinematic.RegisterItem("HowToPlay", helpBtn, helpBtn.GetComponent<RectTransform>(), helpLbl, helpSub, helpBp, cinematic.ActionHowToPlay);
            cinematic.RegisterItem("Exit", exitBtn, exitBtn.GetComponent<RectTransform>(), exitLbl, exitSub, exitBp, cinematic.ActionExit);

            // RIGHT SIDE: Large Illustrated 2D Living Room Environment
            var diorama = Rect(content, "RoomDiorama", 360, -10, 720, 640);
            Panel(diorama, "DioramaBack", 0, 0, 720, 640, Hex("0C0E12"));

            // Parquet Floor
            var floor = Panel(diorama, "DioramaFloor", 0, -80, 680, 460, Hex("C49658"));
            var floorImg = floor.GetComponent<UnityEngine.UI.Image>();
            floorImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Floor_Tile.png");
            floorImg.type = UnityEngine.UI.Image.Type.Tiled;

            // Wall & Baseboard
            var wall = Panel(diorama, "WallPanel", 0, 200, 680, 180, Hex("181C24"));
            Panel(wall, "Baseboard", 0, -85, 680, 8, Hex("3D2214"), false);

            // Evening Dusk Window
            var winBack = Rect(diorama, "WindowBackdrop", 210, 205, 140, 190);
            var winBackImg = winBack.gameObject.AddComponent<UnityEngine.UI.Image>();
            winBackImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cinematic_DuskWindow.png");
            winBackImg.raycastTarget = false;
            SpriteArt(diorama, "WindowFrame", "Furniture_Window", 210, 205, 155, 205);

            // Air Conditioner with cool vent glow
            SpriteArt(diorama, "AC", "Appliance_AC_On", -140, 225, 150, 55);
            var acGlow = Panel(diorama, "ACGlow", -140, 210, 120, 40, new Color(0.35f, 0.85f, 1f, 0.22f));
            acGlow.GetComponent<UnityEngine.UI.Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Glow_Soft.png");

            // TV Console & OLED TV
            SpriteArt(diorama, "TVStand", "Furniture_TVStand", -180, 65, 190, 75);
            var tv = SpriteArt(diorama, "TV", "Appliance_TV_On", -180, 130, 160, 105);
            var tvImg = tv.GetComponent<UnityEngine.UI.Image>();

            // Egyptian Kelim Rug
            SpriteArt(diorama, "Rug", "Furniture_Rug", 20, -60, 390, 210);

            // Sofa & Coffee Table
            SpriteArt(diorama, "Sofa", "Furniture_Sofa", 40, 45, 220, 110);
            SpriteArt(diorama, "CoffeeTable", "Furniture_CoffeeTable", 10, -40, 110, 55);

            // Standing Floor Lamp & Volumetric Warm Light
            SpriteArt(diorama, "Lamp", "Appliance_Lamp_On", 230, 40, 85, 165);
            var beam = Rect(diorama, "VolumetricBeam", 170, -25, 460, 460);
            var beamImg = beam.gameObject.AddComponent<UnityEngine.UI.Image>();
            beamImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cinematic_LightBeam.png");
            beamImg.raycastTarget = false;

            // Dust Motes Container
            var motesContainer = Rect(diorama, "DustMotes", 170, -25, 400, 400);

            // Plant
            SpriteArt(diorama, "Plant", "Furniture_Plant", -285, 20, 75, 90);

            // Cartoon Player Character & Shadow
            SpriteArt(diorama, "CharShadow", "Player_Shadow", -50, -90, 95, 32);
            var charObj = SpriteArt(diorama, "Character", "Player", -50, -30, 105, 135);

            // Diorama edge vignette
            var vigDiorama = Rect(diorama, "DioramaVignette", 0, 0, 720, 640);
            var vigDImg = vigDiorama.gameObject.AddComponent<UnityEngine.UI.Image>();
            vigDImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Cinematic_Vignette.png");
            vigDImg.raycastTarget = false;
            vigDImg.color = new Color(0.06f, 0.07f, 0.09f, 0.70f);

            // TOP HEADER: Audio Status
            var audioBtn = Button(content, "AudioToggle", "[M] AUDIO: ON", 630, 370, 170, 36, Hex("14171D"), Hex("C5A059"));
            var audioTxt = audioBtn.GetComponentInChildren<TextMeshProUGUI>();
            audioTxt.fontSize = 13;
            UnityEventTools.AddPersistentListener(audioBtn.onClick, navigation.ToggleAudio);

            // BOTTOM BAR: Hints & Version
            var hints = Label(content, "ControlHints", "[W / S] or [↑ / ↓] NAVIGATE    [ENTER / SPACE] SELECT    [M] AUDIO    [ESC] SETTINGS", -200, -385, 980, 30, 14, Hex("8A8376"), false);
            var ver = Label(content, "VersionLabel", "SAVE ENERGY EG  •  v1.0.0 CINEMATIC EDITION", 460, -385, 480, 30, 13, Hex("5E584E"), false, TextAlignmentOptions.Right);

            // Create Cinematic How-To-Play Dialog Modal
            CreateHelp();

            var helpPanelTransform = content.parent.Find("HowToPlayPanel");
            var closeHelpBtn = helpPanelTransform != null ? helpPanelTransform.Find("Dialog/CloseHelp")?.GetComponent<UnityEngine.UI.Button>() : null;

            cinematic.SetReferences(indRect, beam, charObj, tvImg, motesContainer, audioTxt, ver, helpPanelTransform != null ? helpPanelTransform.gameObject : null, closeHelpBtn);

            SetReference("firstSelected", playBtn.gameObject);
            SetReference("helpButton", helpBtn.gameObject);
        }

        private static void CreateHelp()
        {
            var overlay = Panel(content.parent, "HowToPlayPanel", 0, 0, 1600, 900, new Color(0.05f, 0.06f, 0.08f, 0.95f), false);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.sizeDelta = Vector2.zero;
            overlay.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            var dialog = Panel(overlay, "Dialog", 0, 0, 960, 620, Hex("14171E"));
            Panel(dialog, "TopStripe", 0, 306, 920, 3, Hex("C5A059"), false);
            Label(dialog, "Tag", "HOW TO PLAY", 0, 252, 760, 32, 15, Hex("C5A059"), true, TextAlignmentOptions.Center);
            Label(dialog, "Title", "Make Every Watt Count", 0, 200, 820, 56, 42, Hex("FAF6EE"), true, TextAlignmentOptions.Center);
            Panel(dialog, "Rule", 0, 155, 820, 2, Hex("2B303B"), false);

            string[,] steps =
            {
                { "01", "Pick Any Room", "Choose Living Room, Kitchen, or Bedroom. Each room has unique electrical loads." },
                { "02", "Explore the Room", "Move with WASD / Arrows and find the real controls for each appliance." },
                { "03", "Switch Off Waste", "Approach glowing devices until the [E] prompt appears, then press E to shut off." },
                { "04", "Make Smart Choices", "Switch off idle devices, but keep essential ones such as the fridge running." }
            };

            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0) ? -215 : 215;
                float sy = (i < 2) ? 50 : -88;
                var card = Panel(dialog, "Step" + i, sx, sy, 405, 120, Hex("1A1E27"));
                var numBadge = Panel(card, "NumBadge", -160, 28, 44, 32, Hex("262C38"));
                Label(numBadge, "Num", steps[i, 0], 0, 0, 40, 28, 15, Hex("C5A059"), true, TextAlignmentOptions.Center);
                Label(card, "Heading", steps[i, 1], 24, 28, 300, 32, 20, Hex("FAF6EE"), true);
                Label(card, "Body", steps[i, 2], 0, -20, 360, 54, 15, Hex("9E988E"));
            }

            var close = Button(dialog, "CloseHelp", "RETURN TO MENU   →", 0, -236, 360, 60, Hex("1E232E"), Hex("FAF6EE"));
            close.GetComponentInChildren<TextMeshProUGUI>().fontSize = 19;
            close.GetComponentInChildren<TextMeshProUGUI>().color = Hex("FAF6EE");
            UnityEventTools.AddPersistentListener(close.onClick, navigation.CloseHowToPlay);
            SetReference("howToPlayPanel", overlay.gameObject);
            SetReference("closeHelpButton", close.gameObject);
            overlay.gameObject.SetActive(false);
        }

        private static void LevelSelection()
        {
            Label(content, "Kicker", "YOUR HOME. YOUR CHALLENGE.", -390, 270, 660, 38, 20, Green, true);
            Label(content, "Title", "Choose your room.", -170, 202, 1100, 92, 75, Paper, true);
            Label(content, "Subtitle", "Three spaces to explore. Small switches, big savings.", -180, 139, 1080, 44, 24, Muted);
            var row = Rect(content, "LevelCards", 0, -84, 1440, 405);
            var layout = row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.spacing = 22;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            for (int i = 0; i < 3; i++)
            {
                var card = Panel(row, "Level" + (i + 1) + "Card", 0, 0, 460, 405, PanelDark);
                var art = Panel(card, "RoomArt", 0, 38, 405, 190, i == 0 ? Hex("DEC4A1") : i == 1 ? Hex("D7D5BB") : Hex("D4C8BC"));
                for (int seam = -1; seam <= 1; seam++) Panel(art, "FloorSeam" + seam, seam * 100, 0, 2, 178, Hex("B6AA91"), false);
                if (i == 0)
                {
                    SpriteArt(art, "Furniture", "Furniture_Sofa", 0, 17, 225, 103);
                    SpriteArt(art, "Accent", "Furniture_Plant", 155, -52, 60, 66);
                }
                else if (i == 1)
                {
                    SpriteArt(art, "Furniture", "Kitchen_Island", 0, 7, 215, 105);
                    SpriteArt(art, "Accent", "Appliance_Kettle_On", 135, 43, 60, 66);
                }
                else
                {
                    SpriteArt(art, "Furniture", "Furniture_Bed", 0, 7, 230, 130);
                    SpriteArt(art, "Accent", "Appliance_Lamp_On", 140, 39, 66, 76);
                }
                Label(card, "Number", "0" + (i + 1), -170, 174, 90, 48, 37, Green, true);
                Label(card, "Difficulty", Difficulties[i].ToUpperInvariant(), 127, 174, 170, 40, 17, Gold, true, TextAlignmentOptions.Right);
                Label(card, "Room", Rooms[i], -8, -90, 390, 55, 36, Paper, true, TextAlignmentOptions.Center);
                var play = Button(card, "PlayLevel" + (i + 1), "PLAY ROOM   →", 0, -157, 385, 62, Green, Navy);
                Link(play, Scenes[i + 2]);
                if (i == 0) SetReference("firstSelected", play.gameObject);
            }
            Link(Button(content, "BackToMainMenu", "←   BACK TO MENU", 0, -337, 350, 56, PanelDark, Paper), "MainMenu");
        }

        private static void RoomPreview(int index)
        {
            Label(content, "Title", Rooms[index], -200, 260, 1040, 75, 55, Navy, true);
            Label(content, "Difficulty", "LEVEL 0" + (index + 1) + "  /  " + Difficulties[index].ToUpperInvariant(), 480, 260, 480, 50, 23, Green, true, TextAlignmentOptions.Right);
            Label(content, "Subtitle", "Room preview  /  Your next energy-saving adventure", -120, 195, 1200, 45, 25, Muted);
            var room = Panel(content, "RoomIllustration", -220, -40, 1000, 360, Mint);
            Panel(room, "Floor", 0, -130, 950, 56, Hex("BCD8C7"));
            var window = Panel(room, "Window", -315, 55, 190, 140, Color.white);
            Panel(window, "Glass", 0, 0, 166, 116, Hex("B4DDE3"));
            Panel(window, "FrameV", 0, 0, 7, 116, Color.white, false);
            Panel(window, "FrameH", 0, 0, 166, 7, Color.white, false);
            if (index == 0)
            {
                Panel(room, "SofaBack", -80, -5, 300, 100, Green);
                Panel(room, "SofaSeat", -80, -65, 340, 75, Green);
                Panel(room, "CushionLeft", -151, -25, 125, 55, Hex("50A47C"));
                Panel(room, "CushionRight", -10, -25, 125, 55, Hex("50A47C"));
                Panel(room, "TVStand", 295, -85, 210, 48, Navy);
                Panel(room, "TV", 295, 10, 220, 130, Navy);
                Panel(room, "TVScreen", 295, 10, 194, 106, Hex("365767"));
                Panel(room, "TVFoot", 295, -65, 18, 35, Navy);
            }
            else if (index == 1)
            {
                Panel(room, "Refrigerator", 310, 15, 180, 240, Color.white);
                Panel(room, "FridgeDivider", 310, 45, 178, 6, Mint, false);
                Panel(room, "FridgeHandle", 250, 0, 8, 40, Navy);
                Panel(room, "Counter", -60, -55, 450, 110, Green);
                Panel(room, "Worktop", -60, 8, 475, 20, Color.white);
                Panel(room, "Oven", 40, -55, 120, 85, Navy);
                Panel(room, "OvenGlass", 40, -60, 95, 50, Hex("365767"));
                Panel(room, "CupboardLine", -140, -55, 4, 90, Mint, false);
            }
            else
            {
                Panel(room, "Headboard", -40, -10, 370, 160, Green);
                Panel(room, "Bed", -40, -70, 400, 110, Color.white);
                Panel(room, "Pillow", -160, -30, 110, 55, Mint);
                Panel(room, "Blanket", 50, -65, 210, 110, Hex("50A47C"));
                Panel(room, "Nightstand", 290, -75, 135, 80, Navy);
                Panel(room, "LampStem", 290, 5, 10, 70, Navy);
                Panel(room, "LampShade", 290, 55, 110, 65, Color.white);
            }
            var note = Panel(content, "PreviewNote", 520, -40, 400, 360, Color.white);
            Label(note, "Tag", "A SPACE TO LEARN", 0, 122, 340, 40, 19, Green, true, TextAlignmentOptions.Center);
            Label(note, "Heading", "Every room\nhas potential.", 0, 35, 340, 110, 34, Navy, true, TextAlignmentOptions.Center);
            Label(note, "Message", "Explore the room preview.\nChallenges are coming soon.", 0, -95, 340, 100, 23, Muted, false, TextAlignmentOptions.Center);
            var back = Button(content, "BackToLevels", "<  Back to Levels", -490, -290, 460, 62, Green, Color.white);
            Link(back, "LevelSelection");
            SetReference("firstSelected", back.gameObject);
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static RectTransform Panel(Transform parent, string name, float x, float y, float width, float height, Color color, bool round = true)
        {
            var rect = Rect(parent, name, x, y, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            if (round) { image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced; }
            return rect;
        }

        private static RectTransform SpriteArt(Transform parent, string name, string asset, float x, float y, float width, float height)
        {
            var rect = Rect(parent, name, x, y, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/" + asset + ".png");
            if (image.sprite == null) throw new InvalidOperationException("Missing menu art: " + asset);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return rect;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string text, float x, float y, float width, float height, float size, Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            var rect = Rect(parent, name, x, y, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        private static UnityEngine.UI.Button Button(Transform parent, string name, string text, float x, float y, float width, float height, Color background, Color foreground)
        {
            var rect = Panel(parent, name, x, y, width, height, background);
            rect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Hex("E9F9BD");
            colors.selectedColor = Hex("E9F9BD");
            colors.pressedColor = Hex("91BE61");
            colors.fadeDuration = .12f;
            button.colors = colors;
            Label(rect, "Label", text, 0, 0, width - 18, height - 8, width < 180 ? 19 : 25, foreground, true, TextAlignmentOptions.Center);
            return button;
        }

        private static void Link(UnityEngine.UI.Button button, string scene)
        {
            UnityEventTools.AddStringPersistentListener(button.onClick, navigation.LoadScene, scene);
        }

        private static void SetReference(string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(navigation);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }

        [MenuItem("Save Energy EG/Validate Phase 1 Scenes")]
        public static void Validate()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before validating scenes.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                if (!EditorBuildSettings.scenes.Select(scene => Path.GetFileNameWithoutExtension(scene.path)).SequenceEqual(Scenes)) throw new InvalidOperationException("Build scene order does not match Phase 1.");
                foreach (string name in Scenes)
                {
                    var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
                    var roots = scene.GetRootGameObjects();
                    if (roots.SelectMany(go => go.GetComponentsInChildren<EventSystem>(true)).Count() != 1) throw new InvalidOperationException(name + ": expected one EventSystem.");
                    foreach (var transform in roots.SelectMany(go => go.GetComponentsInChildren<Transform>(true)))
                        if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) != 0) throw new InvalidOperationException(name + ": missing script.");
                    foreach (var button in roots.SelectMany(go => go.GetComponentsInChildren<UnityEngine.UI.Button>(true)))
                        if (button.onClick.GetPersistentEventCount() != 1 || button.onClick.GetPersistentTarget(0) == null) throw new InvalidOperationException(name + ": button is not wired: " + button.name);
                    foreach (var label in roots.SelectMany(go => go.GetComponentsInChildren<TextMeshProUGUI>(true)))
                        if (label.font == null) throw new InvalidOperationException(name + ": missing font.");
                    Debug.Log("PHASE1_VALIDATED: " + name);
                }
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        public static string PreviewHomeTab(int index)
        {
            var nav = UnityEngine.Object.FindAnyObjectByType<MenuNavigation>();
            if (nav == null) return "MenuNavigation not found";
            nav.SelectPreviewRoom(index);
            return "Tab " + index + " active";
        }

        public static string PreviewHomeHelp()
        {
            var nav = UnityEngine.Object.FindAnyObjectByType<MenuNavigation>();
            if (nav == null) return "MenuNavigation not found";
            nav.OpenHowToPlay();
            return "HowToPlay open";
        }
    }
}
