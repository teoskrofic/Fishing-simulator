using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FishingGame.EditorTools
{
    /// <summary>
    /// One-click setup for Phase 1. Menu: Fishing > Build Phase 1 Scene.
    /// Creates the data assets (only if they don't exist yet, so your balancing is kept),
    /// placeholder fish icons, and a fresh Main scene with everything wired up.
    /// Re-running it rebuilds the scene from scratch.
    /// </summary>
    public static class FishingSceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string DataDir = Root + "/Data";
        private const string FishDir = DataDir + "/Fish";
        private const string IslandDir = DataDir + "/Islands";
        private const string IconDir = Root + "/Art/Icons";
        private const string MatDir = Root + "/Art/Materials";
        private const string SceneDir = Root + "/Scenes";
        private const string ScenePath = SceneDir + "/Main.unity";

        private const float WaterY = 0.4f;
        private const float GroundTop = 1f;

        // ---------------------------------------------------------------- fish table
        private struct FishDef
        {
            public string id, name; public Rarity rarity; public float min, max, price; public int[] islands; public Color color;
            public FishDef(string id, string name, Rarity r, float min, float max, float price, Color c, params int[] islands)
            { this.id = id; this.name = name; rarity = r; this.min = min; this.max = max; this.price = price; color = c; this.islands = islands; }
        }

        private static readonly FishDef[] FishDefs =
        {
            // Island 1
            new FishDef("Sardine", "Sardine", Rarity.Common, 0.1f, 0.3f, 30f, new Color(0.65f, 0.75f, 0.85f), 1),
            new FishDef("Perch", "Perch", Rarity.Common, 0.3f, 1.2f, 12f, new Color(0.55f, 0.7f, 0.3f), 1),
            new FishDef("Carp", "Carp", Rarity.Common, 1f, 5f, 5f, new Color(0.75f, 0.6f, 0.3f), 1),
            new FishDef("Bass", "Bass", Rarity.Uncommon, 1f, 4f, 10f, new Color(0.35f, 0.55f, 0.35f), 1),
            // Island 2
            new FishDef("Trout", "Trout", Rarity.Common, 0.5f, 3f, 15f, new Color(0.8f, 0.55f, 0.55f), 2),
            new FishDef("Catfish", "Catfish", Rarity.Uncommon, 2f, 10f, 8f, new Color(0.45f, 0.4f, 0.35f), 2),
            new FishDef("Pike", "Pike", Rarity.Rare, 2f, 8f, 14f, new Color(0.4f, 0.6f, 0.45f), 2),
            // Island 3
            new FishDef("Salmon", "Salmon", Rarity.Uncommon, 3f, 12f, 15f, new Color(0.95f, 0.55f, 0.45f), 3),
            new FishDef("Mackerel", "Mackerel", Rarity.Uncommon, 0.5f, 2f, 40f, new Color(0.3f, 0.5f, 0.7f), 3),
            new FishDef("Swordfish", "Swordfish", Rarity.Rare, 20f, 60f, 10f, new Color(0.3f, 0.35f, 0.6f), 3),
            new FishDef("GoldenCarp", "Golden Carp", Rarity.Epic, 2f, 8f, 60f, new Color(1f, 0.8f, 0.2f), 3),
            // Island 4
            new FishDef("Tuna", "Tuna", Rarity.Rare, 30f, 120f, 8f, new Color(0.25f, 0.3f, 0.5f), 4),
            new FishDef("MahiMahi", "Mahi-Mahi", Rarity.Rare, 8f, 25f, 20f, new Color(0.4f, 0.8f, 0.4f), 4),
            new FishDef("Marlin", "Marlin", Rarity.Epic, 60f, 200f, 10f, new Color(0.2f, 0.4f, 0.8f), 4),
            // Island 5
            new FishDef("GiantSquid", "Giant Squid", Rarity.Epic, 50f, 200f, 12f, new Color(0.85f, 0.4f, 0.5f), 5),
            new FishDef("Shark", "Shark", Rarity.Epic, 100f, 400f, 6f, new Color(0.55f, 0.6f, 0.65f), 5),
            new FishDef("AncientKoi", "Ancient Koi", Rarity.Legendary, 5f, 15f, 150f, new Color(1f, 0.45f, 0.2f), 5),
            new FishDef("KrakenFry", "Kraken Fry", Rarity.Legendary, 20f, 60f, 60f, new Color(0.5f, 0.2f, 0.7f), 5),
        };

        // ---------------------------------------------------------------- entry point
        [MenuItem("Fishing/Build Game Scene")]
        public static void BuildPhase1()
        {
            EnsureFolder(FishDir); EnsureFolder(IslandDir); EnsureFolder(IconDir); EnsureFolder(MatDir); EnsureFolder(SceneDir);

            // Make the new scene FIRST: opening a scene unloads assets we loaded earlier,
            // which would leave the GameManager's data references empty.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            RarityTable rarities = CreateRarityTable();
            FishDatabase database = CreateFishDatabase();
            IslandData island1 = CreateIsland("Island1_Starter", 1, "Starter Island", 0);
            AssetDatabase.SaveAssets();
            ConvertStandardMaterials();

            // Keep the game running when the window loses focus (also keeps Play Mode ticking in the Editor).
            PlayerSettings.runInBackground = true;

            BuildScene(scene, rarities, database, island1);
            Debug.Log("[Fishing] Game scene built: " + ScenePath);
        }

        /// <summary>
        /// Some asset packs ship with Built-in "Standard" materials, which show up pink in URP.
        /// This switches them to URP/Lit and keeps their texture and colour.
        /// (Same idea as Window > Rendering > Render Pipeline Converter.)
        /// </summary>
        [MenuItem("Fishing/Convert Standard Materials To URP")]
        public static void ConvertStandardMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            int converted = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;
                string shaderName = mat.shader.name;
                if (shaderName != "Standard" && shaderName != "Standard (Specular setup)" && !shaderName.StartsWith("Legacy Shaders/")) continue;

                Texture tex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                float smooth = mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.2f;

                mat.shader = lit;
                mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smooth);
                EditorUtility.SetDirty(mat);
                converted++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Fishing] Converted {converted} Standard material(s) to URP/Lit.");
        }

        // ---------------------------------------------------------------- data assets
        private static RarityTable CreateRarityTable()
        {
            string path = DataDir + "/RarityTable.asset";
            var table = AssetDatabase.LoadAssetAtPath<RarityTable>(path);
            if (table != null)
            {
                ApplyDifficultyDefaults(table);
                return table;
            }

            table = ScriptableObject.CreateInstance<RarityTable>();
            table.entries = new[]
            {
                new RarityTable.Entry { rarity = Rarity.Common,    priceMultiplier = 1f,   color = new Color(0.9f, 0.9f, 0.9f),  baseWeight = 60, weightPerLuck = -0.8f, minWeight = 10, maxWeight = 60 },
                new RarityTable.Entry { rarity = Rarity.Uncommon,  priceMultiplier = 1.5f, color = new Color(0.35f, 0.9f, 0.35f), baseWeight = 25, weightPerLuck = 0.35f, minWeight = 0,  maxWeight = 60 },
                new RarityTable.Entry { rarity = Rarity.Rare,      priceMultiplier = 2.5f, color = new Color(0.3f, 0.6f, 1f),    baseWeight = 10, weightPerLuck = 0.25f, minWeight = 0,  maxWeight = 35 },
                new RarityTable.Entry { rarity = Rarity.Epic,      priceMultiplier = 4f,   color = new Color(0.75f, 0.4f, 1f),   baseWeight = 4,  weightPerLuck = 0.12f, minWeight = 0,  maxWeight = 12 },
                new RarityTable.Entry { rarity = Rarity.Legendary, priceMultiplier = 8f,   color = new Color(1f, 0.6f, 0.1f),    baseWeight = 1,  weightPerLuck = 0.05f, minWeight = 0,  maxWeight = 4 },
            };
            ApplyDifficultyDefaults(table);
            AssetDatabase.CreateAsset(table, path);
            return table;
        }

        /// <summary>
        /// Fills in Phase 2 minigame difficulty, only where it hasn't been set yet (fishSpeed == 0).
        /// speed, erratic, zone size, fill, drain
        /// </summary>
        private static void ApplyDifficultyDefaults(RarityTable table)
        {
            float[,] d =
            {
                { 0.30f, 0.00f, 0.34f, 0.45f, 0.15f }, // Common: slow, predictable, big zone, fast fill
                { 0.45f, 0.10f, 0.30f, 0.40f, 0.20f }, // Uncommon: slightly faster
                { 0.65f, 0.35f, 0.26f, 0.34f, 0.26f }, // Rare: faster, occasional darts
                { 0.85f, 0.75f, 0.22f, 0.30f, 0.32f }, // Epic: fast and erratic
                { 1.10f, 1.20f, 0.18f, 0.27f, 0.38f }, // Legendary: very fast, very erratic
            };
            bool changed = false;
            foreach (RarityTable.Entry e in table.entries)
            {
                if (e == null || e.fishSpeed > 0f) continue;
                int r = (int)e.rarity;
                e.fishSpeed = d[r, 0]; e.erratic = d[r, 1]; e.zoneSize = d[r, 2];
                e.progressFill = d[r, 3]; e.progressDrain = d[r, 4];
                changed = true;
            }
            if (changed) EditorUtility.SetDirty(table);
        }

        private static FishDatabase CreateFishDatabase()
        {
            string dbPath = DataDir + "/FishDatabase.asset";
            var db = AssetDatabase.LoadAssetAtPath<FishDatabase>(dbPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<FishDatabase>();
                AssetDatabase.CreateAsset(db, dbPath);
            }

            foreach (FishDef def in FishDefs)
            {
                string path = $"{FishDir}/Fish_{def.id}.asset";
                var fish = AssetDatabase.LoadAssetAtPath<FishData>(path);
                if (fish == null)
                {
                    fish = ScriptableObject.CreateInstance<FishData>();
                    fish.displayName = def.name;
                    fish.rarity = def.rarity;
                    fish.minWeight = def.min;
                    fish.maxWeight = def.max;
                    fish.pricePerKg = def.price;
                    fish.islands = def.islands;
                    AssetDatabase.CreateAsset(fish, path);
                }
                if (fish.icon == null)
                {
                    fish.icon = CreateFishIcon(def.id, def.color);
                    EditorUtility.SetDirty(fish);
                }
                if (!db.allFish.Contains(fish)) db.allFish.Add(fish);
            }
            EditorUtility.SetDirty(db);
            return db;
        }

        private static IslandData CreateIsland(string id, int number, string displayName, int cost)
        {
            string path = $"{IslandDir}/{id}.asset";
            var island = AssetDatabase.LoadAssetAtPath<IslandData>(path);
            if (island != null) return island;
            island = ScriptableObject.CreateInstance<IslandData>();
            island.islandNumber = number;
            island.displayName = displayName;
            island.bridgeCost = cost;
            AssetDatabase.CreateAsset(island, path);
            return island;
        }

        /// <summary>Draws a simple fish silhouette into a PNG and imports it as a Sprite.</summary>
        private static Sprite CreateFishIcon(string id, Color color)
        {
            string path = $"{IconDir}/Icon_{id}.png";
            if (!File.Exists(path))
            {
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color clear = new Color(0, 0, 0, 0);
                Color dark = Color.Lerp(color, Color.black, 0.45f);
                Color belly = Color.Lerp(color, Color.white, 0.45f);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color c = clear;
                    // Body: ellipse
                    float bx = (x - 70f) / 44f, by = (y - 64f) / 26f;
                    float body = bx * bx + by * by;
                    // Tail: triangle on the left
                    bool tail = x >= 10 && x <= 34 && Mathf.Abs(y - 64f) <= (34 - x) * 1.1f + 4f;
                    if (body <= 1f)
                    {
                        c = body > 0.82f ? dark : (y < 58 ? belly : color);
                        // Eye
                        float ex = x - 96f, ey = y - 70f;
                        if (ex * ex + ey * ey < 20f) c = Color.white;
                        if (ex * ex + ey * ey < 7f) c = Color.black;
                    }
                    else if (tail) c = dark;
                    tex.SetPixel(x, y, c);
                }
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------------------------------------------------------------- scene
        private static void BuildScene(UnityEngine.SceneManagement.Scene scene, RarityTable rarities, FishDatabase database, IslandData island1)
        {
            Camera cam = Camera.main;
            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
                sun.intensity = 1.3f;
                sun.color = new Color(1f, 0.96f, 0.88f);
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 260f;
            RenderSettings.fogColor = new Color(0.7f, 0.82f, 0.92f);

            // --- Managers
            var managers = new GameObject("Managers");
            var gm = managers.AddComponent<GameManager>();
            Set(gm, "fishDatabase", database);
            Set(gm, "rarityTable", rarities);
            Set(gm, "startingIsland", island1);
            managers.AddComponent<Inventory>();
            managers.AddComponent<UIManager>();

            // Phase 4: rods + bait
            List<RodData> rods = CreateRods();
            List<BaitData> baits = CreateBait();
            var equipment = managers.AddComponent<PlayerEquipment>();
            SetList(equipment, "allRods", rods);
            SetList(equipment, "allBait", baits);
            Set(equipment, "startingRod", rods[0]);

            // --- World
            GameObject marketGo = BuildWorld();

            // --- Player
            var player = BuildPlayer(cam, out Transform rodPivot, out Transform rodTip);
            var playerCtrl = player.GetComponent<PlayerController>();
            Set(playerCtrl, "cameraTransform", cam.transform);

            var camCtrl = cam.gameObject.AddComponent<ThirdPersonCamera>();
            Set(camCtrl, "target", player.transform);
            cam.transform.position = player.transform.position + new Vector3(0.6f, 2.6f, -5.5f);
            cam.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
            cam.farClipPlane = 600f;

            // --- Bobber + line
            Bobber bobber = BuildBobber();
            var lineGo = new GameObject("FishingLine");
            var lr = lineGo.AddComponent<LineRenderer>();
            lr.material = MakeMat("Line", new Color(0.95f, 0.95f, 0.9f), unlit: true);
            lr.widthMultiplier = 0.015f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var line = lineGo.AddComponent<FishingLine>();
            Set(line, "rodTip", rodTip);
            Set(line, "bobber", bobber);

            var fishing = player.AddComponent<FishingController>();
            Set(fishing, "player", playerCtrl);
            Set(fishing, "cameraTransform", cam.transform);
            Set(fishing, "rodPivot", rodPivot);
            Set(fishing, "rodTip", rodTip);
            Set(fishing, "bobber", bobber);

            // --- UI
            BuildUI(fishing, cam, marketGo);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes) if (s.path != ScenePath) scenes.Add(s);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject BuildWorld()
        {
            var world = new GameObject("World").transform;

            // Water: big plane using the Sea material from the Floreswa pack.
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            water.transform.SetParent(world);
            water.transform.position = new Vector3(0f, WaterY, 0f);
            water.transform.localScale = new Vector3(60f, 1f, 60f); // 600 x 600 m
            Object.DestroyImmediate(water.GetComponent<MeshCollider>());
            var waterCol = water.AddComponent<BoxCollider>();
            waterCol.isTrigger = true; // you can't stand on it, but casts can detect it
            waterCol.size = new Vector3(10f, 0.05f, 10f);
            // Bright tropical water. (You can swap in Assets/Floreswa/Materials/Sea.mat or a water asset here.)
            Material waterMat = MakeMat("Water", new Color(0.12f, 0.55f, 0.72f));
            waterMat.SetFloat("_Smoothness", 0.9f);
            water.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            water.AddComponent<WaterZone>();

            // Invisible sea floor so a player who walks off the edge lands (and gets put back on land).
            var seabed = new GameObject("SeaFloor");
            seabed.transform.SetParent(world);
            seabed.transform.position = new Vector3(0f, WaterY - 1.3f, 0f);
            seabed.AddComponent<BoxCollider>().size = new Vector3(300f, 1f, 300f);

            // Island 1: sand disc + grass disc.
            var island = new GameObject("Island1_Starter").transform;
            island.SetParent(world);
            MakeDisc("Sand", island, 22f, GroundTop, MakeMat("Sand", new Color(0.93f, 0.85f, 0.62f)));
            MakeDisc("Grass", island, 17f, GroundTop + 0.06f, MakeMat("Grass", new Color(0.42f, 0.72f, 0.33f)));

            // Wooden pier going north into the sea.
            Material wood = MakeMat("Wood", new Color(0.55f, 0.38f, 0.22f));
            var pier = new GameObject("Pier").transform;
            pier.SetParent(island);
            MakeBox("Deck", pier, new Vector3(0f, GroundTop + 0.1f, 27f), new Vector3(3f, 0.2f, 14f), wood);
            MakeBox("RailLeft", pier, new Vector3(-1.45f, GroundTop + 0.6f, 27.5f), new Vector3(0.1f, 0.8f, 13f), wood);
            MakeBox("RailRight", pier, new Vector3(1.45f, GroundTop + 0.6f, 27.5f), new Vector3(0.1f, 0.8f, 13f), wood);
            MakeBox("RailEnd", pier, new Vector3(0f, GroundTop + 0.6f, 33.95f), new Vector3(3f, 0.8f, 0.1f), wood);
            for (int i = 0; i < 4; i++)
            {
                float z = 21.5f + i * 4f;
                MakeBox("Post", pier, new Vector3(-1.4f, WaterY - 0.3f, z), new Vector3(0.25f, 2f, 0.25f), wood);
                MakeBox("Post", pier, new Vector3(1.4f, WaterY - 0.3f, z), new Vector3(0.25f, 2f, 0.25f), wood);
            }

            // Props from the packs in the project (scaled to a sensible size automatically).
            var props = new GameObject("Props").transform;
            props.SetParent(island);
            GameObject market = PlaceProp("Fish_market_with_sections", props, new Vector3(-11f, GroundTop, 3f), 150f, 4.5f, true);
            if (market == null)
            {
                // Fallback stand if the pack is missing.
                market = GameObject.CreatePrimitive(PrimitiveType.Cube);
                market.transform.SetParent(props);
                market.transform.position = new Vector3(-11f, GroundTop + 1.5f, 3f);
                market.transform.localScale = new Vector3(4f, 3f, 3f);
            }
            market.name = "FishMarket";
            PlaceProp("box_with_fish", props, new Vector3(2.6f, GroundTop, 18.5f), 20f, 0.7f, true);

            string[] palms = { "palm tree large", "palm tree bent", "palm tree tilted", "palm tree small" };
            Vector2[] palmSpots =
            {
                new Vector2(12f, 8f), new Vector2(15f, -4f), new Vector2(8f, -14f), new Vector2(-4f, -16f),
                new Vector2(-15f, -9f), new Vector2(-17f, 9f), new Vector2(9f, 15f), new Vector2(-8f, 15f)
            };
            for (int i = 0; i < palmSpots.Length; i++)
            {
                Vector2 p = palmSpots[i];
                PlaceProp(palms[i % palms.Length], props, new Vector3(p.x, GroundTop, p.y), i * 47f, 6f + (i % 3), false);
            }
            return market;
        }

        private static GameObject BuildPlayer(Camera cam, out Transform rodPivot, out Transform rodTip)
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, GroundTop + 0.1f, 12f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
            player.AddComponent<PlayerController>();

            // Placeholder body: swap this for a character model later.
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            body.GetComponent<Renderer>().sharedMaterial = MakeMat("Player", new Color(0.2f, 0.45f, 0.85f));

            var hat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hat.name = "Hat";
            Object.DestroyImmediate(hat.GetComponent<Collider>());
            hat.transform.SetParent(player.transform, false);
            hat.transform.localPosition = new Vector3(0f, 1.82f, 0f);
            hat.transform.localScale = new Vector3(0.75f, 0.04f, 0.75f);
            hat.GetComponent<Renderer>().sharedMaterial = MakeMat("Hat", new Color(0.95f, 0.8f, 0.35f));

            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Face";
            Object.DestroyImmediate(visor.GetComponent<Collider>());
            visor.transform.SetParent(player.transform, false);
            visor.transform.localPosition = new Vector3(0f, 1.5f, 0.3f);
            visor.transform.localScale = new Vector3(0.4f, 0.12f, 0.1f);
            visor.GetComponent<Renderer>().sharedMaterial = MakeMat("Face", new Color(0.1f, 0.1f, 0.12f));

            // Rod: a pivot at the hand; the rod points along the pivot's up axis.
            rodPivot = new GameObject("RodPivot").transform;
            rodPivot.SetParent(player.transform, false);
            rodPivot.localPosition = new Vector3(0.45f, 1.1f, 0.25f);
            rodPivot.localRotation = Quaternion.Euler(40f, 0f, 0f);

            var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rod.name = "Rod";
            Object.DestroyImmediate(rod.GetComponent<Collider>());
            rod.transform.SetParent(rodPivot, false);
            rod.transform.localPosition = new Vector3(0f, 1f, 0f);
            rod.transform.localScale = new Vector3(0.04f, 1f, 0.04f); // 2 m long
            rod.GetComponent<Renderer>().sharedMaterial = MakeMat("Rod", new Color(0.45f, 0.3f, 0.15f));

            rodTip = new GameObject("RodTip").transform;
            rodTip.SetParent(rodPivot, false);
            rodTip.localPosition = new Vector3(0f, 2f, 0f);
            return player;
        }

        private static Bobber BuildBobber()
        {
            var root = new GameObject("Bobber");
            var red = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            red.name = "Float";
            Object.DestroyImmediate(red.GetComponent<Collider>());
            red.transform.SetParent(root.transform, false);
            red.transform.localScale = Vector3.one * 0.22f;
            red.GetComponent<Renderer>().sharedMaterial = MakeMat("BobberRed", new Color(0.9f, 0.15f, 0.12f));
            var white = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            white.name = "Top";
            Object.DestroyImmediate(white.GetComponent<Collider>());
            white.transform.SetParent(root.transform, false);
            white.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            white.transform.localScale = Vector3.one * 0.13f;
            white.GetComponent<Renderer>().sharedMaterial = MakeMat("BobberWhite", Color.white);
            var bobber = root.AddComponent<Bobber>();
            root.SetActive(false);
            return bobber;
        }

        // ---------------------------------------------------------------- UI
        private static Font font;
        private static Sprite roundSprite;

        private static void BuildUI(FishingController fishing, Camera cam, GameObject marketGo)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var canvasRt = canvasGo.GetComponent<RectTransform>();

            Color panelColor = new Color(0.05f, 0.08f, 0.12f, 0.75f);

            // ===== HUD =====
            var hud = Ui("HUD", canvasRt);
            Stretch(hud);
            var hudCtrl = hud.gameObject.AddComponent<HUDController>();

            var cashPanel = Img("CashPanel", hud, panelColor, roundSprite);
            Place(cashPanel.rectTransform, new Vector2(0, 1), new Vector2(24, -24), new Vector2(300, 64));
            var cashText = Txt("CashText", cashPanel.rectTransform, "$0", 38, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.25f));
            Stretch(cashText.rectTransform, 18, 0);
            cashText.fontStyle = FontStyle.Bold;

            var equip = Txt("EquipmentText", hud, "Rod: Twig Rod", 20, TextAnchor.UpperLeft, Color.white);
            Place(equip.rectTransform, new Vector2(0, 1), new Vector2(30, -96), new Vector2(600, 30));
            Shadow(equip);

            var islandText = Txt("IslandText", hud, "Starter Island", 32, TextAnchor.MiddleCenter, Color.white);
            Place(islandText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(600, 50));
            islandText.fontStyle = FontStyle.Bold;
            Shadow(islandText);

            var cross = Img("Crosshair", hud, new Color(1, 1, 1, 0.6f), knob);
            Place(cross.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8));

            var message = Txt("MessageText", hud, "", 30, TextAnchor.MiddleCenter, Color.white);
            Place(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(900, 50));
            Shadow(message);

            var prompt = Txt("PromptText", hud, "", 24, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.95f));
            Place(prompt.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(1000, 40));
            Shadow(prompt);

            var powerBg = Img("CastPower", hud, panelColor, roundSprite);
            Place(powerBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(360, 22));
            var powerFill = Img("Fill", powerBg.rectTransform, new Color(0.3f, 0.85f, 1f), roundSprite);
            Stretch(powerFill.rectTransform, 3, 3);
            powerFill.type = Image.Type.Filled;
            powerFill.fillMethod = Image.FillMethod.Horizontal;
            powerFill.fillAmount = 0.5f;

            var bite = Txt("BiteText", hud, "!", 96, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.2f));
            Place(bite.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 140));
            bite.fontStyle = FontStyle.Bold;
            var biteOutline = bite.gameObject.AddComponent<Outline>();
            biteOutline.effectColor = new Color(0.4f, 0.1f, 0f);
            biteOutline.effectDistance = new Vector2(3, -3);

            Set(hudCtrl, "fishing", fishing);
            Set(hudCtrl, "worldCamera", cam);
            Set(hudCtrl, "cashText", cashText);
            Set(hudCtrl, "islandText", islandText);
            Set(hudCtrl, "equipmentText", equip);
            Set(hudCtrl, "promptText", prompt);
            Set(hudCtrl, "messageText", message);
            Set(hudCtrl, "biteText", bite);
            Set(hudCtrl, "castPowerRoot", powerBg.gameObject);
            Set(hudCtrl, "castPowerFill", powerFill);

            // ===== Catch popup =====
            var popupRoot = Ui("CatchPopup", canvasRt);
            Stretch(popupRoot);
            var popup = popupRoot.gameObject.AddComponent<CatchPopup>();
            var card = Img("Card", popupRoot, new Color(0.06f, 0.1f, 0.16f, 0.92f), roundSprite);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(440, 380));
            var group = card.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var header = Txt("Header", card.rectTransform, "You caught a", 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.7f));
            Place(header.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(400, 30));
            var pIcon = Img("Icon", card.rectTransform, Color.white, null);
            Place(pIcon.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -58), new Vector2(140, 140));
            pIcon.preserveAspect = true;
            var pName = Txt("Name", card.rectTransform, "Fish", 38, TextAnchor.MiddleCenter, Color.white);
            Place(pName.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -205), new Vector2(420, 46));
            pName.fontStyle = FontStyle.Bold;
            Shadow(pName);
            var pRarity = Txt("Rarity", card.rectTransform, "COMMON", 20, TextAnchor.MiddleCenter, Color.white);
            Place(pRarity.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -255), new Vector2(420, 26));
            var pWeight = Txt("Weight", card.rectTransform, "0.00 kg", 28, TextAnchor.MiddleLeft, Color.white);
            Place(pWeight.rectTransform, new Vector2(0.5f, 0), new Vector2(-95, 38), new Vector2(190, 40));
            var pValue = Txt("Value", card.rectTransform, "$0", 30, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.25f));
            Place(pValue.rectTransform, new Vector2(0.5f, 0), new Vector2(95, 38), new Vector2(190, 40));
            pValue.fontStyle = FontStyle.Bold;
            var newTag = Img("NewTag", card.rectTransform, new Color(1f, 0.25f, 0.3f), roundSprite);
            Place(newTag.rectTransform, new Vector2(1, 1), new Vector2(-50, -36), new Vector2(96, 40));
            newTag.rectTransform.localRotation = Quaternion.Euler(0, 0, -12f);
            var newText = Txt("Text", newTag.rectTransform, "NEW!", 24, TextAnchor.MiddleCenter, Color.white);
            Stretch(newText.rectTransform);
            newText.fontStyle = FontStyle.Bold;

            Set(popup, "card", card.rectTransform);
            Set(popup, "canvasGroup", group);
            Set(popup, "icon", pIcon);
            Set(popup, "nameText", pName);
            Set(popup, "rarityText", pRarity);
            Set(popup, "weightText", pWeight);
            Set(popup, "valueText", pValue);
            Set(popup, "newTag", newTag.gameObject);

            // ===== Inventory =====
            var invRoot = Ui("InventoryUI", canvasRt);
            Stretch(invRoot);
            var invUi = invRoot.gameObject.AddComponent<InventoryUI>();
            var panel = Img("Panel", invRoot, new Color(0.05f, 0.08f, 0.12f, 0.92f), roundSprite);
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(1f, 0.5f);
            prt.pivot = new Vector2(1f, 0.5f);
            prt.anchoredPosition = new Vector2(-30f, 0f);
            prt.sizeDelta = new Vector2(600f, 800f);

            var title = Txt("Title", prt, "Inventory (0)", 34, TextAnchor.MiddleLeft, Color.white);
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(24, -16), new Vector2(400, 50));
            title.fontStyle = FontStyle.Bold;
            var closeHint = Txt("CloseHint", prt, "[Tab] close", 18, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.6f));
            Place(closeHint.rectTransform, new Vector2(1, 1), new Vector2(-24, -28), new Vector2(200, 30), new Vector2(1, 1));
            var total = Txt("Total", prt, "Inventory value: $0", 26, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.25f));
            Place(total.rectTransform, new Vector2(0, 0), new Vector2(24, 20), new Vector2(550, 44), new Vector2(0, 0));

            // Scroll view
            var scrollRt = Ui("Scroll", prt);
            scrollRt.anchorMin = new Vector2(0, 0); scrollRt.anchorMax = new Vector2(1, 1);
            scrollRt.offsetMin = new Vector2(16, 76); scrollRt.offsetMax = new Vector2(-16, -76);
            scrollRt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.25f);
            scrollRt.gameObject.AddComponent<RectMask2D>();
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30f;
            var content = Ui("Content", scrollRt);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 6;
            vlg.childControlHeight = true; vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = scrollRt;

            var empty = Txt("EmptyLabel", scrollRt, "No fish yet. Go catch some!", 24, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.5f));
            Stretch(empty.rectTransform);

            // Row template
            var row = Img("RowTemplate", content, new Color(1, 1, 1, 0.06f), roundSprite);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 72;
            var rowComp = row.gameObject.AddComponent<InventoryRow>();
            var rIcon = Img("Icon", row.rectTransform, Color.white, null);
            Place(rIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(60, 60), new Vector2(0, 0.5f));
            rIcon.preserveAspect = true;
            var rName = Txt("Name", row.rectTransform, "Fish", 24, TextAnchor.LowerLeft, Color.white);
            Place(rName.rectTransform, new Vector2(0, 0.5f), new Vector2(82, 2), new Vector2(230, 32), new Vector2(0, 0));
            rName.fontStyle = FontStyle.Bold;
            var rRarity = Txt("Rarity", row.rectTransform, "Common", 17, TextAnchor.UpperLeft, Color.white);
            Place(rRarity.rectTransform, new Vector2(0, 0.5f), new Vector2(82, -2), new Vector2(230, 26), new Vector2(0, 1));
            var rWeight = Txt("Weight", row.rectTransform, "0.00 kg", 22, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.85f));
            Place(rWeight.rectTransform, new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(130, 40), new Vector2(1, 0.5f));
            var rValue = Txt("Value", row.rectTransform, "$0", 24, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.25f));
            Place(rValue.rectTransform, new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(120, 40), new Vector2(1, 0.5f));
            rValue.fontStyle = FontStyle.Bold;
            Set(rowComp, "icon", rIcon);
            Set(rowComp, "nameText", rName);
            Set(rowComp, "rarityText", rRarity);
            Set(rowComp, "weightText", rWeight);
            Set(rowComp, "valueText", rValue);

            Set(invUi, "panel", panel.gameObject);
            Set(invUi, "rowContainer", content);
            Set(invUi, "rowTemplate", rowComp);
            Set(invUi, "titleText", title);
            Set(invUi, "totalText", total);
            Set(invUi, "emptyLabel", empty.gameObject);

            BuildMinigameUI(canvasRt, fishing);
            BuildMarketUI(canvasRt, hudCtrl, marketGo);
            BuildShop(canvasRt, hudCtrl);

            // Messages ("Sold everything for $72!") draw on top of every menu.
            message.transform.SetParent(canvasRt, true);
            message.transform.SetAsLastSibling();

            // Player can press E on nearby interactables.
            var interactor = fishing.gameObject.AddComponent<PlayerInteractor>();
            Set(interactor, "hud", hudCtrl);
            Set(interactor, "fishing", fishing);
        }

        // ===== Phase 2: reel minigame bar =====
        private static void BuildMinigameUI(RectTransform canvasRt, FishingController fishing)
        {
            var mgRoot = Ui("ReelMinigame", canvasRt);
            Stretch(mgRoot);
            var minigame = mgRoot.gameObject.AddComponent<FishingMinigame>();

            var panel = Img("Panel", mgRoot, new Color(0.05f, 0.08f, 0.12f, 0.85f), roundSprite);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(330, 20), new Vector2(190, 560));

            var title = Txt("Title", panel.rectTransform, "Reel it in!", 24, TextAnchor.MiddleCenter, Color.white);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(180, 34));
            title.fontStyle = FontStyle.Bold;
            Shadow(title);

            // The bar the zone and fish move along.
            var bar = Img("Bar", panel.rectTransform, new Color(0.1f, 0.3f, 0.45f, 0.9f), roundSprite);
            Place(bar.rectTransform, new Vector2(0.5f, 0), new Vector2(-22, 24), new Vector2(76, 480));

            var zone = Img("Zone", bar.rectTransform, new Color(0.3f, 0.95f, 0.4f, 0.6f), roundSprite);
            zone.rectTransform.anchorMin = new Vector2(0, 0);
            zone.rectTransform.anchorMax = new Vector2(1, 0);
            zone.rectTransform.pivot = new Vector2(0.5f, 0);
            zone.rectTransform.sizeDelta = new Vector2(-8, 120);
            zone.rectTransform.anchoredPosition = Vector2.zero;

            var fishMarker = Ui("Fish", bar.rectTransform);
            fishMarker.anchorMin = fishMarker.anchorMax = new Vector2(0.5f, 0);
            fishMarker.pivot = new Vector2(0.5f, 0.5f);
            fishMarker.sizeDelta = new Vector2(64, 64);
            var fishIcon = Img("Icon", fishMarker, Color.white, null);
            Stretch(fishIcon.rectTransform);
            fishIcon.preserveAspect = true;

            // Progress meter on the right.
            var progBg = Img("Progress", panel.rectTransform, new Color(0, 0, 0, 0.5f), roundSprite);
            Place(progBg.rectTransform, new Vector2(0.5f, 0), new Vector2(50, 24), new Vector2(26, 480));
            var progFill = Img("Fill", progBg.rectTransform, new Color(0.35f, 1f, 0.45f), roundSprite);
            Stretch(progFill.rectTransform, 3, 3);
            progFill.type = Image.Type.Filled;
            progFill.fillMethod = Image.FillMethod.Vertical;
            progFill.fillOrigin = (int)Image.OriginVertical.Bottom;

            Set(minigame, "root", panel.gameObject);
            Set(minigame, "barArea", bar.rectTransform);
            Set(minigame, "zone", zone.rectTransform);
            Set(minigame, "zoneImage", zone);
            Set(minigame, "fishMarker", fishMarker);
            Set(minigame, "fishIcon", fishIcon);
            Set(minigame, "progressFill", progFill);
            Set(minigame, "titleText", title);
            Set(fishing, "minigame", minigame);
        }

        // ===== Phase 3: Fish Market sell menu =====
        private static void BuildMarketUI(RectTransform canvasRt, HUDController hud, GameObject marketGo)
        {
            var root = Ui("MarketUI", canvasRt);
            Stretch(root);
            var marketUi = root.gameObject.AddComponent<MarketUI>();

            var panel = Img("Panel", root, new Color(0.05f, 0.08f, 0.12f, 0.95f), roundSprite);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 820));
            panel.raycastTarget = true;
            var prt = panel.rectTransform;

            var title = Txt("Title", prt, "Fish Market", 40, TextAnchor.MiddleLeft, Color.white);
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(28, -18), new Vector2(400, 54));
            title.fontStyle = FontStyle.Bold;
            var value = Txt("ValueText", prt, "Inventory value: $0", 26, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.25f));
            Place(value.rectTransform, new Vector2(0, 1), new Vector2(30, -74), new Vector2(500, 36));

            Button close = MakeButton("CloseButton", prt, "X", new Color(0.6f, 0.2f, 0.2f));
            Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(52, 52));

            Button sellAll = MakeButton("SellAllButton", prt, "Sell All", new Color(0.2f, 0.6f, 0.25f));
            Place(sellAll.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(300, 64));

            var hint = Txt("Hint", prt, "[E] / [Esc] close", 18, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.5f));
            Place(hint.rectTransform, new Vector2(1, 0), new Vector2(-24, 40), new Vector2(220, 30));

            // Scroll list
            var scrollRt = Ui("Scroll", prt);
            scrollRt.anchorMin = Vector2.zero; scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(20, 104); scrollRt.offsetMax = new Vector2(-20, -116);
            var scrollBg = scrollRt.gameObject.AddComponent<Image>();
            scrollBg.color = new Color(0, 0, 0, 0.25f);
            scrollRt.gameObject.AddComponent<RectMask2D>();
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30f;
            var content = Ui("Content", scrollRt);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 6;
            vlg.childControlHeight = true; vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = scrollRt;

            var empty = Txt("EmptyLabel", scrollRt, "You have no fish to sell.", 24, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.5f));
            Stretch(empty.rectTransform);

            // Row template with a Sell button
            var row = Img("RowTemplate", content, new Color(1, 1, 1, 0.06f), roundSprite);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 72;
            var rowComp = row.gameObject.AddComponent<InventoryRow>();
            var rIcon = Img("Icon", row.rectTransform, Color.white, null);
            Place(rIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(60, 60), new Vector2(0, 0.5f));
            rIcon.preserveAspect = true;
            var rName = Txt("Name", row.rectTransform, "Fish", 24, TextAnchor.LowerLeft, Color.white);
            Place(rName.rectTransform, new Vector2(0, 0.5f), new Vector2(82, 2), new Vector2(230, 32), new Vector2(0, 0));
            rName.fontStyle = FontStyle.Bold;
            var rRarity = Txt("Rarity", row.rectTransform, "Common", 17, TextAnchor.UpperLeft, Color.white);
            Place(rRarity.rectTransform, new Vector2(0, 0.5f), new Vector2(82, -2), new Vector2(230, 26), new Vector2(0, 1));
            var rWeight = Txt("Weight", row.rectTransform, "0.00 kg", 22, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.85f));
            Place(rWeight.rectTransform, new Vector2(1, 0.5f), new Vector2(-270, 0), new Vector2(130, 40), new Vector2(1, 0.5f));
            var rValue = Txt("Value", row.rectTransform, "$0", 24, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.25f));
            Place(rValue.rectTransform, new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(110, 40), new Vector2(1, 0.5f));
            rValue.fontStyle = FontStyle.Bold;
            Button rSell = MakeButton("SellButton", row.rectTransform, "Sell", new Color(0.2f, 0.6f, 0.25f));
            Place(rSell.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(110, 48), new Vector2(1, 0.5f));
            Set(rowComp, "icon", rIcon);
            Set(rowComp, "nameText", rName);
            Set(rowComp, "rarityText", rRarity);
            Set(rowComp, "weightText", rWeight);
            Set(rowComp, "valueText", rValue);
            Set(rowComp, "sellButton", rSell);

            Set(marketUi, "panel", panel.gameObject);
            Set(marketUi, "rowContainer", content);
            Set(marketUi, "rowTemplate", rowComp);
            Set(marketUi, "valueText", value);
            Set(marketUi, "emptyLabel", empty.gameObject);
            Set(marketUi, "sellAllButton", sellAll);
            Set(marketUi, "closeButton", close);
            Set(marketUi, "hud", hud);

            // The market stand itself.
            var market = marketGo.AddComponent<MarketManager>();
            Set(market, "marketUI", marketUi);
            if (marketGo.GetComponentInChildren<Collider>() == null) marketGo.AddComponent<BoxCollider>();

            // Sign above the stand.
            var signCanvasGo = new GameObject("MarketSign", typeof(RectTransform));
            signCanvasGo.transform.SetParent(marketGo.transform, false);
            var signCanvas = signCanvasGo.AddComponent<Canvas>();
            signCanvas.renderMode = RenderMode.WorldSpace;
            var srt = (RectTransform)signCanvasGo.transform;
            srt.sizeDelta = new Vector2(400, 90);
            srt.position = marketGo.transform.position + Vector3.up * 5.4f;
            srt.localScale = Vector3.one * (0.01f / marketGo.transform.lossyScale.x);
            srt.rotation = Quaternion.LookRotation(srt.position - new Vector3(0f, srt.position.y, 10f));
            var signBg = Img("Bg", srt, new Color(0.05f, 0.08f, 0.12f, 0.85f), roundSprite);
            Stretch(signBg.rectTransform);
            var signText = Txt("Text", srt, "FISH MARKET", 56, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f));
            Stretch(signText.rectTransform);
            signText.fontStyle = FontStyle.Bold;
        }

        // ===== Phase 4: Tackle Shop =====
        private static void BuildShop(RectTransform canvasRt, HUDController hud)
        {
            // The stand in the world (east side of the island, opposite the market).
            Transform props = GameObject.Find("World/Island1_Starter/Props").transform;
            GameObject stand = PlaceProp("Weapon_Market_with_objects", props, new Vector3(11f, GroundTop, 3f), -150f, 4.5f, true);
            if (stand == null)
            {
                stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stand.transform.SetParent(props);
                stand.transform.position = new Vector3(11f, GroundTop + 1.5f, 3f);
                stand.transform.localScale = new Vector3(4f, 3f, 3f);
            }
            stand.name = "TackleShop";
            if (stand.GetComponentInChildren<Collider>() == null) stand.AddComponent<BoxCollider>();
            AddSign(stand, "TACKLE SHOP");

            // The window.
            var root = Ui("ShopUI", canvasRt);
            Stretch(root);
            var shopUi = root.gameObject.AddComponent<ShopUI>();
            var panel = Img("Panel", root, new Color(0.05f, 0.08f, 0.12f, 0.95f), roundSprite);
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 820));
            panel.raycastTarget = true;
            var prt = panel.rectTransform;

            var title = Txt("Title", prt, "Tackle Shop", 40, TextAnchor.MiddleLeft, Color.white);
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(28, -18), new Vector2(400, 54));
            title.fontStyle = FontStyle.Bold;
            var cash = Txt("Cash", prt, "Cash: $0", 28, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.25f));
            Place(cash.rectTransform, new Vector2(1, 1), new Vector2(-96, -26), new Vector2(400, 40));
            Button close = MakeButton("CloseButton", prt, "X", new Color(0.6f, 0.2f, 0.2f));
            Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(52, 52));

            Button rodsTab = MakeButton("RodsTab", prt, "Rods", new Color(0.2f, 0.4f, 0.65f));
            Place(rodsTab.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(28, -84), new Vector2(180, 50));
            Button baitTab = MakeButton("BaitTab", prt, "Bait", new Color(0.2f, 0.4f, 0.65f));
            Place(baitTab.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(218, -84), new Vector2(180, 50));
            var hint = Txt("Hint", prt, "[E] / [Esc] close", 18, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.5f));
            Place(hint.rectTransform, new Vector2(1, 0), new Vector2(-24, 18), new Vector2(220, 30));

            var scrollRt = Ui("Scroll", prt);
            scrollRt.anchorMin = Vector2.zero; scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(20, 56); scrollRt.offsetMax = new Vector2(-20, -150);
            scrollRt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.25f);
            scrollRt.gameObject.AddComponent<RectMask2D>();
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30f;
            var content = Ui("Content", scrollRt);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 6;
            vlg.childControlHeight = true; vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = scrollRt;

            // Row template
            var row = Img("RowTemplate", content, new Color(1, 1, 1, 0.06f), roundSprite);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 78;
            var group = row.gameObject.AddComponent<CanvasGroup>();
            var rowComp = row.gameObject.AddComponent<ShopRow>();
            var icon = Img("Icon", row.rectTransform, Color.white, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"));
            Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(52, 52), new Vector2(0, 0.5f));
            var name = Txt("Name", row.rectTransform, "Item", 26, TextAnchor.LowerLeft, Color.white);
            Place(name.rectTransform, new Vector2(0, 0.5f), new Vector2(82, 2), new Vector2(400, 34), new Vector2(0, 0));
            name.fontStyle = FontStyle.Bold;
            var stats = Txt("Stats", row.rectTransform, "Stats", 19, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.85f));
            Place(stats.rectTransform, new Vector2(0, 0.5f), new Vector2(82, -2), new Vector2(620, 30), new Vector2(0, 1));
            stats.supportRichText = true;
            var price = Txt("Price", row.rectTransform, "$0", 24, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.25f));
            Place(price.rectTransform, new Vector2(1, 0.5f), new Vector2(-170, 0), new Vector2(200, 40), new Vector2(1, 0.5f));
            price.fontStyle = FontStyle.Bold;
            Button action = MakeButton("ActionButton", row.rectTransform, "Buy", new Color(0.2f, 0.6f, 0.25f));
            Place(action.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(140, 52), new Vector2(1, 0.5f));
            Set(rowComp, "icon", icon);
            Set(rowComp, "nameText", name);
            Set(rowComp, "statsText", stats);
            Set(rowComp, "priceText", price);
            Set(rowComp, "actionButton", action);
            Set(rowComp, "actionLabel", action.GetComponentInChildren<Text>());
            Set(rowComp, "group", group);

            Set(shopUi, "panel", panel.gameObject);
            Set(shopUi, "rowContainer", content);
            Set(shopUi, "rowTemplate", rowComp);
            Set(shopUi, "rodsTab", rodsTab);
            Set(shopUi, "baitTab", baitTab);
            Set(shopUi, "closeButton", close);
            Set(shopUi, "cashText", cash);
            Set(shopUi, "hud", hud);

            var shop = stand.AddComponent<ShopManager>();
            Set(shop, "shopUI", shopUi);
        }

        private static void AddSign(GameObject target, string label)
        {
            var signGo = new GameObject("Sign", typeof(RectTransform));
            signGo.transform.SetParent(target.transform, false);
            signGo.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var srt = (RectTransform)signGo.transform;
            srt.sizeDelta = new Vector2(400, 90);
            srt.position = target.transform.position + Vector3.up * 5.4f;
            srt.localScale = Vector3.one * (0.01f / target.transform.lossyScale.x);
            srt.rotation = Quaternion.LookRotation(srt.position - new Vector3(0f, srt.position.y, 10f));
            var bg = Img("Bg", srt, new Color(0.05f, 0.08f, 0.12f, 0.85f), roundSprite);
            Stretch(bg.rectTransform);
            var text = Txt("Text", srt, label, 56, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f));
            Stretch(text.rectTransform);
            text.fontStyle = FontStyle.Bold;
        }

        private static Button MakeButton(string name, Transform parent, string label, Color color)
        {
            var img = Img(name, parent, color, roundSprite);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;
            var text = Txt("Label", img.rectTransform, label, 26, TextAnchor.MiddleCenter, Color.white);
            Stretch(text.rectTransform);
            text.fontStyle = FontStyle.Bold;
            return button;
        }

        // ---------------------------------------------------------------- Phase 4 gear
        private static List<RodData> CreateRods()
        {
            EnsureFolder(DataDir + "/Rods");
            // name, price, luck, control, reel, color
            var defs = new (string id, string name, int price, float luck, float control, float reel, Color color)[]
            {
                ("Twig", "Twig Rod", 0, 0f, 1f, 1f, new Color(0.45f, 0.3f, 0.15f)),
                ("Bamboo", "Bamboo Rod", 300, 5f, 1.2f, 1.1f, new Color(0.75f, 0.7f, 0.35f)),
                ("Fiberglass", "Fiberglass Rod", 1500, 12f, 1.4f, 1.25f, new Color(0.9f, 0.9f, 0.85f)),
                ("Carbon", "Carbon Rod", 6000, 20f, 1.6f, 1.4f, new Color(0.15f, 0.15f, 0.18f)),
                ("Titanium", "Titanium Rod", 25000, 30f, 1.8f, 1.6f, new Color(0.6f, 0.65f, 0.75f)),
                ("Legendary", "Legendary Rod", 100000, 45f, 2f, 1.8f, new Color(1f, 0.75f, 0.2f)),
            };
            var list = new List<RodData>();
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                string path = $"{DataDir}/Rods/Rod_{i + 1}_{d.id}.asset";
                var rod = AssetDatabase.LoadAssetAtPath<RodData>(path);
                if (rod == null)
                {
                    rod = ScriptableObject.CreateInstance<RodData>();
                    rod.displayName = d.name; rod.price = d.price; rod.tier = i + 1;
                    rod.luck = d.luck; rod.control = d.control; rod.reelSpeed = d.reel; rod.color = d.color;
                    AssetDatabase.CreateAsset(rod, path);
                }
                list.Add(rod);
            }
            return list;
        }

        private static List<BaitData> CreateBait()
        {
            EnsureFolder(DataDir + "/Bait");
            var defs = new (string id, string name, int price, float luck, float speed)[]
            {
                ("Worms", "Worms", 10, 2f, 0f),
                ("Crickets", "Crickets", 50, 5f, 0.1f),
                ("Shrimp", "Shrimp", 250, 10f, 0.2f),
                ("Squid", "Squid Chunks", 1000, 18f, 0.3f),
                ("GlowLure", "Glowing Lure Bait", 5000, 30f, 0.4f),
            };
            var list = new List<BaitData>();
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                string path = $"{DataDir}/Bait/Bait_{i + 1}_{d.id}.asset";
                var bait = AssetDatabase.LoadAssetAtPath<BaitData>(path);
                if (bait == null)
                {
                    bait = ScriptableObject.CreateInstance<BaitData>();
                    bait.displayName = d.name; bait.pricePerStack = d.price; bait.stackSize = 10;
                    bait.luckBonus = d.luck; bait.biteSpeedBonus = d.speed;
                    AssetDatabase.CreateAsset(bait, path);
                }
                list.Add(bait);
            }
            return list;
        }

        private static void SetList<T>(Object target, string field, List<T> values) where T : Object
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- helpers
        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"[Fishing] {target.GetType().Name} has no field '{field}'"); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static Material MakeMat(string name, Color color, bool unlit = false)
        {
            string path = $"{MatDir}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            if (!unlit) mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>A flat cylinder whose top surface is at topY, with a matching mesh collider.</summary>
        private static void MakeDisc(string name, Transform parent, float radius, float topY, Material mat)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = name;
            disc.transform.SetParent(parent);
            disc.transform.localScale = new Vector3(radius * 2f, 1.5f, radius * 2f); // 3 m tall
            disc.transform.position = new Vector3(0f, topY - 1.5f, 0f);
            Object.DestroyImmediate(disc.GetComponent<Collider>()); // capsule collider is wrong for a flat disc
            disc.AddComponent<MeshCollider>();
            disc.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void MakeBox(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.position = pos;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = mat;
        }

        /// <summary>Instantiates a prefab by name, scales it to targetHeight and sits it on the ground.</summary>
        private static GameObject PlaceProp(string prefabName, Transform parent, Vector3 groundPos, float yRotation, float targetHeight, bool addCollider)
        {
            GameObject prefab = FindPrefab(prefabName);
            if (prefab == null) { Debug.LogWarning($"[Fishing] Prop prefab '{prefabName}' not found, skipped."); return null; }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = groundPos;
            go.transform.rotation = Quaternion.identity;

            if (!TryGetBounds(go, out Bounds b) || b.size.y < 0.0001f) return go;
            float scale = targetHeight / b.size.y;
            go.transform.localScale = go.transform.localScale * scale;

            TryGetBounds(go, out b);
            go.transform.position += new Vector3(groundPos.x - b.center.x, groundPos.y - b.min.y, groundPos.z - b.center.z);

            if (addCollider && go.GetComponentInChildren<Collider>() == null)
            {
                TryGetBounds(go, out b);
                var col = go.AddComponent<BoxCollider>();
                Vector3 ls = go.transform.lossyScale;
                col.center = go.transform.InverseTransformPoint(b.center);
                col.size = new Vector3(b.size.x / ls.x, b.size.y / ls.y, b.size.z / ls.z);
            }
            go.transform.RotateAround(groundPos, Vector3.up, yRotation);
            return go;
        }

        private static GameObject FindPrefab(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        private static bool TryGetBounds(GameObject go, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return found;
        }

        private static RectTransform Ui(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image Img(string name, Transform parent, Color color, Sprite sprite)
        {
            var img = Ui(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            if (sprite != null && sprite == roundSprite) img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        private static Text Txt(string name, Transform parent, string text, int size, TextAnchor align, Color color)
        {
            var t = Ui(name, parent).gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static void Shadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, 0.8f);
            s.effectDistance = new Vector2(2, -2);
        }

        private static void Stretch(RectTransform rt, float padX = 0, float padY = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
        }

        /// <summary>Anchor at one point; pivot defaults to the anchor so positions read naturally.</summary>
        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
