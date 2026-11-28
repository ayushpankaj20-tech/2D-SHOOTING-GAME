// Builds all game scenes from code:
//   ZS > Rebuild ALL (Menu + 5 Levels)    ZS > Rebuild Level 1..5    ZS > Rebuild Main Menu
// Level 1 JANUARY (day), 2 MARCH (night), 3 JULY (rain), 4 SEPTEMBER (desert), 5 DECEMBER (snow). Each level = 3 waves.
// Layouts are random but seeded, so a rebuild gives the same map.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ZS.EditorTools
{
    public static class LevelBuilder
    {
        public const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        public static string ScenePathFor(int i) => $"Assets/Scenes/Level{i + 1}.unity";
        const string E = "Assets/Art/Env/";
        const float RoadHalf = 1.8f;

        enum Col { None, Circle, Box }
        enum Kind { Forest, Desert, Snow }

        class Theme
        {
            public int seed; public Kind kind;
            public string ground = "dirt_ground", road = "asphalt";
            public Color roadTint = Color.white, propTint = Color.white, carTint = new Color(0.72f, 0.7f, 0.68f), treeTint = Color.white;
            public bool vertical, night, rain, snow;
            public float light = 0.95f; public Color lightColor = new Color(1f, 0.97f, 0.9f);
            public int burningWrecks = 0, extraFires = 0, puddles = 0;
        }

        static Theme ThemeFor(int i)
        {
            switch (i)
            {
                case 1: return new Theme { seed = 303, kind = Kind.Forest, vertical = true, night = true, light = 0.13f, lightColor = new Color(0.5f, 0.58f, 1f),
                                           burningWrecks = 3, extraFires = 3 };
                case 2: return new Theme { seed = 707, kind = Kind.Forest, ground = "wet_ground", roadTint = new Color(0.72f, 0.74f, 0.8f), rain = true,
                                           light = 0.55f, lightColor = new Color(0.7f, 0.78f, 0.92f), puddles = 24, burningWrecks = 1, treeTint = new Color(0.85f, 0.95f, 0.88f) };
                case 3: return new Theme { seed = 909, kind = Kind.Desert, ground = "sand_ground", road = "asphalt_desert", vertical = true,
                                           light = 1.05f, lightColor = new Color(1f, 0.92f, 0.78f), carTint = new Color(0.82f, 0.74f, 0.64f), burningWrecks = 1 };
                case 4: return new Theme { seed = 1212, kind = Kind.Snow, ground = "snow_ground", road = "asphalt_snow", snow = true,
                                           light = 0.95f, lightColor = new Color(0.86f, 0.92f, 1f), propTint = new Color(0.93f, 0.96f, 1f), carTint = new Color(0.82f, 0.86f, 0.93f) };
                default: return new Theme { seed = 2026, kind = Kind.Forest };
            }
        }

        // ---- build state
        static System.Random rnd;
        static List<(Vector2 p, float r)> taken;
        static Transform propsRoot, groundRoot, treesRoot, scatterRoot;
        static Rect Bounds;
        static Theme T;
        static float RoadC = -6f;
        static Vector2 Camp;
        static List<Vector2> wreckSpots;

        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static TT Pick<TT>(TT[] arr) => arr[rnd.Next(arr.Length)];

        // ------------------------------------------------------------------ menu items
        [MenuItem("ZS/Rebuild ALL (Menu + 5 Levels)")]
        public static void BuildAll()
        {
            BuildMenu();
            for (int i = 0; i < Progress.Levels.Length; i++) BuildLevel(i);
            SetBuildScenes();
            EditorSceneManager.OpenScene(MenuScenePath);
        }
        [MenuItem("ZS/Rebuild Level 1 (January - Day)")] public static void L1() { BuildLevel(0); SetBuildScenes(); }
        [MenuItem("ZS/Rebuild Level 2 (March - Night)")] public static void L2() { BuildLevel(1); SetBuildScenes(); }
        [MenuItem("ZS/Rebuild Level 3 (July - Rain)")] public static void L3() { BuildLevel(2); SetBuildScenes(); }
        [MenuItem("ZS/Rebuild Level 4 (September - Desert)")] public static void L4() { BuildLevel(3); SetBuildScenes(); }
        [MenuItem("ZS/Rebuild Level 5 (December - Snow)")] public static void L5() { BuildLevel(4); SetBuildScenes(); }
        [MenuItem("ZS/Rebuild Main Menu")] public static void Menu() { BuildMenu(); SetBuildScenes(); }
        [MenuItem("ZS/Reset Saved Progress")] public static void ResetProgress() { Progress.ResetAll(); Debug.Log("[ZS] Progress reset - only Level 1 unlocked."); }
        [MenuItem("ZS/Unlock All Levels (testing)")] public static void UnlockAll() { Progress.Unlocked = Progress.Levels.Length; Debug.Log("[ZS] All levels unlocked."); }

        public static void SetBuildScenes()
        {
            var list = new List<EditorBuildSettingsScene>();
            if (File.Exists(MenuScenePath)) list.Add(new EditorBuildSettingsScene(MenuScenePath, true));
            for (int i = 0; i < Progress.Levels.Length; i++)
                if (File.Exists(ScenePathFor(i))) list.Add(new EditorBuildSettingsScene(ScenePathFor(i), true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ------------------------------------------------------------------ level
        public static void BuildLevel(int index)
        {
            T = ThemeFor(index);
            rnd = new System.Random(T.seed);
            taken = new List<(Vector2, float)>();
            wreckSpots = new List<Vector2>();
            Bounds = new Rect(-24, -24, 48, 48);
            RoadC = -6f;
            Camp = T.vertical ? new Vector2(5f, 0f) : new Vector2(0f, 5f);

            var enemyPrefabs = GameSceneBuilder.BuildEnemyPrefabs();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var core = GameSceneBuilder.BuildCore(Bounds, GameSceneBuilder.CameraSize, enemyPrefabs, Camp + (T.vertical ? new Vector2(-1.8f, 0f) : new Vector2(0f, -1.8f)));
            core.spawner.spawning = false;
            core.light.intensity = T.light;
            core.light.color = T.lightColor;
            if (T.night) GameSceneBuilder.AddFlashlight(core.player);

            var wm = new GameObject("WaveManager").AddComponent<ZS.WaveManager>();
            wm.levelIndex = index;
            //                     HP     speed  damage  health drops
            float[,] tune = { { 0.8f, 0.85f, 0.8f, 3.0f },    // 1 JANUARY   easy: medium-speed zombies, lots of health
                              { 1.0f, 0.95f, 1.0f, 1.8f },    // 2 MARCH     medium
                              { 1.15f, 1.0f, 1.2f, 1.5f },    // 3 JULY      boss rush, not too hard
                              { 1.4f, 1.1f, 1.5f, 1.5f },     // 4 SEPTEMBER hard + new zombies
                              { 1.75f, 1.2f, 1.9f, 1.25f } };  // 5 DECEMBER  extreme
            int ti = Mathf.Clamp(index, 0, 4);
            wm.levelHpMultiplier = tune[ti, 0];
            wm.enemySpeedMultiplier = tune[ti, 1];
            wm.enemyDamageMultiplier = tune[ti, 2];
            wm.healthDropMultiplier = tune[ti, 3];
            wm.enemyPrefabs = enemyPrefabs;
            wm.spawner = core.spawner;
            wm.waves = Waves(index);
            AudioBuilder.BuildMusic("level" + (index + 1));

            groundRoot = new GameObject("Ground").transform;
            propsRoot = new GameObject("Props").transform;
            treesRoot = new GameObject("Trees").transform;
            scatterRoot = new GameObject("Scatter").transform;

            BuildGround();
            BuildRoad();
            BuildCamp(Camp, true);
            BuildWrecks();
            BuildCover();
            BuildForest();
            BuildScatter();
            BuildFires();
            BuildWeather(core.light);

            EditorSceneManager.SaveScene(scene, ScenePathFor(index));
            Debug.Log($"[ZS] Level {index + 1} ({Progress.Levels[index].month}) rebuilt.");
        }

        // ------------------------------------------------------------------ waves (harder each level)
        static ZS.SpawnGroup G(string enemy, int count, float delay, float interval, float hp = 1f, float scale = 1f)
            => new ZS.SpawnGroup { enemy = enemy, count = count, delay = delay, interval = interval, hpMultiplier = hp, scaleMultiplier = scale };

        static ZS.WaveDef W(int maxAlive, params ZS.SpawnGroup[] g) => new ZS.WaveDef { maxAlive = maxAlive, groups = g };

        /// <summary>
        /// 3 waves per level, wave 3 is the BOSS FIGHT.
        /// L1 easy, L2 medium, L3 boss rush (Butcher, Stalker, then Hive Queen), L4 hard with Bloater/Headless/Eater,
        /// L5 extreme with all 4 new zombies (+ Splitter) and two bosses.
        /// </summary>
        static ZS.WaveDef[] Waves(int L)
        {
            switch (L)
            {
                case 0: return new[]   // JANUARY
                {
                    W(12, G("Zombie", 10, 0f, 1.4f), G("BugSwarmer", 6, 8f, 0.7f), G("Runner", 3, 14f, 2.5f)),
                    W(16, G("Zombie", 14, 0f, 1.1f), G("Runner", 6, 5f, 1.6f), G("BugSwarmer", 10, 10f, 0.5f), G("Gunman", 2, 14f, 4f)),
                    W(18, G("BossButcher", 1, 3f, 1f), G("Zombie", 10, 0f, 1.2f), G("Runner", 5, 6f, 1.6f), G("BugSwarmer", 8, 14f, 0.6f)),
                };
                case 1: return new[]   // MARCH
                {
                    W(16, G("Zombie", 14, 0f, 1f), G("Runner", 6, 4f, 1.5f), G("BugSwarmer", 10, 9f, 0.45f), G("Gunman", 2, 12f, 4f)),
                    W(20, G("Zombie", 16, 0f, 0.9f), G("Runner", 8, 4f, 1.2f), G("Gunman", 4, 9f, 3f), G("BugSpitter", 4, 13f, 2f),
                          G("BugCharger", 2, 16f, 3f), G("BugSwarmer", 12, 19f, 0.35f)),
                    W(20, G("BossStalker", 1, 4f, 1f), G("Zombie", 14, 0f, 0.9f), G("Runner", 8, 5f, 1.3f), G("Gunman", 3, 10f, 3f),
                          G("BugCharger", 2, 14f, 3f), G("Brute", 1, 18f, 1f)),
                };
                case 2: return new[]   // JULY: the last two bosses come back, then a new one
                {
                    W(18, G("BossButcher", 1, 5f, 1f), G("Zombie", 14, 0f, 1f), G("Runner", 6, 4f, 1.5f), G("BugSwarmer", 10, 10f, 0.45f)),
                    W(20, G("BossStalker", 1, 5f, 1f), G("Zombie", 14, 0f, 0.9f), G("Runner", 8, 3f, 1.2f), G("Gunman", 4, 9f, 3f),
                          G("BugSpitter", 4, 13f, 2f)),
                    W(22, G("BossQueen", 1, 3f, 1f), G("BugSwarmer", 16, 0f, 0.4f), G("BugSpitter", 4, 8f, 2.5f), G("BugCharger", 4, 12f, 2.5f),
                          G("Zombie", 10, 4f, 1f)),
                };
                case 3: return new[]   // SEPTEMBER: hard + Bloater, Headless, Eater
                {
                    W(22, G("Eater", 5, 0f, 0.3f), G("Zombie", 18, 1f, 0.8f), G("Runner", 10, 4f, 1.1f), G("Bloater", 4, 8f, 3f),
                          G("Gunman", 4, 10f, 3f), G("BugSwarmer", 12, 14f, 0.35f)),
                    W(24, G("Eater", 5, 0f, 0.3f), G("Zombie", 18, 1f, 0.7f), G("Runner", 10, 3f, 1f), G("Headless", 6, 6f, 1.8f),
                          G("Bloater", 5, 9f, 2.5f), G("Gunman", 5, 10f, 2.5f), G("BugSpitter", 5, 13f, 2f), G("BugCharger", 4, 16f, 2.5f), G("Brute", 2, 20f, 5f)),
                    W(26, G("BossWarlord", 1, 3f, 1f), G("Headless", 6, 0f, 1.5f), G("Bloater", 5, 6f, 2.5f), G("Zombie", 14, 2f, 0.8f),
                          G("Runner", 10, 5f, 1f), G("Gunman", 4, 10f, 3f), G("Brute", 2, 16f, 5f)),
                };
                default: return new[]  // DECEMBER: extreme, every zombie type
                {
                    W(26, G("Eater", 6, 0f, 0.3f), G("Zombie", 20, 1f, 0.6f), G("Runner", 12, 3f, 0.9f), G("Bloater", 5, 6f, 2.5f),
                          G("Headless", 5, 8f, 2f), G("Splitter", 4, 10f, 2.5f), G("BugSwarmer", 14, 12f, 0.3f)),
                    W(28, G("Eater", 5, 0f, 0.3f), G("Zombie", 22, 1f, 0.6f), G("Runner", 12, 3f, 0.8f), G("Headless", 8, 5f, 1.5f),
                          G("Bloater", 6, 7f, 2f), G("Splitter", 6, 9f, 2f), G("Gunman", 6, 10f, 2.5f), G("BugSpitter", 6, 12f, 2f),
                          G("BugCharger", 5, 14f, 2f), G("Brute", 3, 18f, 4f)),
                    W(30, G("BossFrost", 1, 3f, 1f), G("BossWarlord", 1, 28f, 1f, hp: 0.6f), G("Splitter", 5, 4f, 2f), G("Headless", 8, 6f, 1.5f),
                          G("Bloater", 6, 8f, 2f), G("Zombie", 16, 0f, 0.7f), G("Runner", 12, 5f, 0.9f), G("Brute", 3, 14f, 5f)),
                };
            }
        }

        // ------------------------------------------------------------------ main menu scene
        public static void BuildMenu()
        {
            T = new Theme { seed = 4242, kind = Kind.Forest, light = 0.42f, lightColor = new Color(0.75f, 0.68f, 0.95f) };
            rnd = new System.Random(T.seed);
            taken = new List<(Vector2, float)>();
            wreckSpots = new List<Vector2>();
            Bounds = new Rect(-18, -12, 36, 24);
            RoadC = -5.5f;
            Camp = new Vector2(0, 1.5f);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0, 0, -10);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 6.5f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<ZS.MenuCamera>();
            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global; light.intensity = T.light; light.color = T.lightColor;
            GameSceneBuilder.BuildFxLibrary();
            GameSceneBuilder.BuildSkin();
            AudioBuilder.BuildLibrary();
            AudioBuilder.BuildMusic("menu", 0.3f);
            new GameObject("MainMenuUI").AddComponent<ZS.MainMenuUI>();

            groundRoot = new GameObject("Ground").transform;
            propsRoot = new GameObject("Props").transform;
            treesRoot = new GameObject("Trees").transform;
            scatterRoot = new GameObject("Scatter").transform;
            BuildGround();
            BuildRoad();
            BuildCamp(Camp, false);
            BuildWrecks();
            BuildForest();
            BuildScatter();

            // wandering enemies in the background
            var prefabs = GameSceneBuilder.BuildEnemyPrefabs();
            string[] wanderers = { "Zombie", "Zombie", "Zombie", "Runner", "Brute", "Gunman", "BugSwarmer", "BugSwarmer", "BugCharger", "Zombie" };
            for (int i = 0; i < wanderers.Length; i++)
            {
                GameObject prefab = null; foreach (var p in prefabs) if (p.name == wanderers[i]) prefab = p;
                if (prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.transform.position = new Vector3(R(-14, 14), R(-9, 9), 0);
                var ec = go.GetComponent<ZS.EnemyChase>();
                var mw = go.AddComponent<ZS.MenuWanderer>();
                mw.body = ec.body; mw.frames = ec.walkFrames; mw.fps = ec.walkFps; mw.speed = ec.moveSpeed * 0.6f;
                Object.DestroyImmediate(go.GetComponent<ZS.EnemyHealth>());
                Object.DestroyImmediate(ec);
                Object.DestroyImmediate(go.GetComponent<Collider2D>());
                Object.DestroyImmediate(go.GetComponent<Rigidbody2D>());
            }
            EditorSceneManager.SaveScene(scene, MenuScenePath);
            Debug.Log("[ZS] Main menu rebuilt.");
        }

        // ------------------------------------------------------------------ layout pieces
        static void BuildGround()
        {
            var g = new GameObject("GroundTile");
            g.transform.SetParent(groundRoot);
            g.transform.localScale = Vector3.one * 2f;          // 256px tile -> 4 world units
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = GameSceneBuilder.Sprite(E + "Ground/" + T.ground + ".png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = Bounds.size / 2f + Vector2.one * 2f;
            sr.sortingOrder = -100;
            g.transform.position = Bounds.center;

            float area = Bounds.width * Bounds.height / (48f * 48f);
            int Cnt(int n) => Mathf.RoundToInt(n * area);
            if (T.kind == Kind.Forest)
            {
                string[] grass = { "patch_grass_0", "patch_grass_1", "patch_grass_2" };
                string[] dry = { "patch_dry_0", "patch_dry_1" };
                Color gt = T.rain ? new Color(0.85f, 1f, 0.85f) : Color.white;
                for (int i = 0; i < Cnt(55); i++)
                    Decal(E + "Ground/" + Pick(grass) + ".png", RandomPoint(1f), R(2.5f, 5.5f), R(0, 360), -98, new Color(gt.r, gt.g, gt.b, R(0.75f, 1f)), groundRoot);
                for (int i = 0; i < Cnt(18); i++)
                    Decal(E + "Ground/" + Pick(dry) + ".png", RandomPoint(1f), R(2f, 4f), R(0, 360), -97, new Color(1, 1, 1, 0.85f), groundRoot);
            }
            else if (T.kind == Kind.Desert)
            {
                for (int i = 0; i < Cnt(32); i++)
                    Decal(E + $"Ground/patch_sand_dark_{rnd.Next(3)}.png", RandomPoint(1f), R(2.5f, 6f), R(0, 360), -98, new Color(1, 1, 1, R(0.5f, 0.85f)), groundRoot);
                for (int i = 0; i < Cnt(22); i++)
                    Decal(E + $"Ground/patch_sand_light_{rnd.Next(2)}.png", RandomPoint(1f), R(2f, 5f), R(0, 360), -98, new Color(1, 1, 1, R(0.6f, 0.9f)), groundRoot);
                for (int i = 0; i < Cnt(10); i++)
                    Decal(E + $"Ground/patch_dry_{rnd.Next(2)}.png", RandomPoint(1f), R(1.5f, 3f), R(0, 360), -97, new Color(1, 1, 1, 0.7f), groundRoot);
            }
            else
            {
                for (int i = 0; i < Cnt(42); i++)
                    Decal(E + $"Ground/patch_snow_{rnd.Next(3)}.png", RandomPoint(1f), R(2.5f, 6f), R(0, 360), -98, new Color(1, 1, 1, R(0.7f, 1f)), groundRoot);
                for (int i = 0; i < Cnt(12); i++)
                    Decal(E + $"Ground/patch_ice_{rnd.Next(2)}.png", RandomPoint(2f), R(2f, 4f), R(0, 360), -97, new Color(1, 1, 1, 0.75f), groundRoot);
            }
            for (int i = 0; i < T.puddles; i++)
                Decal(E + $"Ground/puddle_{rnd.Next(3)}.png", RandomPoint(2f), R(1.4f, 3.2f), R(0, 360), -96, new Color(1, 1, 1, R(0.75f, 0.95f)), groundRoot);
        }

        static Vector2 RoadPt(float along, float across) => T.vertical ? new Vector2(RoadC + across, along) : new Vector2(along, RoadC + across);
        static float AlongMin => T.vertical ? Bounds.yMin : Bounds.xMin;
        static float AlongMax => T.vertical ? Bounds.yMax : Bounds.xMax;

        static void BuildRoad()
        {
            float len = (AlongMax - AlongMin) + 2f;
            float mid = (AlongMax + AlongMin) / 2f;
            float rot = T.vertical ? 90f : 0f;
            var road = new GameObject("Road");
            road.transform.SetParent(groundRoot);
            road.transform.SetPositionAndRotation(RoadPt(mid, 0), Quaternion.Euler(0, 0, rot));
            var sr = road.AddComponent<SpriteRenderer>();
            sr.sprite = GameSceneBuilder.Sprite(E + "Ground/" + T.road + ".png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(len, RoadHalf * 2f);
            sr.sortingOrder = -95; sr.color = T.roadTint;

            var edge = GameSceneBuilder.Sprite(E + "Ground/road_edge.png");
            for (int s = -1; s <= 1; s += 2)
            {
                var e = new GameObject("RoadEdge");
                e.transform.SetParent(groundRoot);
                e.transform.SetPositionAndRotation(RoadPt(mid, s * (RoadHalf + 0.15f)), Quaternion.Euler(0, 0, rot));
                var esr = e.AddComponent<SpriteRenderer>();
                esr.sprite = edge; esr.drawMode = SpriteDrawMode.Tiled;
                esr.size = new Vector2(len, 0.3f); esr.flipY = s > 0; esr.sortingOrder = -94;
            }
            var dash = GameSceneBuilder.Sprite(E + "Ground/lane_dash.png");
            for (float x = AlongMin; x < AlongMax; x += 2.2f)
            {
                if (rnd.NextDouble() < (T.snow ? 0.5 : 0.15)) continue;   // worn-off / snowed-over paint
                var d = new GameObject("Dash");
                d.transform.SetParent(groundRoot);
                d.transform.SetPositionAndRotation(RoadPt(x, R(-0.04f, 0.04f)), Quaternion.Euler(0, 0, rot));
                d.transform.localScale = new Vector3(2f, 1.6f, 1);
                var dsr = d.AddComponent<SpriteRenderer>();
                dsr.sprite = dash; dsr.sortingOrder = -94; dsr.color = new Color(1, 1, 1, R(0.5f, 0.9f));
            }
        }

        static void Fire(Vector2 at, float radius, float intensity, Transform parent, bool smoke)
        {
            var root = new GameObject("Fire");
            root.transform.SetParent(parent);
            root.transform.position = at;
            var l = root.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(1f, 0.6f, 0.25f);
            l.pointLightOuterRadius = radius; l.pointLightInnerRadius = 0.4f; l.intensity = intensity;
            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(root.transform, false);
            var gsr = glowGo.AddComponent<SpriteRenderer>();
            gsr.sprite = GameSceneBuilder.Sprite("Assets/Art/FX/Gen/glow.png");
            gsr.sharedMaterial = GameSceneBuilder.EnsureUnlitMaterial();
            gsr.color = new Color(1f, 0.55f, 0.2f, 0.3f); gsr.sortingOrder = -19;
            var ff = root.AddComponent<ZS.FireFlicker>(); ff.fireLight = l; ff.glow = gsr; ff.baseIntensity = intensity;
            if (smoke) root.AddComponent<ZS.SmokeEmitter>();
        }

        /// <summary>Fire light: strong at night, gentle in daylight (bright snow/sand would wash out to white).</summary>
        static float FireIntensity(float night)
        {
            if (T.night) return night;
            if (T.rain) return night * 0.55f;
            if (T.kind == Kind.Snow) return 0.22f;
            if (T.kind == Kind.Desert) return 0.3f;
            return night * 0.4f;
        }

        static void BuildCamp(Vector2 camp, bool fullCamp)
        {
            taken.Add((camp, 5f));
            Prop("Small/campfire.png", camp, 1.3f, 0, -30, Col.Circle, 0.6f, 0f, Color.white, propsRoot);
            Fire(camp, T.night ? 6f : 4.5f, FireIntensity(1.4f), propsRoot, false);
            Color tint = T.snow ? new Color(0.95f, 0.97f, 1f) : Color.white;
            Vector2 Off(float x, float y) => T.vertical ? new Vector2(y, -x) : new Vector2(x, y);
            Prop("Small/tent.png", camp + Off(-2.8f, 2.2f), 2.6f, 8, -20, Col.Box, 0.8f, 0.2f, tint, propsRoot);
            Prop("Small/tent_2.png", camp + Off(2.9f, 2.6f), 2.4f, -12, -20, Col.Box, 0.8f, 0.2f, tint, propsRoot);
            Prop("Small/logs.png", camp + Off(1.7f, -0.7f), 1.6f, 30, -20, Col.Box, 0.7f, 0.1f, tint, propsRoot);
            Prop("Props/log.png", camp + Off(-1.9f, -1.0f), 2.0f, -20, -20, Col.Box, 0.6f, 0.12f, tint, propsRoot);
            if (!fullCamp) return;
            Crate(camp + Off(3.6f, 0f), 15);
            Crate(camp + Off(4.2f, 0.85f), -10);
            ExplosiveBarrel(camp + Off(-3.9f, 0.1f));
            ExplosiveBarrel(camp + Off(-4.6f, -0.6f));
        }

        static void BuildWrecks()
        {
            string[] cars = { "car", "taxi", "police", "audi", "mini_van", "black_viper", "mini_truck", "ambulance" };
            var scorch = GameSceneBuilder.Sprite("Assets/Art/FX/Gen/scorch.png");
            float span = AlongMax - AlongMin;
            int n = Mathf.Max(3, Mathf.RoundToInt(span / 8f));
            for (int i = 0; i < n; i++)
            {
                float along = AlongMin + span * (i + 0.5f) / n + R(-1.5f, 1.5f);
                var p = RoadPt(along, R(-1.1f, 1.1f));
                if ((p - Camp).magnitude < 5.5f) continue;
                bool truck = rnd.NextDouble() < 0.18;
                string file = truck ? "Cars/truck.png" : "Cars/" + Pick(cars) + ".png";
                float baseRot = T.vertical ? (rnd.NextDouble() < 0.5 ? 0f : 180f) : (rnd.NextDouble() < 0.5 ? 90f : -90f);
                float rot = baseRot + R(-28f, 28f);
                if (rnd.NextDouble() < 0.25) rot += R(30f, 60f);   // spun out
                Prop(file, p, truck ? 4.3f : 3.3f, rot, -20, Col.Box, 0.85f, 0.28f, T.carTint, propsRoot);
                taken.Add((p, 2f));
                wreckSpots.Add(p);
                if (rnd.NextDouble() < 0.6)
                    Decal(scorch, p + Random2(0.5f), R(2.2f, 3.2f), R(0, 360), -85, new Color(1, 1, 1, 0.8f), groundRoot);
                if (rnd.NextDouble() < 0.5) ExplosiveBarrel(p + (T.vertical ? new Vector2(R(-2.6f, 2.6f), R(1.8f, 2.4f) * (rnd.NextDouble() < 0.5 ? -1 : 1))
                                                                              : new Vector2(R(1.8f, 2.4f) * (rnd.NextDouble() < 0.5 ? -1 : 1), R(-2.6f, 2.6f))));
            }
        }

        static void BuildFires()
        {
            for (int i = 0; i < T.burningWrecks && i < wreckSpots.Count; i++)
                Fire(wreckSpots[(i * 2 + 1) % wreckSpots.Count] + Random2(0.4f), 5f, FireIntensity(1.6f), propsRoot, true);
            for (int i = 0; i < T.extraFires; i++)
            {
                var p = FreePoint(3f, 2f);
                taken.Add((p, 2.5f));
                Prop("Small/campfire.png", p, 1.2f, R(0, 360), -30, Col.Circle, 0.6f, 0f, Color.white, propsRoot);
                Fire(p, 5f, FireIntensity(1.3f), propsRoot, false);
                Prop("Props/log.png", p + Random2(1.2f).normalized * 1.3f, 1.8f, R(0, 360), -20, Col.Box, 0.6f, 0.1f, Color.white, propsRoot);
            }
        }

        static void BuildCover()
        {
            string[] rocks = { "Props/rock_01.png", "Props/rock_02.png", "Props/rock_03.png" };
            for (int c = 0; c < 15; c++)
            {
                Vector2 center = FreePoint(3.5f, 2.2f);
                int n = rnd.Next(2, 5);
                for (int i = 0; i < n; i++)
                {
                    var p = center + Random2(1.8f);
                    double roll = rnd.NextDouble();
                    if (T.kind == Kind.Desert && roll >= 0.55 && roll < 0.75)
                    { Prop($"Desert/cactus_big_{rnd.Next(1, 4)}.png", p, R(1.4f, 2.2f), R(0, 360), -20, Col.Circle, 0.45f, 0.18f, Color.white, propsRoot); continue; }
                    if (T.kind == Kind.Snow && roll >= 0.55 && roll < 0.75)
                    { Prop("Snow/boulder_snow.png", p, R(1.1f, 1.5f), R(0, 360), -20, Col.Circle, 0.75f, 0.12f, Color.white, propsRoot); continue; }
                    if (roll < 0.55) Prop(Pick(rocks), p, R(1.1f, 1.9f), R(0, 360), -20, Col.Circle, 0.8f, 0.15f, T.propTint, propsRoot);
                    else if (roll < 0.75) Prop(rnd.NextDouble() < 0.5 ? "Small/boulder.png" : "Small/cracked_boulder.png", p, R(1.0f, 1.3f), R(0, 360), -20, Col.Circle, 0.75f, 0.12f, T.propTint, propsRoot);
                    else if (roll < 0.88) Prop("Props/barell_02.png", p, 0.9f, R(0, 360), -20, Col.Circle, 0.9f, 0.1f, T.propTint, propsRoot);
                    else Prop(rnd.NextDouble() < 0.5 ? "Props/tire_01.png" : "Props/tire_02.png", p, 0.75f, R(0, 360), -20, Col.Circle, 0.6f, 0.06f, T.propTint, propsRoot);
                }
                taken.Add((center, 2.4f));
            }
            for (int i = 0; i < 10; i++)
            {
                var p = FreePoint(3f, 1f);
                ExplosiveBarrel(p);
                if (rnd.NextDouble() < 0.4) ExplosiveBarrel(p + Random2(0.9f).normalized * 0.95f);
            }
            for (int i = 0; i < 9; i++)
            {
                var p = FreePoint(3f, 1.4f);
                taken.Add((p, 1.2f));
                if (rnd.NextDouble() < 0.5) Prop("Props/log.png", p, R(2f, 2.6f), R(0, 360), -20, Col.Box, 0.6f, 0.12f, T.propTint, propsRoot);
                else Prop("Props/stump.png", p, R(0.9f, 1.2f), R(0, 360), -20, Col.Circle, 0.7f, 0.08f, T.propTint, propsRoot);
            }
        }

        static void BuildForest()
        {
            float[] insets = { 1.4f, 3.7f };
            foreach (float inset in insets)
            {
                for (float t = Bounds.xMin; t <= Bounds.xMax; t += 2.4f)
                {
                    TryEdgeTree(new Vector2(t + R(-0.6f, 0.6f), Bounds.yMax - inset + R(-0.5f, 0.5f)));
                    TryEdgeTree(new Vector2(t + R(-0.6f, 0.6f), Bounds.yMin + inset + R(-0.5f, 0.5f)));
                }
                for (float t = Bounds.yMin + 3f; t <= Bounds.yMax - 3f; t += 2.4f)
                {
                    TryEdgeTree(new Vector2(Bounds.xMin + inset + R(-0.5f, 0.5f), t + R(-0.6f, 0.6f)));
                    TryEdgeTree(new Vector2(Bounds.xMax - inset + R(-0.5f, 0.5f), t + R(-0.6f, 0.6f)));
                }
            }
            int groves = Bounds.width > 40 ? 7 : 3;
            for (int g = 0; g < groves; g++)
            {
                Vector2 c = FreePoint(4.5f, 2.5f);
                int n = rnd.Next(4, 7);
                for (int i = 0; i < n; i++)
                {
                    var p = c + Random2(2.6f);
                    if (OnRoad(p, 1.2f) || !Free(p, 1.1f)) continue;
                    Tree(p, rnd.NextDouble() < 0.12);
                }
            }
        }

        static void TryEdgeTree(Vector2 p)
        {
            if (OnRoad(p, 1.6f) || !Free(p, 1.0f)) return;
            Tree(p, rnd.NextDouble() < 0.08);
        }

        static void BuildScatter()
        {
            float area = Bounds.width * Bounds.height / (48f * 48f);
            int Cnt(int n) => Mathf.RoundToInt(n * area);
            if (T.kind == Kind.Forest)
            {
                string[] bushes = { "foliage1", "foliage2_0", "foliage3_0", "foliage4", "foliage5", "foliage6", "foliage7", "foliage8", "foliage9" };
                for (int i = 0; i < Cnt(75); i++)
                {
                    var p = RandomPoint(1.5f);
                    if (OnRoad(p, 0.4f) || (p - Camp).magnitude < 3.5f) continue;
                    Prop("Bushes/" + Pick(bushes) + ".png", p, R(1.0f, 1.9f), R(0, 360), -40, Col.None, 0, 0f, T.treeTint, scatterRoot);
                }
                Scatter(Cnt(130), new[] { "Small/tallgrass.png", "Small/tallgrass.png", "Small/dryshrub.png", "Small/stone.png" }, new Color(0.85f, 0.85f, 0.8f));
            }
            else if (T.kind == Kind.Desert)
                Scatter(Cnt(110), new[] { "Small/dryshrub.png", "Small/dryshrub.png", "Small/stone.png", "Desert/cactus_small.png" }, Color.white);
            else
                Scatter(Cnt(110), new[] { "Snow/bush_dec_snow.png", "Snow/bush_dec_snow.png", "Small/stone.png", "Snow/icespikes.png" }, new Color(0.95f, 0.97f, 1f));

            var bloods = GameSceneBuilder.Frames("Assets/Art/FX", "blood_");
            for (int i = 0; i < Cnt(10) && bloods.Length > 0; i++)
                Decal(bloods[rnd.Next(bloods.Length)], RandomPoint(4f), R(0.8f, 1.4f), R(0, 360), -80, new Color(0.5f, 0.07f, 0.07f, 0.7f), groundRoot);
        }

        static void Scatter(int count, string[] files, Color tint)
        {
            for (int i = 0; i < count; i++)
            {
                var p = RandomPoint(1f);
                if (OnRoad(p, 0.1f)) continue;
                Prop(Pick(files), p, R(0.6f, 1.0f), R(-25, 25), -70, Col.None, 0, 0f, tint, scatterRoot);
            }
        }

        static void BuildWeather(Light2D globalLight)
        {
            if (!T.rain && !T.snow) return;
            var w = new GameObject("Weather").AddComponent<ZS.WeatherFX>();
            w.kind = T.rain ? ZS.WeatherFX.Kind.Rain : ZS.WeatherFX.Kind.Snow;
            w.count = T.rain ? 230 : 260;
            w.dropSprite = GameSceneBuilder.Sprite("Assets/Art/FX/Gen/" + (T.rain ? "raindrop.png" : "glow.png"));
            w.splashSprite = GameSceneBuilder.Sprite("Assets/Art/FX/Gen/ring.png");
            w.unlit = GameSceneBuilder.EnsureUnlitMaterial();
            w.globalLight = T.rain ? globalLight : null;
        }

        // ------------------------------------------------------------------ helpers
        static void Crate(Vector2 p, float rot)
        {
            var c = Prop("Small/box.png", p, 0.9f, rot, -20, Col.Box, 0.9f, 0.08f, T.propTint, propsRoot);
            var d = c.AddComponent<ZS.Destructible>();
            d.explosive = false; d.maxHealth = 35f;
        }

        static void ExplosiveBarrel(Vector2 p)
        {
            if (!Free(p, 0.5f) || OnRoad(p, -0.6f) && rnd.NextDouble() < 0.5) return;
            if (!Bounds.Contains(p)) return;
            taken.Add((p, 0.5f));
            var b = Prop("Props/barell_01.png", p, 0.95f, R(0, 360), -20, Col.Circle, 0.9f, 0.1f, Color.white, propsRoot);
            var d = b.AddComponent<ZS.Destructible>();
            d.explosive = true; d.maxHealth = 20f; d.explosionRadius = 2.6f; d.explosionDamage = 90f;
        }

        static readonly string[] ForestTrees = { "tree1_4", "tree2_1", "tree3", "tree4", "tree5", "tree6", "tree7", "tree8", "tree9" };
        static readonly string[] DeadTrees = { "deadtree1_0", "deadtree2", "deadtree3" };

        static void Tree(Vector2 p, bool dead)
        {
            taken.Add((p, 1.0f));
            string file; bool hasShadow; float size;
            bool re = !dead && rnd.NextDouble() < 0.55;
            switch (T.kind)
            {
                case Kind.Desert:
                    if (dead || rnd.NextDouble() < 0.2) { file = "Trees/" + Pick(DeadTrees); hasShadow = false; size = R(2.6f, 3.4f); }
                    else if (rnd.NextDouble() < 0.25) { file = $"Desert/cactus_big_{rnd.Next(1, 4)}"; hasShadow = false; size = R(1.8f, 2.6f); }
                    else { file = $"Desert/palm_{rnd.Next(1, 7)}"; hasShadow = false; size = R(3.2f, 4.4f); }
                    break;
                case Kind.Snow:
                    if (rnd.NextDouble() < 0.3) { file = "Snow/" + Pick(new[] { "pine_snow", "red_pine_snow", "tall_tree_dec_snow", "pine_deco_snow" }); hasShadow = false; size = R(2.4f, 3.2f); }
                    else if (dead) { file = "Snow/snowtree_" + Pick(DeadTrees); hasShadow = false; size = R(2.8f, 3.6f); }
                    else if (re) { file = $"Snow/snowtree_tree_re_{rnd.Next(13):00}"; hasShadow = true; size = R(3.8f, 5f); }
                    else { file = "Snow/snowtree_" + Pick(ForestTrees); hasShadow = false; size = R(3.2f, 4.3f); }
                    break;
                default:
                    if (dead) { file = "Trees/" + Pick(DeadTrees); hasShadow = false; size = R(2.8f, 3.6f); }
                    else if (re) { file = $"Trees/tree_re_{rnd.Next(13):00}"; hasShadow = true; size = R(3.8f, 5f); }
                    else { file = "Trees/" + Pick(ForestTrees); hasShadow = false; size = R(3.2f, 4.3f); }
                    break;
            }
            var s = GameSceneBuilder.Sprite(E + file + ".png");
            if (s == null) return;

            var root = new GameObject("Tree");
            root.transform.SetParent(treesRoot);
            root.transform.position = p;
            var trunk = root.AddComponent<CircleCollider2D>(); trunk.radius = 0.32f;
            root.AddComponent<ZS.Obstacle>();

            float k = size / Mathf.Max(s.bounds.size.x, s.bounds.size.y);
            float rot = R(0, 360);
            if (!hasShadow)   // RE trees have a shadow painted in
            {
                var sh = new GameObject("Shadow");
                sh.transform.SetParent(root.transform, false);
                sh.transform.position = p + new Vector2(0.45f, -0.6f) * size * 0.12f;
                sh.transform.rotation = Quaternion.Euler(0, 0, rot);
                sh.transform.localScale = Vector3.one * k;
                var ssr = sh.AddComponent<SpriteRenderer>();
                ssr.sprite = s; ssr.color = new Color(0, 0, 0, 0.35f); ssr.sortingOrder = -30;
            }
            var canopy = new GameObject("Canopy");
            canopy.transform.SetParent(root.transform, false);
            canopy.transform.rotation = Quaternion.Euler(0, 0, rot);
            canopy.transform.localScale = Vector3.one * k;
            var csr = canopy.AddComponent<SpriteRenderer>();
            csr.sprite = s; csr.sortingOrder = 30;
            float shade = R(0.82f, 1f);
            csr.color = new Color(shade * T.treeTint.r, shade * T.treeTint.g, shade * 0.97f * T.treeTint.b, 1f);
            var tc = root.AddComponent<ZS.TreeCanopy>();
            tc.canopy = csr; tc.radius = size * 0.42f;
        }

        static GameObject Prop(string file, Vector2 pos, float size, float rot, int order, Col col, float colScale,
                               float shadowDist, Color tint, Transform parent)
        {
            var s = GameSceneBuilder.Sprite(E + file);
            var go = new GameObject(Path.GetFileNameWithoutExtension(file));
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 0, rot);
            if (s == null) return go;
            float k = size / Mathf.Max(s.bounds.size.x, s.bounds.size.y);
            go.transform.localScale = Vector3.one * k;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = order; sr.color = tint;

            if (shadowDist > 0f)
            {
                var sh = new GameObject("Shadow");
                sh.transform.SetParent(go.transform, false);
                sh.transform.position = pos + new Vector2(0.6f, -0.8f) * shadowDist;
                var ssr = sh.AddComponent<SpriteRenderer>();
                ssr.sprite = s; ssr.color = new Color(0, 0, 0, 0.38f); ssr.sortingOrder = order - 1;
            }
            if (col == Col.Circle)
            {
                var c = go.AddComponent<CircleCollider2D>();
                c.radius = Mathf.Min(s.bounds.extents.x, s.bounds.extents.y) * colScale;
                c.offset = s.bounds.center;
            }
            else if (col == Col.Box)
            {
                var b = go.AddComponent<BoxCollider2D>();
                b.size = s.bounds.size * colScale;
                b.offset = s.bounds.center;
            }
            if (col != Col.None) go.AddComponent<ZS.Obstacle>();
            return go;
        }

        static void Decal(string path, Vector2 p, float size, float rot, int order, Color c, Transform parent)
            => Decal(GameSceneBuilder.Sprite(path), p, size, rot, order, c, parent);

        static void Decal(Sprite s, Vector2 p, float size, float rot, int order, Color c, Transform parent)
        {
            if (s == null) return;
            var go = new GameObject(s.name);
            go.transform.SetParent(parent);
            go.transform.position = p;
            go.transform.rotation = Quaternion.Euler(0, 0, rot);
            go.transform.localScale = Vector3.one * (size / Mathf.Max(s.bounds.size.x, s.bounds.size.y));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = order; sr.color = c;
        }

        static bool OnRoad(Vector2 p, float margin) => Mathf.Abs((T.vertical ? p.x : p.y) - RoadC) < RoadHalf + margin;

        static bool Free(Vector2 p, float r)
        {
            foreach (var t in taken) if ((t.p - p).magnitude < t.r + r) return false;
            return true;
        }

        static Vector2 Random2(float radius) => new Vector2(R(-radius, radius), R(-radius, radius));

        static Vector2 RandomPoint(float inset) => new Vector2(R(Bounds.xMin + inset, Bounds.xMax - inset), R(Bounds.yMin + inset, Bounds.yMax - inset));

        /// <summary>Random free spot away from the road, the camp and the forest edge (caller reserves space).</summary>
        static Vector2 FreePoint(float r, float roadMargin)
        {
            float inset = Bounds.width > 40 ? 5.5f : 4f;
            for (int i = 0; i < 60; i++)
            {
                var p = RandomPoint(inset);
                if (OnRoad(p, roadMargin)) continue;
                if ((p - Camp).magnitude < 6.5f) continue;
                if (!Free(p, r)) continue;
                return p;
            }
            return RandomPoint(inset + 0.5f);
        }
    }
}
