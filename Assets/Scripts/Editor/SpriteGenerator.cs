using System.IO;
using UnityEditor;
using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class SpriteGenerator
    {
        private const string Folder = "Assets/Sprites";
        private const string WalkFolder = "Assets/Resources/PlayerWalk";

        [MenuItem("Save Energy EG/Generate Player Walk Sprites")]
        public static void GeneratePlayerMotionSprites()
        {
            if (!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);
            if (!Directory.Exists(WalkFolder)) Directory.CreateDirectory(WalkFolder);
            CreatePlayerSprite();
            AssetDatabase.Refresh();
            ConfigurePlayerMotionImporters();
            AssetDatabase.SaveAssets();
            Debug.Log("[Save Energy EG] Player idle and four walking frames generated.");
        }

        [MenuItem("Save Energy EG/Generate 2D Sprites")]
        public static void GenerateAllSprites()
        {
            if (!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);

            CreatePlayerSprite();
            CreateFloorSprite();
            CreateWallSprites();
            CreateFurnitureSprites();
            CreateApplianceSprites();
            CreatePromptSprite();
            CreateKitchenSprites();
            CreateBedroomSprites();
            CreatePolishEffectSprites();
            CreateGameplayChallengeSprites();
            CreateCinematicMenuSprites();

            AssetDatabase.Refresh();
            ConfigureImporters();
            ConfigurePlayerMotionImporters();
            AssetDatabase.SaveAssets();

            Debug.Log("[Save Energy EG] All 2D sprites (Living Room, Kitchen & Bedroom) generated and configured successfully.");
        }

        private static void CreatePlayerSprite()
        {
            if (!Directory.Exists(WalkFolder)) Directory.CreateDirectory(WalkFolder);
            DrawPlayerFrame(-1, Folder + "/Player.png");
            for (int frame = 0; frame < 4; frame++)
                DrawPlayerFrame(frame, WalkFolder + "/Frame_" + frame + ".png");
        }

        private static void DrawPlayerFrame(int frame, string path)
        {
            int w = 128, h = 160;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Clear(tex, Color.clear);

            int stride = frame < 0 ? 0 : frame == 0 ? 6 : frame == 1 ? 2 : frame == 2 ? -6 : -2;
            int leftFootY = 14 + stride;
            int rightFootY = 14 - stride;

            // Shadow
            DrawEllipse(tex, 64, 18, 38, 12, new Color(0, 0, 0, 0.28f));

            // White trainers with pale soles and visible laces.
            DrawRoundedRect(tex, 43, leftFootY - 2, 20, 14, 5, C("C5D8E1"));
            DrawRoundedRect(tex, 65, rightFootY - 2, 20, 14, 5, C("C5D8E1"));
            DrawRoundedRect(tex, 44, leftFootY, 18, 11, 4, C("FFFFFF"));
            DrawRoundedRect(tex, 66, rightFootY, 18, 11, 4, C("FFFFFF"));
            DrawRect(tex, 48, leftFootY + 6, 10, 2, C("9FBCCB"));
            DrawRect(tex, 70, rightFootY + 6, 10, 2, C("9FBCCB"));

            // Ice blue trousers. Each leg changes position in the walk cycle.
            DrawRoundedRect(tex, 46, 25 + stride / 2, 15, 26, 4, C("A8D4E9"));
            DrawRoundedRect(tex, 67, 25 - stride / 2, 15, 26, 4, C("91C5DE"));
            DrawRect(tex, 48, 27 + stride / 2, 3, 18, C("C5E8F4"));
            DrawRect(tex, 69, 27 - stride / 2, 3, 18, C("B6E0F1"));
            DrawRoundedRect(tex, 44, 43, 40, 15, 5, C("B9E1F0"));

            // Black T-shirt with subtle fabric highlights.
            DrawRoundedRect(tex, 40, 52, 48, 44, 10, C("12191F"));
            DrawRoundedRect(tex, 44, 54, 40, 38, 8, C("20292F"));
            DrawRect(tex, 44, 60, 3, 26, C("354047"));
            DrawRoundedRect(tex, 55, 90, 18, 5, 2, C("0B1015"));

            // Arms & Hands
            // Left arm
            DrawRoundedRect(tex, 28, 54 - stride / 2, 14, 28, 6, C("151C22"));
            DrawCircle(tex, 35, 52 - stride / 2, 8, C("FED2AA")); // skin
            // Right arm
            DrawRoundedRect(tex, 86, 54 + stride / 2, 14, 28, 6, C("151C22"));
            DrawCircle(tex, 93, 52 + stride / 2, 8, C("FED2AA")); // skin

            // Neck
            DrawRect(tex, 58, 92, 12, 8, C("E8B790"));

            // Head (Warm friendly skin tone)
            DrawRoundedRect(tex, 36, 96, 56, 48, 18, C("FED2AA"));

            // Ears
            DrawCircle(tex, 36, 116, 7, C("FED2AA"));
            DrawCircle(tex, 92, 116, 7, C("FED2AA"));

            // Face details
            // Big expressive cartoon eyes
            DrawEllipse(tex, 52, 118, 7, 10, Color.white);
            DrawEllipse(tex, 76, 118, 7, 10, Color.white);
            // Pupils (looking forward/friendly)
            DrawEllipse(tex, 53, 118, 4, 6, C("1A2E35"));
            DrawEllipse(tex, 77, 118, 4, 6, C("1A2E35"));
            // Eye specular highlight dots
            DrawCircle(tex, 54, 121, 2, Color.white);
            DrawCircle(tex, 78, 121, 2, Color.white);

            // Rosy Cheeks
            DrawEllipse(tex, 44, 108, 6, 3, new Color(1f, 0.45f, 0.45f, 0.35f));
            DrawEllipse(tex, 84, 108, 6, 3, new Color(1f, 0.45f, 0.45f, 0.35f));

            // Cute smiling mouth
            DrawArc(tex, 64, 107, 7, 4, 3, C("B24939"));

            // Stylish Hair / Cap (Navy eco cap)
            DrawRoundedRect(tex, 32, 128, 64, 24, 12, C("102F3B"));
            // Cap visor
            DrawRoundedRect(tex, 28, 126, 72, 8, 4, C("1B4654"));
            // Cap badge (golden bulb)
            DrawCircle(tex, 64, 142, 6, C("F9D35C"));

            SaveTexture(tex, path);
        }

        private static void CreateFloorSprite()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            // Rich warm Egyptian honey oak parquet floor tile
            var baseColor = C("D9A76A");
            var darkPlank = C("C48B4B");
            var grainColor = C("B5793B");
            var seamColor = C("8A5624");
            var highlight = C("E8BC84");

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isPlankA = (y / 32) % 2 == 0;
                    bool isSeamY = (y % 32 == 0);
                    int xOffset = isPlankA ? 0 : 64;
                    bool isSeamX = ((x + xOffset) % 64 == 0);

                    if (isSeamX || isSeamY)
                        tex.SetPixel(x, y, seamColor);
                    else if ((y % 32 == 1) || ((x + xOffset) % 64 == 1))
                        tex.SetPixel(x, y, highlight);
                    else
                    {
                        int grainWave = (int)(Mathf.Sin((x + y * 0.4f) * 0.35f) * 4f);
                        float noise = ((x * 19 + y * 29 + grainWave) % 17) / 120f;
                        Color col = ((x + xOffset) % 64 < 32) ? baseColor : darkPlank;
                        if ((y + grainWave) % 8 == 0) col = Color.Lerp(col, grainColor, 0.45f);
                        tex.SetPixel(x, y, Color.Lerp(col, seamColor, noise));
                    }
                }
            }
            tex.Apply();
            SaveTexture(tex, Folder + "/Floor_Tile.png");
        }

        private static void CreateWallSprites()
        {
            // Horizontal Wall Segment
            int w = 128, h = 64;
            var wallH = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Clear(wallH, C("3B5864")); // Wall body
            DrawRect(wallH, 0, 48, w, 16, C("243C45")); // Top molding / trim
            DrawRect(wallH, 0, 0, w, 10, C("16282F")); // Baseboard / bottom shadow
            DrawRect(wallH, 0, 10, w, 3, C("527787")); // Baseboard highlight
            SaveTexture(wallH, Folder + "/Wall_Horizontal.png");

            // Vertical Wall Segment
            var wallV = new Texture2D(64, 128, TextureFormat.RGBA32, false);
            Clear(wallV, C("334D58"));
            DrawRect(wallV, 0, 0, 12, 128, C("243C45")); // Left edge shadow
            DrawRect(wallV, 52, 0, 12, 128, C("416370")); // Right edge highlight
            SaveTexture(wallV, Folder + "/Wall_Vertical.png");
        }

        private static void CreateFurnitureSprites()
        {
            // 1. Sofa (Top-down green comfy sofa)
            int sw = 192, sh = 100;
            var sofa = new Texture2D(sw, sh, TextureFormat.RGBA32, false);
            Clear(sofa, Color.clear);
            // Drop shadow
            DrawRoundedRect(sofa, 10, 4, 172, 88, 18, new Color(0, 0, 0, 0.25f));
            // Main body
            DrawRoundedRect(sofa, 14, 10, 164, 82, 16, C("2D7858"));
            // Backrest
            DrawRoundedRect(sofa, 20, 52, 152, 36, 12, C("236348"));
            // Armrests (Left & Right)
            DrawRoundedRect(sofa, 14, 14, 26, 72, 10, C("1B523B"));
            DrawRoundedRect(sofa, 152, 14, 26, 72, 10, C("1B523B"));
            // Seat Cushions (2 cushions)
            DrawRoundedRect(sofa, 44, 16, 48, 38, 8, C("3AA076"));
            DrawRoundedRect(sofa, 100, 16, 48, 38, 8, C("3AA076"));
            // Cozy yellow throw pillow on left
            DrawRoundedRect(sofa, 48, 34, 26, 22, 6, C("F2C66D"));
            DrawRoundedRect(sofa, 51, 37, 20, 16, 4, C("E4B354"));
            SaveTexture(sofa, Folder + "/Furniture_Sofa.png");

            // 2. Coffee Table
            int tw = 120, th = 64;
            var table = new Texture2D(tw, th, TextureFormat.RGBA32, false);
            Clear(table, Color.clear);
            DrawRoundedRect(table, 6, 2, 108, 56, 12, new Color(0, 0, 0, 0.22f)); // shadow
            DrawRoundedRect(table, 10, 8, 100, 50, 10, C("B27F52")); // wood body
            DrawRoundedRect(table, 14, 12, 92, 42, 8, C("C79363")); // surface
            // Magazine on table
            DrawRoundedRect(table, 30, 20, 28, 20, 3, C("FDFBF7"));
            DrawRect(table, 32, 22, 12, 16, C("2DAA70")); // cover art
            // Coffee cup
            DrawCircle(table, 82, 32, 8, C("EAECEE"));
            DrawCircle(table, 82, 32, 5, C("5B3E2B")); // coffee inside
            SaveTexture(table, Folder + "/Furniture_CoffeeTable.png");

            // 3. Potted Plant
            int pw = 72, ph = 80;
            var plant = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
            Clear(plant, Color.clear);
            DrawEllipse(plant, 36, 16, 28, 12, new Color(0, 0, 0, 0.25f)); // shadow
            DrawRoundedRect(plant, 20, 10, 32, 34, 8, C("C86F43")); // Terracotta pot
            DrawRoundedRect(plant, 16, 38, 40, 10, 4, C("DD8356")); // Rim
            DrawEllipse(plant, 36, 42, 17, 5, C("4A3022")); // Soil
            // Lush green leaves overlapping
            DrawEllipse(plant, 24, 56, 16, 22, C("2DAA70"));
            DrawEllipse(plant, 48, 56, 16, 22, C("248F5D"));
            DrawEllipse(plant, 36, 64, 18, 20, C("36C784"));
            DrawEllipse(plant, 36, 50, 14, 16, C("1D734B"));
            SaveTexture(plant, Folder + "/Furniture_Plant.png");

            // 4. TV Stand / Console
            int cw = 160, ch = 56;
            var tvStand = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            Clear(tvStand, Color.clear);
            DrawRoundedRect(tvStand, 6, 2, 148, 48, 8, new Color(0, 0, 0, 0.25f)); // shadow
            DrawRoundedRect(tvStand, 8, 6, 144, 44, 6, C("8C613C")); // wood body
            DrawRoundedRect(tvStand, 12, 10, 136, 36, 4, C("A5754C")); // surface
            // Shelves / storage drawers
            DrawRect(tvStand, 20, 14, 36, 14, C("734E2F"));
            DrawRect(tvStand, 62, 14, 36, 14, C("734E2F"));
            DrawRect(tvStand, 104, 14, 36, 14, C("734E2F"));
            SaveTexture(tvStand, Folder + "/Furniture_TVStand.png");

            // 5. Ornate Egyptian Kelim Rug with geometric diamonds & rich terracotta/teal palette
            int rw = 240, rh = 140;
            var rug = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
            Clear(rug, Color.clear);
            // Shadow
            DrawRoundedRect(rug, 8, 4, 224, 132, 16, new Color(0, 0, 0, 0.22f));
            // Outer cream woven border
            DrawRoundedRect(rug, 12, 8, 216, 124, 12, C("F7F3E6"));
            // Deep cobalt navy inner frame
            DrawRoundedRect(rug, 18, 14, 204, 112, 8, C("1E3A5F"));
            // Rich terracotta ground
            DrawRoundedRect(rug, 24, 20, 192, 100, 6, C("C85A32"));
            // Center gold & turquoise Kelim diamond medallions
            for (int i = 0; i < 3; i++)
            {
                int cx = 60 + i * 60;
                int cy = 70;
                // Outer gold diamond
                DrawEllipse(rug, cx, cy, 24, 34, C("EAB308"));
                // Teal inner diamond
                DrawEllipse(rug, cx, cy, 16, 24, C("0F766E"));
                // White center star
                DrawCircle(rug, cx, cy, 6, C("FDFBF7"));
                DrawCircle(rug, cx, cy, 3, C("C85A32"));
            }
            // Geometric zigzag tooth border
            for (int x = 28; x < 212; x += 12)
            {
                DrawCircle(rug, x, 24, 3, C("F7F3E6"));
                DrawCircle(rug, x, 116, 3, C("F7F3E6"));
            }
            SaveTexture(rug, Folder + "/Furniture_Rug.png");
        }

        private static void CreateApplianceSprites()
        {
            // 1. TELEVISION (ON & OFF)
            int tvW = 144, tvH = 96;
            // TV OFF
            var tvOff = new Texture2D(tvW, tvH, TextureFormat.RGBA32, false);
            Clear(tvOff, Color.clear);
            DrawRoundedRect(tvOff, 12, 8, 120, 80, 10, C("18242A")); // Bezel
            DrawRoundedRect(tvOff, 18, 14, 108, 68, 6, C("263740")); // Screen OFF (dark)
            // Reflection line
            DrawLine(tvOff, 24, 74, 90, 74, new Color(1, 1, 1, 0.15f), 2);
            // Power LED OFF (dim red)
            DrawCircle(tvOff, 122, 12, 3, C("7A2525"));
            SaveTexture(tvOff, Folder + "/Appliance_TV_Off.png");

            // TV ON
            var tvOn = new Texture2D(tvW, tvH, TextureFormat.RGBA32, false);
            Clear(tvOn, Color.clear);
            DrawRoundedRect(tvOn, 12, 8, 120, 80, 10, C("18242A")); // Bezel
            DrawRoundedRect(tvOn, 18, 14, 108, 68, 6, C("45B5B0")); // Glowing screen background
            // Screen scene (Sky, Sun, Mountains, Wind Turbine)
            DrawRect(tvOn, 18, 14, 108, 28, C("349E5D")); // Grass
            DrawCircle(tvOn, 100, 62, 10, C("FBD24D")); // Sun
            DrawRoundedRect(tvOn, 30, 24, 12, 35, 2, Color.white); // Wind turbine tower
            DrawCircle(tvOn, 36, 59, 4, Color.white);
            // Power LED ON (Bright glowing green)
            DrawCircle(tvOn, 122, 12, 3, C("38EF7D"));
            SaveTexture(tvOn, Folder + "/Appliance_TV_On.png");

            // 2. CEILING / WALL LAMP (ON & OFF)
            int lpW = 88, lpH = 96;
            // LAMP OFF
            var lpOff = new Texture2D(lpW, lpH, TextureFormat.RGBA32, false);
            Clear(lpOff, Color.clear);
            DrawRect(lpOff, 42, 68, 4, 28, C("1E2E35")); // Cord / mount
            DrawRoundedRect(lpOff, 20, 36, 48, 34, 10, C("8E9DA3")); // Shade
            DrawEllipse(lpOff, 44, 34, 18, 8, C("B2BEBF")); // Bulb rim
            DrawCircle(lpOff, 44, 28, 10, C("98A3A5")); // Dark bulb
            SaveTexture(lpOff, Folder + "/Appliance_Lamp_Off.png");

            // LAMP ON
            var lpOn = new Texture2D(lpW, lpH, TextureFormat.RGBA32, false);
            Clear(lpOn, Color.clear);
            // Warm light aura / cone
            DrawEllipse(lpOn, 44, 22, 38, 20, new Color(1f, 0.88f, 0.45f, 0.45f));
            DrawRect(lpOn, 42, 68, 4, 28, C("1E2E35")); // Cord
            DrawRoundedRect(lpOn, 20, 36, 48, 34, 10, C("2E7D5B")); // Vibrant green shade
            DrawEllipse(lpOn, 44, 34, 18, 8, C("FFE682"));
            DrawCircle(lpOn, 44, 28, 11, C("FFF2AA")); // Glowing bulb
            SaveTexture(lpOn, Folder + "/Appliance_Lamp_On.png");

            // 3. ELECTRIC FAN (separate housing and rotating blades)
            int fanSize = 96;
            var fanBase = new Texture2D(fanSize, fanSize, TextureFormat.RGBA32, false);
            Clear(fanBase, Color.clear);
            DrawEllipse(fanBase, 48, 8, 31, 6, new Color(0, 0, 0, 0.24f));
            DrawEllipse(fanBase, 48, 12, 26, 7, C("183942"));
            DrawEllipse(fanBase, 48, 14, 21, 4, C("326F73"));
            DrawRoundedRect(fanBase, 44, 15, 8, 34, 3, C("244D57"));
            DrawRect(fanBase, 47, 18, 2, 29, C("76B9AD"));
            DrawRoundedRect(fanBase, 37, 42, 22, 10, 4, C("174047"));
            DrawCircle(fanBase, 48, 60, 34, C("183A42"));
            DrawCircle(fanBase, 48, 60, 30, C("65B3AC"));
            DrawCircle(fanBase, 48, 60, 27, C("E7F2E7"));
            DrawCircle(fanBase, 48, 60, 24, C("D4EAE4"));
            // Fine spokes make the safety cage visible without obscuring the blades.
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                int x = Mathf.RoundToInt(48 + Mathf.Cos(angle) * 25);
                int y = Mathf.RoundToInt(60 + Mathf.Sin(angle) * 25);
                DrawLine(fanBase, 48, 60, x, y, new Color(0.25f, 0.52f, 0.52f, 0.42f), 1);
            }
            DrawCircle(fanBase, 48, 60, 6, C("315F62"));
            SaveTexture(fanBase, Folder + "/Appliance_Fan_Base.png");

            // Four swept blades remain a separate sprite so the existing animation works.
            var fanBlades = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            Clear(fanBlades, Color.clear);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                DrawSweptFanBlade(fanBlades, angle);
            }
            DrawCircle(fanBlades, 32, 32, 8, C("12464A"));
            DrawCircle(fanBlades, 32, 32, 6, C("F0C660"));
            DrawCircle(fanBlades, 30, 34, 2, C("FFF1AE"));
            SaveTexture(fanBlades, Folder + "/Appliance_Fan_Blades.png");

            // 4. AIR CONDITIONER (ON & OFF)
            int acW = 160, acH = 64;
            // AC OFF
            var acOff = new Texture2D(acW, acH, TextureFormat.RGBA32, false);
            Clear(acOff, Color.clear);
            DrawRoundedRect(acOff, 8, 8, 144, 48, 10, C("ECEFEF")); // Body
            DrawRoundedRect(acOff, 14, 12, 132, 12, 4, C("98A9AE")); // Vent slat closed
            DrawCircle(acOff, 134, 38, 4, C("B0B8BB")); // LED OFF
            SaveTexture(acOff, Folder + "/Appliance_AC_Off.png");

            // AC ON
            var acOn = new Texture2D(acW, acH, TextureFormat.RGBA32, false);
            Clear(acOn, Color.clear);
            DrawRoundedRect(acOn, 8, 8, 144, 48, 10, C("FFFFFF")); // Clean glossy white
            DrawRoundedRect(acOn, 14, 10, 132, 14, 4, C("56818C")); // Vent slat open
            // Cool cyan breeze waves below vent
            DrawRoundedRect(acOn, 20, 2, 34, 4, 2, C("74D4F0"));
            DrawRoundedRect(acOn, 64, 2, 40, 4, 2, C("74D4F0"));
            DrawRoundedRect(acOn, 112, 2, 30, 4, 2, C("74D4F0"));
            // Glowing Digital Temperature Display "18°C"
            DrawRoundedRect(acOn, 116, 32, 28, 14, 3, C("152E38"));
            DrawCircle(acOn, 136, 39, 3, C("38EF7D")); // Green status light
            SaveTexture(acOn, Folder + "/Appliance_AC_On.png");
        }

        private static void CreateKitchenSprites()
        {
            // 1. KITCHEN FLOOR (Diagonal / checkered ceramic tile)
            int fSize = 128;
            var floor = new Texture2D(fSize, fSize, TextureFormat.RGBA32, false);
            var colA = C("E2D6C5");
            var colB = C("D4C4B0");
            var grout = C("9E8876");

            for (int y = 0; y < fSize; y++)
            {
                for (int x = 0; x < fSize; x++)
                {
                    bool isGrout = (x % 32 == 0) || (y % 32 == 0);
                    if (isGrout)
                        floor.SetPixel(x, y, grout);
                    else
                    {
                        bool isTileA = ((x / 32) + (y / 32)) % 2 == 0;
                        float noise = ((x * 19 + y * 23) % 17) / 220f;
                        Color c = isTileA ? colA : colB;
                        floor.SetPixel(x, y, Color.Lerp(c, grout, noise));
                    }
                }
            }
            floor.Apply();
            SaveTexture(floor, Folder + "/Floor_Kitchen.png");

            // 2. KITCHEN COUNTER (Base Cabinet)
            int cw = 160, ch = 64;
            var counter = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            Clear(counter, Color.clear);
            DrawRoundedRect(counter, 4, 2, 152, 58, 6, new Color(0, 0, 0, 0.25f)); // shadow
            DrawRoundedRect(counter, 6, 6, 148, 52, 6, C("244049")); // dark teal cabinet base
            // Two cabinet doors with panels
            DrawRoundedRect(counter, 10, 8, 66, 42, 4, C("2D4F5A"));
            DrawRoundedRect(counter, 84, 8, 66, 42, 4, C("2D4F5A"));
            // Door bevel outlines
            DrawRoundedRectOutline(counter, 14, 12, 58, 34, 3, C("1E363E"), 2);
            DrawRoundedRectOutline(counter, 88, 12, 58, 34, 3, C("1E363E"), 2);
            // Chrome handles
            DrawRoundedRect(counter, 68, 20, 5, 18, 2, C("E0E8EC"));
            DrawRoundedRect(counter, 87, 20, 5, 18, 2, C("E0E8EC"));
            // Polished ivory worktop on top
            DrawRoundedRect(counter, 4, 46, 152, 16, 4, C("F2F6F8"));
            DrawRect(counter, 4, 46, 152, 3, C("D5DEE2")); // edge trim
            SaveTexture(counter, Folder + "/Kitchen_Counter.png");

            // 3. KITCHEN SINK (Counter section with double sink + faucet)
            int skW = 128, skH = 64;
            var sink = new Texture2D(skW, skH, TextureFormat.RGBA32, false);
            Clear(sink, Color.clear);
            DrawRoundedRect(sink, 4, 2, 120, 58, 6, new Color(0, 0, 0, 0.25f)); // shadow
            DrawRoundedRect(sink, 6, 6, 116, 52, 6, C("244049")); // cabinet base
            DrawRoundedRect(sink, 4, 46, 120, 16, 4, C("F2F6F8")); // countertop
            // Double sink basin (undermount stainless steel)
            DrawRoundedRect(sink, 14, 14, 46, 38, 6, C("7F949E"));
            DrawRoundedRect(sink, 16, 16, 42, 34, 4, C("A2B4BC"));
            DrawCircle(sink, 37, 33, 4, C("5B6E77")); // Left drain
            DrawRoundedRect(sink, 68, 14, 46, 38, 6, C("7F949E"));
            DrawRoundedRect(sink, 70, 16, 42, 34, 4, C("A2B4BC"));
            DrawCircle(sink, 91, 33, 4, C("5B6E77")); // Right drain
            // Curved swan-neck chrome faucet
            DrawCircle(sink, 64, 44, 5, C("E0E8EC"));
            DrawRect(sink, 62, 44, 4, 16, C("E0E8EC"));
            DrawArc(sink, 64, 58, 8, 6, 3, C("E0E8EC"));
            SaveTexture(sink, Folder + "/Kitchen_Sink.png");

            // 4. KITCHEN WALL CABINETS
            int wcbW = 160, wcbH = 56;
            var wallCb = new Texture2D(wcbW, wcbH, TextureFormat.RGBA32, false);
            Clear(wallCb, Color.clear);
            DrawRoundedRect(wallCb, 4, 2, 152, 52, 6, new Color(0, 0, 0, 0.22f)); // shadow
            DrawRoundedRect(wallCb, 6, 6, 148, 48, 4, C("2D4F5A")); // cabinet body
            // 3 doors with frosted glass insets
            for (int i = 0; i < 3; i++)
            {
                int dx = 10 + i * 48;
                DrawRoundedRect(wallCb, dx, 10, 44, 40, 3, C("223E47"));
                DrawRoundedRect(wallCb, dx + 4, 14, 36, 32, 2, C("7FA3AF"));
                DrawCircle(wallCb, dx + 38, 26, 3, C("E0E8EC")); // knob
            }
            // Under-cabinet warm light trim
            DrawRect(wallCb, 8, 6, 144, 3, C("FDEBB0"));
            SaveTexture(wallCb, Folder + "/Kitchen_Cabinets.png");

            // 5. KITCHEN ISLAND
            int isW = 192, isH = 96;
            var island = new Texture2D(isW, isH, TextureFormat.RGBA32, false);
            Clear(island, Color.clear);
            DrawRoundedRect(island, 8, 4, 176, 84, 18, new Color(0, 0, 0, 0.25f)); // shadow
            DrawRoundedRect(island, 12, 10, 168, 76, 14, C("244049")); // island body
            // Storage panels on front
            DrawRoundedRect(island, 20, 16, 44, 44, 6, C("1E363E"));
            DrawRoundedRect(island, 74, 16, 44, 44, 6, C("1E363E"));
            DrawRoundedRect(island, 128, 16, 44, 44, 6, C("1E363E"));
            // Marble worktop
            DrawRoundedRect(island, 10, 48, 172, 44, 10, C("F4F7F8"));
            DrawRoundedRectOutline(island, 10, 48, 172, 44, 10, C("D8E2E6"), 2);
            // Cutting board on left
            DrawRoundedRect(island, 30, 56, 38, 26, 4, C("C69460"));
            DrawCircle(island, 49, 69, 6, C("E8453C")); // Tomato / apple
            DrawCircle(island, 51, 71, 2, Color.white);
            // Fruit bowl in center
            DrawEllipse(island, 100, 70, 24, 12, C("FFFFFF"));
            DrawCircle(island, 94, 72, 6, C("F5C542")); // Lemon
            DrawCircle(island, 106, 73, 7, C("F27E35")); // Orange
            DrawCircle(island, 100, 75, 5, C("79C343")); // Lime
            SaveTexture(island, Folder + "/Kitchen_Island.png");

            // 6. KITCHEN MAT
            int matW = 128, matH = 48;
            var mat = new Texture2D(matW, matH, TextureFormat.RGBA32, false);
            Clear(mat, Color.clear);
            DrawRoundedRect(mat, 4, 2, 120, 42, 12, new Color(0, 0, 0, 0.15f));
            DrawRoundedRect(mat, 6, 5, 116, 38, 10, C("3C5B66"));
            DrawRoundedRect(mat, 12, 10, 104, 28, 6, C("4C707C"));
            for (int i = 0; i < 5; i++)
            {
                DrawCircle(mat, 26 + i * 19, 24, 5, C("E2ECF0"));
            }
            SaveTexture(mat, Folder + "/Kitchen_Mat.png");

            // 7. APPLIANCE: MICROWAVE (ON & OFF)
            int mwW = 96, mwH = 64;
            // Microwave OFF
            var mwOff = new Texture2D(mwW, mwH, TextureFormat.RGBA32, false);
            Clear(mwOff, Color.clear);
            DrawRoundedRect(mwOff, 6, 4, 84, 54, 8, new Color(0, 0, 0, 0.25f)); // shadow
            DrawRoundedRect(mwOff, 8, 8, 80, 48, 6, C("2B383E")); // chassis
            DrawRoundedRect(mwOff, 12, 12, 52, 40, 4, C("182226")); // dark door glass
            DrawRoundedRect(mwOff, 68, 12, 16, 40, 3, C("212C32")); // control panel
            DrawRoundedRect(mwOff, 70, 38, 12, 10, 2, C("151D21")); // display OFF
            DrawCircle(mwOff, 76, 26, 4, C("4B5D65")); // dial knob
            SaveTexture(mwOff, Folder + "/Appliance_Microwave_Off.png");

            // Microwave ON
            var mwOn = new Texture2D(mwW, mwH, TextureFormat.RGBA32, false);
            Clear(mwOn, Color.clear);
            DrawRoundedRect(mwOn, 6, 4, 84, 54, 8, new Color(0, 0, 0, 0.25f)); // shadow
            DrawRoundedRect(mwOn, 8, 8, 80, 48, 6, C("2B383E")); // chassis
            // Glowing warm interior
            DrawRoundedRect(mwOn, 12, 12, 52, 40, 4, C("FDE8A4")); // interior glow
            DrawEllipse(mwOn, 38, 22, 18, 6, C("E5C77A")); // rotating glass plate
            DrawRoundedRect(mwOn, 30, 24, 16, 10, 3, C("E66138")); // food bowl
            DrawRoundedRect(mwOn, 68, 12, 16, 40, 3, C("212C32")); // control panel
            // Glowing digital timer (01:30)
            DrawRoundedRect(mwOn, 70, 38, 12, 10, 2, C("0F2826"));
            DrawCircle(mwOn, 73, 43, 2, C("38EF7D")); // Green digit dots
            DrawCircle(mwOn, 79, 43, 2, C("38EF7D"));
            DrawCircle(mwOn, 76, 26, 4, C("E0E8EC")); // knob
            DrawCircle(mwOn, 76, 16, 2, C("38EF7D")); // active LED
            SaveTexture(mwOn, Folder + "/Appliance_Microwave_On.png");

            // 8. APPLIANCE: OVEN / RANGE (ON & OFF)
            int ovW = 112, ovH = 112;
            // Oven OFF
            var ovOff = new Texture2D(ovW, ovH, TextureFormat.RGBA32, false);
            Clear(ovOff, Color.clear);
            DrawRoundedRect(ovOff, 8, 4, 96, 102, 10, new Color(0, 0, 0, 0.25f));
            DrawRoundedRect(ovOff, 12, 8, 88, 96, 8, C("2A383F")); // range body
            // Stovetop coils on top (cold black)
            DrawEllipse(ovOff, 32, 88, 14, 8, C("182328"));
            DrawEllipse(ovOff, 80, 88, 14, 8, C("182328"));
            DrawEllipse(ovOff, 32, 74, 12, 7, C("182328"));
            DrawEllipse(ovOff, 80, 74, 12, 7, C("182328"));
            // Oven door
            DrawRoundedRect(ovOff, 16, 14, 80, 52, 6, C("1D282D"));
            DrawRoundedRect(ovOff, 22, 20, 68, 38, 4, C("141E22")); // dark glass window
            DrawRect(ovOff, 30, 54, 52, 4, C("CBD5D9")); // handle
            SaveTexture(ovOff, Folder + "/Appliance_Oven_Off.png");

            // Oven ON
            var ovOn = new Texture2D(ovW, ovH, TextureFormat.RGBA32, false);
            Clear(ovOn, Color.clear);
            DrawRoundedRect(ovOn, 8, 4, 96, 102, 10, new Color(0, 0, 0, 0.25f));
            DrawRoundedRect(ovOn, 12, 8, 88, 96, 8, C("2A383F")); // range body
            // Glowing hot red/orange burners on top
            DrawEllipse(ovOn, 32, 88, 14, 8, C("FF4A22"));
            DrawEllipse(ovOn, 32, 88, 10, 5, C("FFA834"));
            DrawEllipse(ovOn, 80, 88, 14, 8, C("182328"));
            DrawEllipse(ovOn, 32, 74, 12, 7, C("182328"));
            DrawEllipse(ovOn, 80, 74, 12, 7, C("FF4A22"));
            DrawEllipse(ovOn, 80, 74, 8, 4, C("FFA834"));
            // Fiery warm oven interior
            DrawRoundedRect(ovOn, 16, 14, 80, 52, 6, C("1D282D"));
            DrawRoundedRect(ovOn, 22, 20, 68, 38, 4, C("FFA033")); // glowing window
            DrawRect(ovOn, 26, 32, 60, 4, C("E64A19")); // heating rack / tray
            DrawRect(ovOn, 30, 54, 52, 4, C("CBD5D9")); // handle
            DrawCircle(ovOn, 94, 62, 3, C("FF2A2A")); // red heat warning light
            SaveTexture(ovOn, Folder + "/Appliance_Oven_On.png");

            // 9. APPLIANCE: KITCHEN PENDANT LAMP (ON & OFF)
            int klW = 88, klH = 96;
            // Kitchen Lamp OFF
            var klOff = new Texture2D(klW, klH, TextureFormat.RGBA32, false);
            Clear(klOff, Color.clear);
            DrawRect(klOff, 42, 68, 4, 28, C("18242A")); // chain / cord
            DrawRoundedRect(klOff, 18, 36, 52, 34, 10, C("385058")); // dark teal-metal shade
            DrawEllipse(klOff, 44, 34, 20, 8, C("24363C")); // shade rim
            DrawCircle(klOff, 44, 28, 10, C("8C9CA1")); // unlit bulb
            SaveTexture(klOff, Folder + "/Appliance_KitchenLamp_Off.png");

            // Kitchen Lamp ON
            var klOn = new Texture2D(klW, klH, TextureFormat.RGBA32, false);
            Clear(klOn, Color.clear);
            // Ambient warm yellow illumination cone
            DrawEllipse(klOn, 44, 20, 40, 20, new Color(1f, 0.9f, 0.45f, 0.45f));
            DrawRect(klOn, 42, 68, 4, 28, C("18242A")); // cord
            DrawRoundedRect(klOn, 18, 36, 52, 34, 10, C("2A7D5C")); // glowing eco-green shade
            DrawEllipse(klOn, 44, 34, 20, 8, C("F9D462")); // golden rim
            DrawCircle(klOn, 44, 28, 12, C("FFF5B5")); // bright glowing bulb
            SaveTexture(klOn, Folder + "/Appliance_KitchenLamp_On.png");

            // 10. APPLIANCE: ELECTRIC KETTLE (ON & OFF)
            int ktW = 64, ktH = 64;
            // Kettle OFF
            var ktOff = new Texture2D(ktW, ktH, TextureFormat.RGBA32, false);
            Clear(ktOff, Color.clear);
            DrawEllipse(ktOff, 32, 10, 24, 6, new Color(0, 0, 0, 0.22f)); // shadow
            DrawRoundedRect(ktOff, 16, 10, 32, 8, 3, C("25343B")); // 360 base
            DrawRoundedRect(ktOff, 18, 16, 28, 38, 8, C("CCD8DC")); // stainless steel body
            DrawArc(ktOff, 46, 35, 10, 16, 4, C("25343B")); // handle
            DrawRoundedRect(ktOff, 12, 42, 10, 8, 3, C("CCD8DC")); // spout
            DrawRoundedRect(ktOff, 20, 50, 24, 6, 3, C("25343B")); // lid
            DrawRect(ktOff, 28, 22, 6, 20, C("7F9AA4")); // water level window (dark)
            SaveTexture(ktOff, Folder + "/Appliance_Kettle_Off.png");

            // Kettle ON
            var ktOn = new Texture2D(ktW, ktH, TextureFormat.RGBA32, false);
            Clear(ktOn, Color.clear);
            DrawEllipse(ktOn, 32, 10, 24, 6, new Color(0, 0, 0, 0.22f)); // shadow
            DrawRoundedRect(ktOn, 16, 10, 32, 8, 3, C("25343B")); // base
            DrawRoundedRect(ktOn, 18, 16, 28, 38, 8, C("E4EDF0")); // body
            DrawArc(ktOn, 46, 35, 10, 16, 4, C("25343B")); // handle
            DrawRoundedRect(ktOn, 12, 42, 10, 8, 3, C("E4EDF0")); // spout
            DrawRoundedRect(ktOn, 20, 50, 24, 6, 3, C("25343B")); // lid
            // Glowing blue illuminated water window
            DrawRect(ktOn, 28, 22, 6, 20, C("38B2EF"));
            // Red power rocker switch glowing
            DrawCircle(ktOn, 46, 18, 3, C("FF3838"));
            // Cartoon steam puffs from spout
            DrawCircle(ktOn, 8, 52, 4, new Color(1f, 1f, 1f, 0.75f));
            DrawCircle(ktOn, 12, 59, 5, new Color(1f, 1f, 1f, 0.6f));
            SaveTexture(ktOn, Folder + "/Appliance_Kettle_On.png");

            // 11. APPLIANCE: REFRIGERATOR (ON & OFF) — MUST REMAIN ON!
            int frW = 112, frH = 160;
            // Refrigerator ON (Healthy, cold, normal)
            var frOn = new Texture2D(frW, frH, TextureFormat.RGBA32, false);
            Clear(frOn, Color.clear);
            DrawRoundedRect(frOn, 8, 4, 96, 150, 12, new Color(0, 0, 0, 0.28f)); // shadow
            DrawRoundedRect(frOn, 12, 8, 88, 144, 10, C("E4ECF0")); // double-door fridge body
            // Top Freezer Door
            DrawRoundedRect(frOn, 14, 92, 84, 56, 6, C("F2F7F9"));
            DrawRoundedRectOutline(frOn, 14, 92, 84, 56, 6, C("CCD6DC"), 2);
            // Bottom Refrigerator Door
            DrawRoundedRect(frOn, 14, 14, 84, 74, 6, C("F2F7F9"));
            DrawRoundedRectOutline(frOn, 14, 14, 84, 74, 6, C("CCD6DC"), 2);
            // Vertical brushed handles
            DrawRoundedRect(frOn, 18, 96, 5, 38, 2, C("657C87"));
            DrawRoundedRect(frOn, 18, 38, 5, 44, 2, C("657C87"));
            // Glowing Green Digital LED Display "3°C / -18°C"
            DrawRoundedRect(frOn, 42, 114, 38, 16, 3, C("152E35"));
            DrawCircle(frOn, 50, 122, 2, C("38EF7D")); // Green status lights
            DrawCircle(frOn, 60, 122, 2, C("38EF7D"));
            DrawCircle(frOn, 70, 122, 2, C("38EF7D"));
            // Safe food indicator badge (Green heart/leaf)
            DrawCircle(frOn, 84, 24, 7, C("2AA86E"));
            SaveTexture(frOn, Folder + "/Appliance_Fridge_On.png");

            // Refrigerator OFF (SPOILING / PENALTY WARNING)
            var frOff = new Texture2D(frW, frH, TextureFormat.RGBA32, false);
            Clear(frOff, Color.clear);
            DrawRoundedRect(frOff, 8, 4, 96, 150, 12, new Color(0, 0, 0, 0.28f)); // shadow
            DrawRoundedRect(frOff, 12, 8, 88, 144, 10, C("98A4AB")); // dimmed dark body
            // Top Freezer Door (Dim)
            DrawRoundedRect(frOff, 14, 92, 84, 56, 6, C("A8B4BB"));
            DrawRoundedRectOutline(frOff, 14, 92, 84, 56, 6, C("7B8991"), 2);
            // Bottom Refrigerator Door (Dim)
            DrawRoundedRect(frOff, 14, 14, 84, 74, 6, C("A8B4BB"));
            DrawRoundedRectOutline(frOff, 14, 14, 84, 74, 6, C("7B8991"), 2);
            // Handles
            DrawRoundedRect(frOff, 18, 96, 5, 38, 2, C("495961"));
            DrawRoundedRect(frOff, 18, 38, 5, 44, 2, C("495961"));
            // Dark display
            DrawRoundedRect(frOff, 42, 114, 38, 16, 3, C("1E2629"));
            // BLINKING RED WARNING BADGE (Exclamation Mark)
            DrawCircle(frOff, 61, 52, 18, C("E63939")); // Red alert circle
            DrawCircle(frOff, 61, 52, 15, Color.white);
            DrawCircle(frOff, 61, 52, 13, C("E63939"));
            DrawRect(frOff, 59, 52, 4, 9, Color.white); // Exclamation mark
            DrawCircle(frOff, 61, 46, 2, Color.white);
            SaveTexture(frOff, Folder + "/Appliance_Fridge_Off.png");
        }

        private static void CreatePromptSprite()
        {
            int pw = 160, ph = 48;
            var prompt = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
            Clear(prompt, Color.clear);
            // Drop shadow
            DrawRoundedRect(prompt, 6, 2, 148, 40, 16, new Color(0, 0, 0, 0.35f));
            // Dark teal pill body
            DrawRoundedRect(prompt, 8, 6, 144, 38, 16, C("102F3B"));
            // Border outline
            DrawRoundedRectOutline(prompt, 8, 6, 144, 38, 16, C("38EF7D"), 2);
            // Key badge [E] on left
            DrawRoundedRect(prompt, 14, 11, 28, 28, 7, C("38EF7D"));
            DrawRoundedRect(prompt, 16, 13, 24, 24, 5, C("102F3B"));
            SaveTexture(prompt, Folder + "/Prompt_Badge.png");
        }

        private static void CreateBedroomSprites()
        {
            // 1. FLOOR: Warm Oak Wood Parquet / Plank Flooring (128x128)
            int flW = 128, flH = 128;
            var floor = new Texture2D(flW, flH, TextureFormat.RGBA32, false);
            var plankA = C("D8B68C");
            var plankB = C("CEAA7E");
            var plankSeam = C("8B6846");
            for (int y = 0; y < flH; y++)
            {
                int plankRow = y / 32;
                bool isHSeam = (y % 32 == 0);
                for (int x = 0; x < flW; x++)
                {
                    int xOffset = (plankRow % 2 == 0) ? 0 : 32;
                    bool isVSeam = ((x + xOffset) % 64 == 0);
                    if (isHSeam || isVSeam)
                    {
                        floor.SetPixel(x, y, plankSeam);
                    }
                    else
                    {
                        bool alt = ((x + xOffset) / 64 + plankRow) % 2 == 0;
                        float grain = ((x * 13 + y * 29) % 19) / 220f;
                        Color c = alt ? plankA : plankB;
                        floor.SetPixel(x, y, Color.Lerp(c, plankSeam, grain));
                    }
                }
            }
            floor.Apply();
            SaveTexture(floor, Folder + "/Floor_Bedroom.png");

            // 2. FURNITURE: BED (140x180)
            int bW = 140, bH = 180;
            var bed = new Texture2D(bW, bH, TextureFormat.RGBA32, false);
            Clear(bed, Color.clear);
            // Drop shadow
            DrawRoundedRect(bed, 6, 2, 128, 172, 10, new Color(0, 0, 0, 0.28f));
            // Bed frame / wooden border (warm walnut)
            DrawRoundedRect(bed, 10, 6, 120, 168, 8, C("4A2E1B"));
            // Tall Headboard at top
            DrawRoundedRect(bed, 10, 150, 120, 24, 6, C("3D2413"));
            DrawRoundedRect(bed, 14, 154, 112, 16, 4, C("5A3822"));
            // Mattress surface / white fitted sheet
            DrawRoundedRect(bed, 16, 12, 108, 142, 6, C("ECEEF2"));
            // Two fluffy pillows at top
            DrawRoundedRect(bed, 22, 114, 44, 28, 6, C("FFFFFF"));
            DrawRoundedRectOutline(bed, 22, 114, 44, 28, 6, C("D5DBE1"), 2);
            DrawRoundedRect(bed, 74, 114, 44, 28, 6, C("FFFFFF"));
            DrawRoundedRectOutline(bed, 74, 114, 44, 28, 6, C("D5DBE1"), 2);
            // Cozy duvet / quilt (rich teal & geometric pattern)
            DrawRoundedRect(bed, 16, 12, 108, 102, 6, C("1B4654"));
            // Duvet folded top hem (lighter tone)
            DrawRoundedRect(bed, 16, 100, 108, 16, 4, C("2B6375"));
            // Geometric decorative duvet stripe
            DrawRect(bed, 16, 46, 108, 8, C("E5B042"));
            DrawRoundedRectOutline(bed, 16, 12, 108, 102, 6, C("153641"), 2);
            SaveTexture(bed, Folder + "/Furniture_Bed.png");

            // 3. FURNITURE: WARDROBE / CLOSET (120x160)
            int wdW = 120, wdH = 160;
            var wardrobe = new Texture2D(wdW, wdH, TextureFormat.RGBA32, false);
            Clear(wardrobe, Color.clear);
            DrawRoundedRect(wardrobe, 6, 2, 108, 154, 8, new Color(0, 0, 0, 0.28f));
            DrawRoundedRect(wardrobe, 10, 6, 100, 148, 6, C("4A2E1B")); // wood frame
            // Left & Right doors
            DrawRoundedRect(wardrobe, 14, 14, 44, 134, 4, C("5C3A23"));
            DrawRoundedRectOutline(wardrobe, 18, 20, 36, 122, 3, C("3D2413"), 2);
            DrawRoundedRect(wardrobe, 62, 14, 44, 134, 4, C("5C3A23"));
            DrawRoundedRectOutline(wardrobe, 66, 20, 36, 122, 3, C("3D2413"), 2);
            // Long elegant vertical brass handles
            DrawRoundedRect(wardrobe, 54, 68, 4, 30, 2, C("E5C058"));
            DrawRoundedRect(wardrobe, 62, 68, 4, 30, 2, C("E5C058"));
            // Crown moulding header
            DrawRoundedRect(wardrobe, 8, 150, 104, 8, 3, C("38200F"));
            SaveTexture(wardrobe, Folder + "/Furniture_Wardrobe.png");

            // 4. FURNITURE: DESK (140x70)
            int dkW = 140, dkH = 70;
            var desk = new Texture2D(dkW, dkH, TextureFormat.RGBA32, false);
            Clear(desk, Color.clear);
            DrawRoundedRect(desk, 4, 2, 132, 64, 6, new Color(0, 0, 0, 0.25f));
            DrawRoundedRect(desk, 8, 6, 124, 58, 4, C("3F4D54")); // desk frame
            // Warm wooden top
            DrawRoundedRect(desk, 6, 44, 128, 22, 4, C("D2A575"));
            DrawRect(desk, 6, 44, 128, 4, C("B28557"));
            // Right side drawer unit
            DrawRoundedRect(desk, 86, 8, 42, 36, 3, C("2A353A"));
            DrawRoundedRect(desk, 90, 28, 34, 14, 2, C("36444B"));
            DrawRoundedRect(desk, 90, 10, 34, 14, 2, C("36444B"));
            DrawRect(desk, 102, 34, 10, 2, C("E0E8EC")); // drawer handles
            DrawRect(desk, 102, 16, 10, 2, C("E0E8EC"));
            // Left sturdy legs
            DrawRect(desk, 12, 8, 8, 36, C("2A353A"));
            SaveTexture(desk, Folder + "/Furniture_Desk.png");

            // 5. FURNITURE: CHAIR (64x64)
            int chW = 64, chH = 64;
            var chair = new Texture2D(chW, chH, TextureFormat.RGBA32, false);
            Clear(chair, Color.clear);
            DrawEllipse(chair, 32, 12, 18, 6, new Color(0, 0, 0, 0.22f)); // shadow
            // Swivel base legs (star)
            DrawLine(chair, 32, 18, 18, 12, C("2A3338"), 3);
            DrawLine(chair, 32, 18, 46, 12, C("2A3338"), 3);
            DrawLine(chair, 32, 18, 32, 26, C("2A3338"), 3);
            // Padded seat cushion (soft teal)
            DrawRoundedRect(chair, 14, 20, 36, 26, 6, C("205A6B"));
            // Curved backrest
            DrawRoundedRect(chair, 16, 40, 32, 18, 6, C("154452"));
            SaveTexture(chair, Folder + "/Furniture_Chair.png");

            // 6. FURNITURE: NIGHTSTAND / BEDSIDE TABLE (64x64)
            int nsW = 64, nsH = 64;
            var nightstand = new Texture2D(nsW, nsH, TextureFormat.RGBA32, false);
            Clear(nightstand, Color.clear);
            DrawRoundedRect(nightstand, 4, 2, 56, 58, 6, new Color(0, 0, 0, 0.25f));
            DrawRoundedRect(nightstand, 8, 6, 48, 52, 4, C("4A2E1B")); // frame
            DrawRoundedRect(nightstand, 6, 46, 52, 14, 3, C("5C3A23")); // tabletop
            // Single drawer with brass knob
            DrawRoundedRect(nightstand, 12, 28, 40, 16, 2, C("3D2413"));
            DrawCircle(nightstand, 32, 36, 3, C("E5C058"));
            // Open shelf with tiny decorative book
            DrawRoundedRect(nightstand, 12, 10, 40, 14, 2, C("3D2413"));
            DrawRect(nightstand, 16, 12, 16, 8, C("2A6680"));
            SaveTexture(nightstand, Folder + "/Furniture_Nightstand.png");

            // 7. FURNITURE: WINDOW WITH CURTAINS (140x80)
            int winW = 140, winH = 80;
            var window = new Texture2D(winW, winH, TextureFormat.RGBA32, false);
            Clear(window, Color.clear);
            DrawRoundedRect(window, 6, 4, 128, 72, 6, new Color(0, 0, 0, 0.25f));
            // Window frame
            DrawRoundedRect(window, 10, 8, 120, 66, 4, C("E8ECEF"));
            // Deep blue night sky outside
            DrawRoundedRect(window, 16, 14, 108, 54, 3, C("0F1B2B"));
            // Moon & stars outside
            DrawCircle(window, 34, 52, 7, C("FFE699"));
            DrawCircle(window, 37, 54, 6, C("0F1B2B")); // moon crescent
            DrawCircle(window, 62, 56, 2, C("FFFFFF"));
            DrawCircle(window, 88, 48, 2, C("FFFFFF"));
            DrawCircle(window, 104, 58, 1, C("FFFFFF"));
            // Wooden mullion cross
            DrawRect(window, 68, 14, 4, 54, C("E8ECEF"));
            DrawRect(window, 16, 40, 108, 4, C("E8ECEF"));
            // Side drapes / curtains (cozy deep navy / plum)
            DrawRoundedRect(window, 10, 8, 24, 68, 4, C("22364A"));
            DrawRoundedRect(window, 106, 8, 24, 68, 4, C("22364A"));
            // Curtain rod
            DrawRect(window, 6, 74, 128, 4, C("D4AF37"));
            DrawCircle(window, 6, 76, 4, C("D4AF37"));
            DrawCircle(window, 134, 76, 4, C("D4AF37"));
            SaveTexture(window, Folder + "/Furniture_Window.png");

            // 8. FURNITURE: BEDROOM RUG (180x120)
            int rgW = 180, rgH = 120;
            var rug = new Texture2D(rgW, rgH, TextureFormat.RGBA32, false);
            Clear(rug, Color.clear);
            DrawRoundedRect(rug, 4, 2, 172, 114, 14, new Color(0, 0, 0, 0.18f));
            DrawRoundedRect(rug, 8, 6, 164, 108, 12, C("E8DEC8")); // warm oatmeal base
            DrawRoundedRect(rug, 16, 14, 148, 92, 8, C("D9CBAC"));
            // Nordic geometric diamond pattern
            for (int i = 0; i < 4; i++)
            {
                int cx = 40 + i * 34;
                DrawLine(rug, cx, 60, cx + 14, 76, C("4C6873"), 2);
                DrawLine(rug, cx + 14, 76, cx + 28, 60, C("4C6873"), 2);
                DrawLine(rug, cx + 28, 60, cx + 14, 44, C("4C6873"), 2);
                DrawLine(rug, cx + 14, 44, cx, 60, C("4C6873"), 2);
                DrawCircle(rug, cx + 14, 60, 4, C("C86A45"));
            }
            // Fringes on left & right edges
            for (int y = 14; y < 106; y += 4)
            {
                DrawRect(rug, 4, y, 4, 2, C("CFC1A0"));
                DrawRect(rug, 172, y, 4, 2, C("CFC1A0"));
            }
            SaveTexture(rug, Folder + "/Furniture_BedroomRug.png");

            // 9. FURNITURE: TV STAND / MEDIA CONSOLE (130x50)
            int tvsW = 130, tvsH = 50;
            var tvStand = new Texture2D(tvsW, tvsH, TextureFormat.RGBA32, false);
            Clear(tvStand, Color.clear);
            DrawRoundedRect(tvStand, 4, 2, 122, 44, 6, new Color(0, 0, 0, 0.25f));
            DrawRoundedRect(tvStand, 8, 6, 114, 40, 4, C("4A2E1B"));
            DrawRoundedRect(tvStand, 6, 36, 118, 12, 3, C("5C3A23"));
            // Open media cubbies
            DrawRoundedRect(tvStand, 14, 10, 48, 22, 2, C("2B1A0F"));
            DrawRoundedRect(tvStand, 68, 10, 48, 22, 2, C("2B1A0F"));
            // Gaming console inside left cubby
            DrawRect(tvStand, 20, 12, 36, 6, C("151C22"));
            DrawCircle(tvStand, 50, 15, 1, C("38EF7D"));
            SaveTexture(tvStand, Folder + "/Furniture_BedroomTVStand.png");

            // 10. FURNITURE: CHARGER PEDESTAL STAND (60x50)
            int chgW = 60, chgH = 50;
            var chgStand = new Texture2D(chgW, chgH, TextureFormat.RGBA32, false);
            Clear(chgStand, Color.clear);
            DrawRoundedRect(chgStand, 4, 2, 52, 44, 6, new Color(0, 0, 0, 0.22f));
            DrawRoundedRect(chgStand, 8, 6, 44, 40, 4, C("3E4B52"));
            DrawRoundedRect(chgStand, 6, 36, 48, 10, 3, C("F0F4F6"));
            // Power wall outlet on base
            DrawRoundedRect(chgStand, 20, 14, 20, 16, 2, C("FFFFFF"));
            DrawRect(chgStand, 25, 22, 2, 5, C("202020"));
            DrawRect(chgStand, 33, 22, 2, 5, C("202020"));
            SaveTexture(chgStand, Folder + "/Furniture_ChargerStand.png");

            // ==========================================
            // APPLIANCES (5 Target Devices, ON & OFF)
            // ==========================================

            // DEVICE 1: BEDROOM CEILING LIGHT (80x80)
            int clW = 80, clH = 80;
            // Ceiling Light OFF
            var clOff = new Texture2D(clW, clH, TextureFormat.RGBA32, false);
            Clear(clOff, Color.clear);
            DrawCircle(clOff, 40, 40, 36, new Color(0, 0, 0, 0.15f));
            DrawCircle(clOff, 40, 40, 24, C("3B474D")); // bronze fixture
            DrawCircle(clOff, 40, 40, 18, C("6A7A82")); // frosted dome off
            DrawCircle(clOff, 40, 40, 8, C("445158")); // unlit bulb core
            SaveTexture(clOff, Folder + "/Appliance_BedroomLight_Off.png");

            // Ceiling Light ON
            var clOn = new Texture2D(clW, clH, TextureFormat.RGBA32, false);
            Clear(clOn, Color.clear);
            // Radiant warm light halo
            DrawCircle(clOn, 40, 40, 38, new Color(1f, 0.92f, 0.55f, 0.25f));
            DrawCircle(clOn, 40, 40, 30, new Color(1f, 0.95f, 0.65f, 0.45f));
            DrawCircle(clOn, 40, 40, 22, C("FFF2A6")); // glowing fixture
            DrawCircle(clOn, 40, 40, 14, C("FFFFFF")); // pure brilliant center
            DrawLine(clOn, 40, 8, 40, 72, new Color(1f, 0.95f, 0.7f, 0.75f), 2);
            DrawLine(clOn, 8, 40, 72, 40, new Color(1f, 0.95f, 0.7f, 0.75f), 2);
            SaveTexture(clOn, Folder + "/Appliance_BedroomLight_On.png");

            // DEVICE 2: BEDSIDE LAMP (64x80)
            int blW = 64, blH = 80;
            // Bedside Lamp OFF
            var blOff = new Texture2D(blW, blH, TextureFormat.RGBA32, false);
            Clear(blOff, Color.clear);
            DrawEllipse(blOff, 32, 10, 20, 6, new Color(0, 0, 0, 0.22f));
            DrawRoundedRect(blOff, 24, 8, 16, 6, 2, C("C5A059")); // brass base
            DrawRect(blOff, 30, 14, 4, 24, C("C5A059")); // stem
            // Lamp shade (trapezoid / conical)
            DrawRoundedRect(blOff, 12, 34, 40, 36, 4, C("E4D8C4"));
            DrawRoundedRectOutline(blOff, 12, 34, 40, 36, 4, C("C0B29E"), 2);
            DrawCircle(blOff, 32, 70, 4, C("C5A059")); // top finial
            SaveTexture(blOff, Folder + "/Appliance_BedsideLamp_Off.png");

            // Bedside Lamp ON
            var blOn = new Texture2D(blW, blH, TextureFormat.RGBA32, false);
            Clear(blOn, Color.clear);
            // Downward golden light spread
            DrawEllipse(blOn, 32, 8, 28, 8, new Color(1f, 0.9f, 0.5f, 0.45f));
            DrawRoundedRect(blOn, 24, 8, 16, 6, 2, C("C5A059"));
            DrawRect(blOn, 30, 14, 4, 24, C("C5A059"));
            // Luminous golden lampshade
            DrawRoundedRect(blOn, 12, 34, 40, 36, 4, C("FFEB80"));
            DrawCircle(blOn, 32, 52, 12, new Color(1f, 1f, 1f, 0.85f)); // internal bulb glow
            DrawRoundedRectOutline(blOn, 12, 34, 40, 36, 4, C("E5C058"), 2);
            DrawCircle(blOn, 32, 70, 4, C("C5A059"));
            SaveTexture(blOn, Folder + "/Appliance_BedsideLamp_On.png");

            // DEVICE 3: COMPUTER (100x80)
            int cpW = 100, cpH = 80;
            // Computer OFF
            var cpOff = new Texture2D(cpW, cpH, TextureFormat.RGBA32, false);
            Clear(cpOff, Color.clear);
            DrawRoundedRect(cpOff, 4, 4, 92, 72, 8, new Color(0, 0, 0, 0.25f)); // shadow
            // Tower PC on right
            DrawRoundedRect(cpOff, 74, 8, 20, 52, 3, C("182024"));
            DrawRoundedRect(cpOff, 76, 12, 16, 44, 2, C("243036"));
            DrawCircle(cpOff, 84, 50, 2, C("10161A")); // power button dark
            // Monitor in center/left
            DrawRoundedRect(cpOff, 32, 8, 24, 6, 2, C("182024")); // monitor base
            DrawRect(cpOff, 42, 14, 4, 12, C("243036")); // neck
            DrawRoundedRect(cpOff, 8, 24, 64, 48, 4, C("182024")); // frame
            DrawRoundedRect(cpOff, 11, 27, 58, 42, 2, C("0F1418")); // screen dark
            // Keyboard in front
            DrawRoundedRect(cpOff, 14, 8, 48, 12, 2, C("182024"));
            DrawCircle(cpOff, 67, 14, 3, C("182024")); // mouse
            SaveTexture(cpOff, Folder + "/Appliance_Computer_Off.png");

            // Computer ON
            var cpOn = new Texture2D(cpW, cpH, TextureFormat.RGBA32, false);
            Clear(cpOn, Color.clear);
            DrawRoundedRect(cpOn, 4, 4, 92, 72, 8, new Color(0, 0, 0, 0.25f));
            // Tower PC on right with green active LED & cooling grill
            DrawRoundedRect(cpOn, 74, 8, 20, 52, 3, C("182024"));
            DrawRoundedRect(cpOn, 76, 12, 16, 44, 2, C("243036"));
            DrawCircle(cpOn, 84, 50, 3, C("38EF7D")); // Green power LED
            DrawRect(cpOn, 78, 22, 12, 2, C("38B2EF")); // LED stripe
            DrawRect(cpOn, 78, 28, 12, 2, C("38B2EF"));
            // Monitor with bright vibrant desktop OS screen
            DrawRoundedRect(cpOn, 32, 8, 24, 6, 2, C("182024"));
            DrawRect(cpOn, 42, 14, 4, 12, C("243036"));
            DrawRoundedRect(cpOn, 8, 24, 64, 48, 4, C("182024"));
            // Glowing vibrant screen (blue sky wallpaper & app windows)
            DrawRoundedRect(cpOn, 11, 27, 58, 42, 2, C("1E88E5"));
            DrawRoundedRect(cpOn, 14, 36, 32, 26, 2, C("FFFFFF")); // window
            DrawRect(cpOn, 14, 56, 32, 6, C("1565C0")); // window header
            DrawRect(cpOn, 16, 40, 20, 2, C("90CAF9"));
            DrawRect(cpOn, 16, 44, 26, 2, C("90CAF9"));
            DrawRect(cpOn, 11, 27, 58, 5, C("0D47A1")); // taskbar
            // Glowing keyboard with cyan RGB backlight
            DrawRoundedRect(cpOn, 14, 8, 48, 12, 2, C("182024"));
            DrawRect(cpOn, 16, 12, 44, 4, C("00E5FF")); // RGB glow
            DrawCircle(cpOn, 67, 14, 3, C("182024"));
            DrawCircle(cpOn, 67, 14, 1, C("00E5FF"));
            SaveTexture(cpOn, Folder + "/Appliance_Computer_On.png");

            // DEVICE 4: TELEVISION (120x80)
            int tvW = 120, tvH = 80;
            // TV OFF
            var tvOff = new Texture2D(tvW, tvH, TextureFormat.RGBA32, false);
            Clear(tvOff, Color.clear);
            DrawRoundedRect(tvOff, 6, 4, 108, 72, 8, new Color(0, 0, 0, 0.25f));
            DrawRoundedRect(tvOff, 44, 6, 32, 6, 2, C("1E262B")); // stand
            DrawRect(tvOff, 58, 12, 4, 10, C("29343B"));
            DrawRoundedRect(tvOff, 8, 20, 104, 56, 6, C("1E262B")); // bezel
            DrawRoundedRect(tvOff, 12, 24, 96, 48, 4, C("11161A")); // dark glass
            DrawCircle(tvOff, 102, 23, 2, C("FF3333")); // red standby LED
            SaveTexture(tvOff, Folder + "/Appliance_BedroomTV_Off.png");

            // TV ON
            var tvOn = new Texture2D(tvW, tvH, TextureFormat.RGBA32, false);
            Clear(tvOn, Color.clear);
            DrawRoundedRect(tvOn, 6, 4, 108, 72, 8, new Color(0, 0, 0, 0.25f));
            DrawRoundedRect(tvOn, 44, 6, 32, 6, 2, C("1E262B"));
            DrawRect(tvOn, 58, 12, 4, 10, C("29343B"));
            DrawRoundedRect(tvOn, 8, 20, 104, 56, 6, C("1E262B"));
            // Glowing cartoon show on screen
            DrawRoundedRect(tvOn, 12, 24, 96, 48, 4, C("4FC3F7")); // sunny blue sky
            DrawCircle(tvOn, 84, 54, 8, C("FFEB3B")); // sun
            DrawEllipse(tvOn, 40, 26, 42, 14, C("66BB6A")); // rolling green hill
            DrawEllipse(tvOn, 80, 24, 30, 12, C("43A047"));
            DrawCircle(tvOn, 102, 23, 2, C("38EF7D")); // green active LED
            SaveTexture(tvOn, Folder + "/Appliance_BedroomTV_On.png");

            // DEVICE 5: PHONE CHARGER (72x64)
            int phW = 72, phH = 64;
            // Phone Charger OFF (Unplugged / Inactive)
            var phOff = new Texture2D(phW, phH, TextureFormat.RGBA32, false);
            Clear(phOff, Color.clear);
            DrawRoundedRect(phOff, 6, 4, 60, 56, 8, new Color(0, 0, 0, 0.22f));
            // Wall adapter brick
            DrawRoundedRect(phOff, 10, 36, 18, 22, 4, C("CAD3D8"));
            DrawRect(phOff, 16, 56, 2, 6, C("8B98A0")); // metal prongs
            DrawRect(phOff, 22, 56, 2, 6, C("8B98A0"));
            // Disconnected / dark cable
            DrawLine(phOff, 20, 36, 32, 20, C("CAD3D8"), 2);
            DrawLine(phOff, 32, 20, 44, 16, C("CAD3D8"), 2);
            // Phone lying flat (dark screen)
            DrawRoundedRect(phOff, 38, 8, 26, 46, 5, C("1E2429"));
            DrawRoundedRect(phOff, 40, 11, 22, 40, 3, C("0F1316")); // screen black
            SaveTexture(phOff, Folder + "/Appliance_PhoneCharger_Off.png");

            // Phone Charger ON (Vampire load: phone fully charged & adapter drawing power!)
            var phOn = new Texture2D(phW, phH, TextureFormat.RGBA32, false);
            Clear(phOn, Color.clear);
            DrawRoundedRect(phOn, 6, 4, 60, 56, 8, new Color(0, 0, 0, 0.22f));
            // Wall adapter brick plugged in with bright green power LED
            DrawRoundedRect(phOn, 10, 36, 18, 22, 4, C("FFFFFF"));
            DrawCircle(phOn, 19, 44, 2, C("38EF7D")); // pulsing active LED
            // Connected charging cable
            DrawLine(phOn, 20, 36, 30, 22, C("FFFFFF"), 2);
            DrawLine(phOn, 30, 22, 38, 16, C("FFFFFF"), 2);
            // Phone with illuminated screen showing 100% full battery & lightning bolt
            DrawRoundedRect(phOn, 38, 8, 26, 46, 5, C("1E2429"));
            DrawRoundedRect(phOn, 40, 11, 22, 40, 3, C("122E22")); // glowing dark green screen
            // Big green full battery icon
            DrawRoundedRect(phOn, 44, 22, 14, 20, 3, C("38EF7D"));
            DrawRect(phOn, 48, 42, 6, 3, C("38EF7D")); // battery terminal cap
            // White lightning bolt in center
            DrawLine(phOn, 52, 36, 48, 30, Color.white, 2);
            DrawLine(phOn, 48, 30, 54, 30, Color.white, 2);
            DrawLine(phOn, 54, 30, 50, 24, Color.white, 2);
            SaveTexture(phOn, Folder + "/Appliance_PhoneCharger_On.png");
        }

        private static void CreatePolishEffectSprites()
        {
            // 1. Soft radial glow halo (128x128)
            int gSize = 128;
            var glow = new Texture2D(gSize, gSize, TextureFormat.RGBA32, false);
            Clear(glow, Color.clear);
            for (int y = 0; y < gSize; y++)
            {
                for (int x = 0; x < gSize; x++)
                {
                    float dx = (x - 63.5f) / 62f;
                    float dy = (y - 63.5f) / 62f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - dist);
                    a = a * a * (3f - 2f * a); // smooth falloff
                    glow.SetPixel(x, y, new Color(1f, 1f, 1f, a * 0.85f));
                }
            }
            glow.Apply();
            SaveTexture(glow, Folder + "/Glow_Soft.png");

            // 2. Soft player ground shadow (64x32)
            var shadow = new Texture2D(64, 32, TextureFormat.RGBA32, false);
            Clear(shadow, Color.clear);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 28f;
                    float dy = (y - 15.5f) / 13f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - dist);
                    shadow.SetPixel(x, y, new Color(0.05f, 0.08f, 0.10f, a * a * 0.45f));
                }
            }
            shadow.Apply();
            SaveTexture(shadow, Folder + "/Player_Shadow.png");

            // 3. Crisp 4-point cartoon sparkle particle (32x32)
            var sparkle = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Clear(sparkle, Color.clear);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = Mathf.Abs(x - 15.5f) / 14f;
                    float dy = Mathf.Abs(y - 15.5f) / 14f;
                    float star = Mathf.Pow(dx, 0.55f) + Mathf.Pow(dy, 0.55f);
                    if (star <= 1.0f)
                    {
                        float alpha = Mathf.Clamp01((1.0f - star) * 2.2f);
                        sparkle.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
            }
            sparkle.Apply();
            SaveTexture(sparkle, Folder + "/Sparkle_Particle.png");

            // 4. Interaction Target Highlight Ring (128x128)
            var ring = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            Clear(ring, Color.clear);
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float dx = x - 63.5f;
                    float dy = y - 63.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    // Clean dashed ring
                    bool isDash = Mathf.Sin(angle * 8f) > -0.2f;
                    if (dist >= 48f && dist <= 58f && isDash)
                    {
                        float edge = 1f - Mathf.Abs(dist - 53f) / 5.5f;
                        ring.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(edge * 1.4f)));
                    }
                }
            }
            ring.Apply();
            SaveTexture(ring, Folder + "/Highlight_Ring.png");

            // 5. White 16x16 pixel block for ambient overlay and bars
            var white = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Clear(white, Color.white);
            white.Apply();
            SaveTexture(white, Folder + "/White_Pixel.png");
        }

        private static void CreateGameplayChallengeSprites()
        {
            // 1. Dash Dust Puff (48x48) for Sprint mechanic
            int dSize = 48;
            var dust = new Texture2D(dSize, dSize, TextureFormat.RGBA32, false);
            Clear(dust, Color.clear);
            // Three puffy cartoon cloud bubbles
            DrawCircle(dust, 18, 16, 12, new Color(1f, 1f, 1f, 0.85f));
            DrawCircle(dust, 30, 20, 14, new Color(1f, 1f, 1f, 0.95f));
            DrawCircle(dust, 16, 28, 10, new Color(1f, 1f, 1f, 0.75f));
            // Soft inner cream tint
            DrawCircle(dust, 26, 20, 9, C("FBF7EE"));
            // Speed streaks
            DrawLine(dust, 4, 12, 14, 12, new Color(1f, 1f, 1f, 0.7f), 2);
            DrawLine(dust, 2, 22, 10, 22, new Color(1f, 1f, 1f, 0.6f), 2);
            dust.Apply();
            SaveTexture(dust, Folder + "/Dash_Dust.png");

            // 2. Combo Badge (64x64) for rapid shutoff streaks
            int cbSize = 64;
            var combo = new Texture2D(cbSize, cbSize, TextureFormat.RGBA32, false);
            Clear(combo, Color.clear);
            // Outer golden glow
            DrawCircle(combo, 32, 32, 28, new Color(0.96f, 0.62f, 0.04f, 0.4f));
            // Scalloped gold medal body
            DrawCircle(combo, 32, 32, 24, C("F59E0B"));
            DrawCircle(combo, 32, 32, 21, C("FBBF24"));
            // Inner fiery ruby ring
            DrawCircle(combo, 32, 32, 17, C("DC2626"));
            DrawCircle(combo, 32, 32, 14, C("EF4444"));
            // Center 5-point star
            DrawCircle(combo, 32, 32, 8, C("FEF08A"));
            DrawCircle(combo, 32, 32, 4, Color.white);
            // Four accent sparkle rays
            DrawLine(combo, 32, 4, 32, 14, C("FEF08A"), 3);
            DrawLine(combo, 32, 50, 32, 60, C("FEF08A"), 3);
            DrawLine(combo, 4, 32, 14, 32, C("FEF08A"), 3);
            DrawLine(combo, 50, 32, 60, 32, C("FEF08A"), 3);
            combo.Apply();
            SaveTexture(combo, Folder + "/Combo_Badge.png");

            // 3. Surge Warning Badge (64x64) for Voltage Spike Events
            int swSize = 64;
            var surge = new Texture2D(swSize, swSize, TextureFormat.RGBA32, false);
            Clear(surge, Color.clear);
            // Outer crimson pulsing halo
            DrawCircle(surge, 32, 32, 30, new Color(0.86f, 0.15f, 0.15f, 0.4f));
            // Warning diamond
            for (int y = 6; y < 58; y++)
            {
                for (int x = 6; x < 58; x++)
                {
                    float dist = Mathf.Abs(x - 32) + Mathf.Abs(y - 32);
                    if (dist <= 26)
                    {
                        if (dist >= 22) BlendPixel(surge, x, y, C("991B1B")); // Dark red border
                        else if (dist >= 19) BlendPixel(surge, x, y, C("DC2626")); // Bright red
                        else BlendPixel(surge, x, y, C("FEF08A")); // Bright yellow core
                    }
                }
            }
            // Lightning Bolt emblem
            DrawLine(surge, 34, 46, 28, 33, C("18181B"), 4);
            DrawLine(surge, 28, 33, 36, 33, C("18181B"), 4);
            DrawLine(surge, 36, 33, 30, 18, C("18181B"), 4);
            DrawLine(surge, 35, 45, 29, 34, C("F59E0B"), 2); // Gold core highlight
            surge.Apply();
            SaveTexture(surge, Folder + "/Surge_Warning.png");

            // 4. Robo-Vac Hazard (80x80)
            int rvSize = 80;
            var robo = new Texture2D(rvSize, rvSize, TextureFormat.RGBA32, false);
            Clear(robo, Color.clear);
            // Drop shadow
            DrawCircle(robo, 40, 38, 36, new Color(0, 0, 0, 0.35f));
            // Bumper rim (Dark rubber)
            DrawCircle(robo, 40, 42, 34, C("1E293B"));
            // Metallic turquoise top shell
            DrawCircle(robo, 40, 42, 30, C("0F766E"));
            DrawCircle(robo, 40, 42, 27, C("14B8A6"));
            // Center control dome (LIDAR sensor)
            DrawCircle(robo, 40, 42, 13, C("0F172A"));
            DrawCircle(robo, 40, 42, 10, C("1E293B"));
            // Glowing cyan sensor eye
            DrawCircle(robo, 40, 42, 5, C("38BDF8"));
            DrawCircle(robo, 40, 42, 2, Color.white);
            // Front sensor visor strip
            DrawRoundedRect(robo, 26, 60, 28, 8, 3, C("0F172A"));
            DrawRoundedRect(robo, 28, 62, 24, 4, 2, C("22D3EE")); // glowing blue eyes
            // Rotating side brushes (whiskers)
            DrawLine(robo, 12, 60, 22, 52, C("F1F5F9"), 3);
            DrawLine(robo, 68, 60, 58, 52, C("F1F5F9"), 3);
            robo.Apply();
            SaveTexture(robo, Folder + "/Robo_Vac.png");
        }

        private static void CreateCinematicMenuSprites()
        {
            // 1. Cinematic Vignette (512x512)
            int vSize = 512;
            var vig = new Texture2D(vSize, vSize, TextureFormat.RGBA32, false);
            Color darkVig = C("0A0C0F");
            float cx = vSize * 0.5f, cy = vSize * 0.5f;
            for (int y = 0; y < vSize; y++)
            {
                for (int x = 0; x < vSize; x++)
                {
                    float dx = (x - cx) / (vSize * 0.5f);
                    float dy = (y - cy) / (vSize * 0.5f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01((dist - 0.32f) / 0.88f);
                    float a = t * t * (3f - 2f * t) * 0.94f;
                    vig.SetPixel(x, y, new Color(darkVig.r, darkVig.g, darkVig.b, a));
                }
            }
            vig.Apply();
            SaveTexture(vig, Folder + "/Cinematic_Vignette.png");

            // 2. Cinematic Gold Chevron (32x48)
            int cw = 32, ch = 48;
            var chevron = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            Clear(chevron, Color.clear);
            Color goldHi = C("FFF1C2");
            Color goldMid = C("D4AF37");
            Color goldShadow = C("8A6A2E");
            DrawLine(chevron, 8, 8, 24, 24, goldMid, 5);
            DrawLine(chevron, 24, 24, 8, 40, goldMid, 5);
            DrawLine(chevron, 9, 10, 23, 24, goldHi, 2);
            DrawLine(chevron, 23, 24, 9, 38, goldShadow, 2);
            chevron.Apply();
            SaveTexture(chevron, Folder + "/Cinematic_GoldChevron.png");

            // 3. Cinematic Divider Rule (512x12)
            int dw = 512, dh = 12;
            var div = new Texture2D(dw, dh, TextureFormat.RGBA32, false);
            Clear(div, Color.clear);
            float midX = dw * 0.5f;
            for (int x = 0; x < dw; x++)
            {
                float normDist = Mathf.Abs(x - midX) / midX;
                float alpha = Mathf.Clamp01(1f - normDist * normDist);
                for (int y = 0; y < dh; y++)
                {
                    float yDist = Mathf.Abs(y - 5.5f) / 5.5f;
                    float yAlpha = Mathf.Clamp01(1f - yDist);
                    Color col = Color.Lerp(C("8C6D46"), C("F6D28B"), yAlpha);
                    div.SetPixel(x, y, new Color(col.r, col.g, col.b, alpha * yAlpha));
                }
            }
            for (int x = 248; x <= 264; x++)
            {
                for (int y = 0; y < dh; y++)
                {
                    if (Mathf.Abs(x - 256) + Mathf.Abs(y - 6) <= 5)
                        div.SetPixel(x, y, C("FFF8DB"));
                }
            }
            div.Apply();
            SaveTexture(div, Folder + "/Cinematic_Divider.png");

            // 4. Cinematic Warm Volumetric Light Beam (384x384)
            int lw = 384, lh = 384;
            var beam = new Texture2D(lw, lh, TextureFormat.RGBA32, false);
            Clear(beam, Color.clear);
            Color beamGold = C("FDE68A");
            Color beamAmber = C("F59E0B");
            float lcx = lw * 0.5f, lcy = lh * 0.5f;
            float maxBeamR = lw * 0.5f;
            for (int y = 0; y < lh; y++)
            {
                for (int x = 0; x < lw; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(lcx, lcy));
                    if (dist < maxBeamR)
                    {
                        float norm = dist / maxBeamR;
                        float falloff = Mathf.Pow(1f - norm, 2.2f);
                        Color c = Color.Lerp(beamGold, beamAmber, norm);
                        beam.SetPixel(x, y, new Color(c.r, c.g, c.b, falloff * 0.45f));
                    }
                }
            }
            beam.Apply();
            SaveTexture(beam, Folder + "/Cinematic_LightBeam.png");

            // 5. Cinematic Backplate (256x64)
            int bw = 256, bh = 64;
            var bp = new Texture2D(bw, bh, TextureFormat.RGBA32, false);
            Clear(bp, Color.clear);
            DrawRoundedRect(bp, 2, 2, bw - 4, bh - 4, 12, new Color(0.09f, 0.11f, 0.14f, 0.88f));
            DrawRoundedRect(bp, 4, bh - 8, bw - 8, 4, 2, new Color(1f, 1f, 1f, 0.05f));
            DrawRoundedRect(bp, 2, 4, 6, bh - 8, 3, C("D4AF37"));
            bp.Apply();
            SaveTexture(bp, Folder + "/Cinematic_Backplate.png");

            // 6. Cinematic Dusk Window (160x220)
            int ww = 160, wh = 220;
            var win = new Texture2D(ww, wh, TextureFormat.RGBA32, false);
            for (int y = 0; y < wh; y++)
            {
                float t = (float)y / wh;
                Color sky = Color.Lerp(C("D97706"), C("1E1B4B"), Mathf.SmoothStep(0f, 1f, t));
                if (t < 0.25f) sky = Color.Lerp(C("F59E0B"), C("D97706"), t / 0.25f);
                for (int x = 0; x < ww; x++) win.SetPixel(x, y, sky);
            }
            DrawRect(win, 10, 0, 30, 45, C("0F172A"));
            DrawRect(win, 45, 0, 25, 60, C("0F172A"));
            DrawRect(win, 75, 0, 35, 35, C("0F172A"));
            DrawRect(win, 115, 0, 35, 50, C("0F172A"));
            DrawRect(win, 16, 25, 4, 6, C("FEF08A"));
            DrawRect(win, 52, 40, 4, 6, C("FEF08A"));
            DrawRect(win, 124, 30, 4, 6, C("FEF08A"));
            DrawCircle(win, 125, 175, 12, C("FEF3C7"));
            DrawCircle(win, 121, 177, 10, C("24225A"));
            win.Apply();
            SaveTexture(win, Folder + "/Cinematic_DuskWindow.png");
        }

        private static void ConfigureImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { Folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100;
                    importer.alphaIsTransparency = true;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.mipmapEnabled = false;

                    if (path.Contains("Player.png"))
                    {
                        var settings = new TextureImporterSettings();
                        importer.ReadTextureSettings(settings);
                        settings.spriteAlignment = (int)SpriteAlignment.Custom;
                        settings.spritePivot = new Vector2(0.5f, 0.15f);
                        importer.SetTextureSettings(settings);
                    }
                    else
                    {
                        importer.spritePivot = new Vector2(0.5f, 0.5f);
                    }

                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigurePlayerMotionImporters()
        {
            for (int frame = -1; frame < 4; frame++)
            {
                string path = frame < 0 ? Folder + "/Player.png" : WalkFolder + "/Frame_" + frame + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 0.15f);
                importer.SetTextureSettings(settings);
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }
        }

        private static void SaveTexture(Texture2D tex, string path)
        {
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            Object.DestroyImmediate(tex);
        }

        #region Drawing Helpers
        private static void Clear(Texture2D tex, Color col)
        {
            var cols = new Color[tex.width * tex.height];
            for (int i = 0; i < cols.Length; i++) cols[i] = col;
            tex.SetPixels(cols);
        }

        private static void DrawRect(Texture2D tex, int rx, int ry, int rw, int rh, Color col)
        {
            int xMax = Mathf.Min(tex.width, rx + rw);
            int yMax = Mathf.Min(tex.height, ry + rh);
            for (int y = Mathf.Max(0, ry); y < yMax; y++)
                for (int x = Mathf.Max(0, rx); x < xMax; x++)
                    BlendPixel(tex, x, y, col);
        }

        private static void DrawRoundedRect(Texture2D tex, int rx, int ry, int rw, int rh, int radius, Color col)
        {
            int xMax = Mathf.Min(tex.width, rx + rw);
            int yMax = Mathf.Min(tex.height, ry + rh);
            for (int y = Mathf.Max(0, ry); y < yMax; y++)
            {
                for (int x = Mathf.Max(0, rx); x < xMax; x++)
                {
                    int dx = 0, dy = 0;
                    if (x < rx + radius) dx = (rx + radius) - x;
                    else if (x >= rx + rw - radius) dx = x - (rx + rw - radius - 1);

                    if (y < ry + radius) dy = (ry + radius) - y;
                    else if (y >= ry + rh - radius) dy = y - (ry + rh - radius - 1);

                    if (dx > 0 && dy > 0)
                    {
                        if (dx * dx + dy * dy <= radius * radius)
                            BlendPixel(tex, x, y, col);
                    }
                    else
                    {
                        BlendPixel(tex, x, y, col);
                    }
                }
            }
        }

        private static void DrawRoundedRectOutline(Texture2D tex, int rx, int ry, int rw, int rh, int radius, Color col, int thickness)
        {
            for (int y = Mathf.Max(0, ry); y < Mathf.Min(tex.height, ry + rh); y++)
            {
                for (int x = Mathf.Max(0, rx); x < Mathf.Min(tex.width, rx + rw); x++)
                {
                    int dx = 0, dy = 0;
                    if (x < rx + radius) dx = (rx + radius) - x;
                    else if (x >= rx + rw - radius) dx = x - (rx + rw - radius - 1);

                    if (y < ry + radius) dy = (ry + radius) - y;
                    else if (y >= ry + rh - radius) dy = y - (ry + rh - radius - 1);

                    bool isInside = (dx <= 0 || dy <= 0) || (dx * dx + dy * dy <= radius * radius);
                    if (!isInside) continue;

                    int innerRad = Mathf.Max(1, radius - thickness);
                    int idx = 0, idy = 0;
                    if (x < rx + radius) idx = (rx + radius) - x;
                    else if (x >= rx + rw - radius) idx = x - (rx + rw - radius - 1);

                    if (y < ry + radius) idy = (ry + radius) - y;
                    else if (y >= ry + rh - radius) idy = y - (ry + rh - radius - 1);

                    bool isInner = (x >= rx + thickness && x < rx + rw - thickness && y >= ry + thickness && y < ry + rh - thickness);
                    if (idx > 0 && idy > 0)
                        isInner = (idx * idx + idy * idy <= innerRad * innerRad);

                    if (!isInner) BlendPixel(tex, x, y, col);
                }
            }
        }

        private static void DrawCircle(Texture2D tex, int cx, int cy, int r, Color col)
        {
            DrawEllipse(tex, cx, cy, r, r, col);
        }

        private static void DrawSweptFanBlade(Texture2D tex, float angle)
        {
            float forwardX = Mathf.Cos(angle), forwardY = Mathf.Sin(angle);
            float sideX = -forwardY, sideY = forwardX;
            for (int y = 5; y < 59; y++)
            {
                for (int x = 5; x < 59; x++)
                {
                    float dx = x - 32, dy = y - 32;
                    float length = dx * forwardX + dy * forwardY;
                    float side = dx * sideX + dy * sideY;
                    if (length < 5 || length > 25) continue;
                    float width = 2.5f + 5.5f * Mathf.Sin((length - 5) / 20f * Mathf.PI);
                    float sweep = 0.22f * (length - 5);
                    if (Mathf.Abs(side - sweep) > width) continue;
                    BlendPixel(tex, x, y, side > sweep + width * 0.25f ? C("56C99B") : C("229A75"));
                }
            }
        }

        private static void DrawEllipse(Texture2D tex, int cx, int cy, int rx, int ry, Color col)
        {
            int xMin = Mathf.Max(0, cx - rx);
            int xMax = Mathf.Min(tex.width, cx + rx + 1);
            int yMin = Mathf.Max(0, cy - ry);
            int yMax = Mathf.Min(tex.height, cy + ry + 1);

            float invRx2 = 1f / (rx * rx);
            float invRy2 = 1f / (ry * ry);

            for (int y = yMin; y < yMax; y++)
            {
                float dy2 = (y - cy) * (y - cy) * invRy2;
                for (int x = xMin; x < xMax; x++)
                {
                    float dx2 = (x - cx) * (x - cx) * invRx2;
                    if (dx2 + dy2 <= 1.0f)
                    {
                        BlendPixel(tex, x, y, col);
                    }
                }
            }
        }

        private static void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, Color col, int thickness)
        {
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            int halfThick = thickness / 2;

            while (true)
            {
                DrawCircle(tex, x0, y0, halfThick, col);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        private static void DrawArc(Texture2D tex, int cx, int cy, int r, int depth, int thick, Color col)
        {
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (x < 0 || x >= tex.width) continue;
                float normX = (float)(x - cx) / r;
                if (Mathf.Abs(normX) <= 1f)
                {
                    int arcY = cy - Mathf.RoundToInt((1f - normX * normX) * depth);
                    for (int t = 0; t < thick; t++)
                    {
                        if (arcY - t >= 0 && arcY - t < tex.height)
                            BlendPixel(tex, x, arcY - t, col);
                    }
                }
            }
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color src)
        {
            if (src.a <= 0.001f) return;
            if (src.a >= 0.999f)
            {
                tex.SetPixel(x, y, src);
                return;
            }
            Color dst = tex.GetPixel(x, y);
            Color outCol = src * src.a + dst * (1f - src.a);
            outCol.a = src.a + dst.a * (1f - src.a);
            tex.SetPixel(x, y, outCol);
        }

        private static Color C(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var col);
            return col;
        }
        #endregion
    }
}
