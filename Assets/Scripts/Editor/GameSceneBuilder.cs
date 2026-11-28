// Rebuilds the test game scene from code: menu  ZS > Rebuild Game Scene
// Safe to run again any time - it regenerates prefabs, the ground texture and Assets/Scenes/Game.unity.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ZS.EditorTools
{
    public static class GameSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Game.unity";
        const string PrefabDir = "Assets/Prefabs/Enemies";
        const string GroundDir = "Assets/Art/Ground";
        const string GroundPath = GroundDir + "/placeholder_ground_v2.png";
        public static readonly Rect MapBounds = new Rect(-20, -20, 40, 40);

        [MenuItem("ZS/Rebuild Game Scene")]
        public static void Build()
        {
            EnsureFolder("Assets/Prefabs"); EnsureFolder(PrefabDir); EnsureFolder(GroundDir);
            EnsureGroundTexture();
            var enemyPrefabs = BuildEnemyPrefabs();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var core = BuildCore(MapBounds, CameraSize, enemyPrefabs, Vector2.zero);

            // --- Ground (placeholder until real environment art arrives)
            var groundGo = new GameObject("Ground");
            var gsr = groundGo.AddComponent<SpriteRenderer>();
            gsr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GroundPath);
            gsr.drawMode = SpriteDrawMode.Tiled;
            gsr.size = MapBounds.size;
            gsr.sortingOrder = -100;
            groundGo.transform.position = MapBounds.center;

            // a few blood decals for mood
            var bloods = Frames("Assets/Art/FX", "blood_");
            var decals = new GameObject("Decals");
            var rnd = new System.Random(7);
            for (int i = 0; i < 14 && bloods.Length > 0; i++)
            {
                var d = new GameObject("Blood");
                d.transform.SetParent(decals.transform);
                d.transform.position = new Vector3((float)(rnd.NextDouble() * 34 - 17), (float)(rnd.NextDouble() * 34 - 17));
                d.transform.rotation = Quaternion.Euler(0, 0, (float)rnd.NextDouble() * 360f);
                d.transform.localScale = Vector3.one * (0.6f + (float)rnd.NextDouble() * 0.6f);
                var sr = d.AddComponent<SpriteRenderer>();
                sr.sprite = bloods[rnd.Next(bloods.Length)];
                sr.color = new Color(0.55f, 0.08f, 0.08f, 0.75f);
                sr.sortingOrder = -90;
            }

            // --- a few starting enemies
            var startPositions = new[] { new Vector2(6, 3), new Vector2(-7, 4), new Vector2(5, -6), new Vector2(-6, -5), new Vector2(9, -1), new Vector2(-2, 8), new Vector2(0, -9) };
            for (int i = 0; i < enemyPrefabs.Length && i < startPositions.Length; i++)
                PrefabUtility.InstantiatePrefab(enemyPrefabs[i], scene);
            var inst = Object.FindObjectsByType<ZS.EnemyChase>();
            for (int i = 0; i < inst.Length && i < startPositions.Length; i++) inst[i].transform.position = startPositions[i];

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildScenes();
            Debug.Log("[ZS] Game scene rebuilt: " + ScenePath);
        }

        public const float CameraSize = 4.5f;   // closer camera (was 6)

        /// <summary>Main menu first, then the 5 levels (the test arena is not in the build).</summary>
        public static void SetBuildScenes() => LevelBuilder.SetBuildScenes();

        public struct Core
        {
            public GameObject player; public ZS.TestSpawner spawner; public ZS.CameraFollow follow; public Light2D light; public Camera cam;
        }

        /// <summary>Camera, global light, map walls, FX library, HUD, player and spawner - shared by every level.</summary>
        public static Core BuildCore(Rect bounds, float orthoSize, GameObject[] enemyPrefabs, Vector2 playerStart)
        {
            var c = new Core();
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(playerStart.x, playerStart.y, -10);
            c.cam = camGo.AddComponent<Camera>();
            c.cam.orthographic = true;
            c.cam.orthographicSize = orthoSize;
            c.cam.clearFlags = CameraClearFlags.SolidColor;
            c.cam.backgroundColor = new Color(0.06f, 0.07f, 0.06f);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            c.follow = camGo.AddComponent<ZS.CameraFollow>();
            c.follow.bounds = bounds;
            c.follow.lookAhead = 1.2f;

            var lightGo = new GameObject("Global Light 2D");
            c.light = lightGo.AddComponent<Light2D>();
            c.light.lightType = Light2D.LightType.Global;
            c.light.intensity = 1f;

            var edges = new GameObject("MapEdges");
            float t = 1f;
            AddWall(edges, "Top", new Vector2(bounds.center.x, bounds.yMax + t / 2), new Vector2(bounds.width + 2 * t, t));
            AddWall(edges, "Bottom", new Vector2(bounds.center.x, bounds.yMin - t / 2), new Vector2(bounds.width + 2 * t, t));
            AddWall(edges, "Left", new Vector2(bounds.xMin - t / 2, bounds.center.y), new Vector2(t, bounds.height));
            AddWall(edges, "Right", new Vector2(bounds.xMax + t / 2, bounds.center.y), new Vector2(t, bounds.height));

            BuildFxLibrary();
            BuildSkin();
            AudioBuilder.BuildLibrary();
            new GameObject("GameUI").AddComponent<ZS.GameUI>();

            c.player = BuildPlayer();
            c.player.transform.position = playerStart;
            c.follow.target = c.player.transform;

            var spGo = new GameObject("TestSpawner");
            c.spawner = spGo.AddComponent<ZS.TestSpawner>();
            c.spawner.enemyPrefabs = enemyPrefabs;
            c.spawner.bounds = new Rect(bounds.xMin + 1, bounds.yMin + 1, bounds.width - 2, bounds.height - 2);
            return c;
        }

        public const string UnlitMatPath = "Assets/Art/FX/Gen/fx_unlit.mat";

        /// <summary>Unlit sprite material so muzzle flashes, tracers and explosions stay bright in dark levels.</summary>
        public static Material EnsureUnlitMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(UnlitMatPath);
            if (m != null) return m;
            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            m = new Material(sh) { name = "fx_unlit" };
            AssetDatabase.CreateAsset(m, UnlitMatPath);
            return m;
        }

        public static ZS.UISkin BuildSkin()
        {
            const string U = "Assets/Art/UI/";
            var skin = new GameObject("UISkin").AddComponent<ZS.UISkin>();
            skin.panel = Sprite(U + "panel_round.png"); skin.panelBorder = Sprite(U + "panel_border.png");
            skin.circle = Sprite(U + "circle.png"); skin.ring = Sprite(U + "ring.png"); skin.vignette = Sprite(U + "vignette.png");
            return skin;
        }

        /// <summary>Night levels: a flashlight cone in front of the player + a soft glow around them.</summary>
        public static void AddFlashlight(GameObject player)
        {
            var body = player.GetComponent<ZS.PlayerController>().body;
            var cone = new GameObject("Flashlight");
            cone.transform.SetParent(body, false);
            cone.transform.localRotation = Quaternion.Euler(0, 0, -90f);   // light points along local up; body faces +x
            var l = cone.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(1f, 0.95f, 0.8f); l.intensity = 1.25f;
            l.pointLightOuterRadius = 9f; l.pointLightInnerRadius = 0.5f;
            l.pointLightOuterAngle = 75f; l.pointLightInnerAngle = 40f;
            var aura = new GameObject("Aura");
            aura.transform.SetParent(player.transform, false);
            var a = aura.AddComponent<Light2D>();
            a.lightType = Light2D.LightType.Point;
            a.color = new Color(0.8f, 0.85f, 1f); a.intensity = 0.55f;
            a.pointLightOuterRadius = 3.2f; a.pointLightInnerRadius = 0.2f;
        }

        /// <summary>Soft round shadow under a character.</summary>
        static void AddShadow(GameObject root, float diameter)
        {
            var sh = new GameObject("Shadow");
            sh.transform.SetParent(root.transform, false);
            sh.transform.localPosition = new Vector3(0.06f, -0.08f, 0);
            sh.transform.localScale = Vector3.one * diameter;
            var sr = sh.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite("Assets/Art/FX/Gen/glow.png");
            sr.color = new Color(0, 0, 0, 0.55f);
            sr.sortingOrder = 0;
        }

        // ------------------------------------------------------------------ player
        public static GameObject BuildPlayer()
        {
            var go = new GameObject("Player") { tag = "Player" };
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true; rb.mass = 5f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            go.AddComponent<CircleCollider2D>().radius = 0.32f;

            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = Vector3.one * 1.6f;
            var sr = body.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;

            var pc = go.AddComponent<ZS.PlayerController>();
            pc.body = body.transform;
            pc.bodyRenderer = sr;
            var weapons = BuildWeapons();
            pc.weaponPoses = weapons.Select(w => w.pose).ToArray();
            pc.weaponNames = weapons.Select(w => w.name).ToArray();
            sr.sprite = pc.weaponPoses[0];

            var shooter = go.AddComponent<ZS.PlayerShooter>();
            shooter.weapons = weapons;
            shooter.legendaryWeapons = BuildLegendaryWeapons();
            var ph = go.AddComponent<ZS.PlayerHealth>();
            ph.maxHealth = 300f;
            ph.godMode = false;   // tick God Mode on the Player in the Inspector to test without dying
            AddShadow(go, 1.1f);
            var ml = new GameObject("MuzzleLight").AddComponent<Light2D>();
            ml.transform.SetParent(go.transform, false);
            ml.lightType = Light2D.LightType.Point; ml.color = new Color(1f, 0.8f, 0.45f);
            ml.intensity = 0f; ml.pointLightOuterRadius = 4f; ml.pointLightInnerRadius = 0.3f;
            shooter.muzzleLight = ml;
            return go;
        }

        // Muzzle positions are the barrel tips measured from each pose image (pixels / 64).
        static ZS.WeaponDef[] BuildWeapons()
        {
            const string P = "Assets/Art/Player/";
            Vector2 Tip(float x, float y) => new Vector2(x / 64f, y / 64f);
            return new[]
            {
                new ZS.WeaponDef { name = "Pistol", pose = Sprite(P + "pistol.png"), muzzleLocal = Tip(26, -2),
                    fireRate = 4f, damage = 15, spread = 3, bulletSpeed = 24, range = 12, magazine = 12, reloadTime = 0.9f,
                    knockback = 1.5f, shake = 0.06f, recoil = 0.06f, muzzleSize = 0.5f },
                new ZS.WeaponDef { name = "SMG", pose = Sprite(P + "smg.png"), fireFrames = new[] { Sprite(P + "smg_recoil.png") }, muzzleLocal = Tip(20, -3.5f),
                    fireRate = 12f, damage = 7, spread = 9, bulletSpeed = 26, range = 11, magazine = 36, reloadTime = 1.3f,
                    knockback = 0.8f, shake = 0.05f, recoil = 0.04f, muzzleSize = 0.5f, bulletScale = 0.85f },
                new ZS.WeaponDef { name = "Shotgun", pose = Sprite(P + "shotgun.png"), reloadFrames = Frames("Assets/Art/Player", "shotgun_reload_"), muzzleLocal = Tip(25, -4.5f),
                    fireRate = 1.3f, damage = 9, pellets = 8, spread = 30, bulletSpeed = 20, range = 7, magazine = 6, reloadTime = 1.6f,
                    knockback = 3.5f, shake = 0.25f, recoil = 0.15f, muzzleSize = 0.9f },
                new ZS.WeaponDef { name = "Minigun", pose = Sprite(P + "minigun.png"), fireFrames = Frames("Assets/Art/Player", "minigun_shoot_"), muzzleLocal = Tip(40, -3),
                    fireRate = 22f, damage = 6, spread = 10, bulletSpeed = 28, range = 12, magazine = 200, reloadTime = 2.6f, spinUp = 0.45f,
                    moveMultiplier = 0.6f, knockback = 0.7f, shake = 0.07f, recoil = 0.03f, muzzleSize = 0.55f, bulletScale = 0.85f },
                new ZS.WeaponDef { name = "Bomb Launcher", pose = Sprite(P + "flamer.png"), muzzleLocal = Tip(25, -3.5f),   // flamer pose = placeholder
                    fireRate = 1.1f, damage = 70, grenade = true, explosionRadius = 2.4f, bulletSpeed = 13, range = 9, magazine = 4, reloadTime = 1.8f,
                    knockback = 9f, shake = 0.12f, recoil = 0.18f, muzzleSize = 0.8f, bulletScale = 1.4f, ejectShell = false },
            };
        }

        /// <summary>The 5 legendary guns (upgrade cards). Each replaces one of the starting guns.</summary>
        static ZS.WeaponDef[] BuildLegendaryWeapons()
        {
            const string P = "Assets/Art/Player/";
            Vector2 Tip(float x, float y) => new Vector2(x / 64f, y / 64f);
            return new[]
            {
                new ZS.WeaponDef { name = "Flamethrower", special = ZS.WeaponDef.Special.Flame, legendary = true, replacesSlot = 3,
                    pose = Sprite(P + "flamer.png"), muzzleLocal = Tip(25, -3.5f),
                    fireRate = 24f, damage = 4f, spread = 16f, bulletSpeed = 8f, range = 4.8f, magazine = 200, reloadTime = 2.2f,
                    knockback = 0.2f, moveMultiplier = 0.85f, shake = 0.02f, recoil = 0.01f, muzzleSize = 0.3f, ejectShell = false, mute = true },
                new ZS.WeaponDef { name = "Laser Rifle", special = ZS.WeaponDef.Special.Laser, legendary = true, replacesSlot = 1,
                    pose = Sprite(P + "smg.png"), fireFrames = new[] { Sprite(P + "smg_recoil.png") }, muzzleLocal = Tip(20, -3.5f),
                    fireRate = 5f, damage = 26f, range = 16f, magazine = 24, reloadTime = 1.5f, knockback = 1.2f,
                    shake = 0.06f, recoil = 0.04f, muzzleSize = 0.4f, ejectShell = false, tint = new Color(0.3f, 0.95f, 1f), soundVolume = 0.6f },
                new ZS.WeaponDef { name = "Rocket Launcher", special = ZS.WeaponDef.Special.Rocket, legendary = true, replacesSlot = 4,
                    pose = Sprite(P + "flamer.png"), muzzleLocal = Tip(25, -3.5f),
                    fireRate = 1.4f, damage = 95f, explosionRadius = 2.7f, bulletSpeed = 9f, range = 16f, magazine = 5, reloadTime = 1.8f,
                    knockback = 10f, shake = 0.15f, recoil = 0.2f, muzzleSize = 0.9f, bulletScale = 1.6f, ejectShell = false, soundVolume = 0.7f },
                new ZS.WeaponDef { name = "Tesla Gun", special = ZS.WeaponDef.Special.Tesla, legendary = true, replacesSlot = 2,
                    pose = Sprite(P + "shotgun.png"), reloadFrames = Frames("Assets/Art/Player", "shotgun_reload_"), muzzleLocal = Tip(25, -4.5f),
                    fireRate = 2.5f, damage = 34f, range = 7.5f, magazine = 8, reloadTime = 1.6f, knockback = 1.5f, chains = 5,
                    shake = 0.12f, recoil = 0.1f, muzzleSize = 0.6f, ejectShell = false, tint = new Color(0.55f, 0.75f, 1f), soundVolume = 0.6f },
                new ZS.WeaponDef { name = "Freeze Gun", special = ZS.WeaponDef.Special.Freeze, legendary = true, replacesSlot = 0,
                    pose = Sprite(P + "pistol.png"), muzzleLocal = Tip(26, -2),
                    fireRate = 5f, damage = 18f, spread = 2f, bulletSpeed = 20f, range = 12f, magazine = 16, reloadTime = 0.9f, knockback = 0.5f,
                    shake = 0.04f, recoil = 0.05f, muzzleSize = 0.45f, bulletScale = 1.3f, ejectShell = false, tint = new Color(0.6f, 0.9f, 1f), soundVolume = 0.6f },
            };
        }

        public static void BuildFxLibrary()
        {
            const string G = "Assets/Art/FX/Gen/";
            var go = new GameObject("FxLibrary");
            var L = go.AddComponent<ZS.FxLibrary>();
            L.bullet = Sprite(G + "bullet.png"); L.pellet = Sprite(G + "pellet.png"); L.grenade = Sprite(G + "grenade.png");
            L.glow = Sprite(G + "glow.png"); L.muzzle = Sprite(G + "muzzle.png"); L.shell = Sprite(G + "shell.png");
            L.smoke = Sprite(G + "smoke.png"); L.white = Sprite(G + "white.png"); L.scorch = Sprite(G + "scorch.png");
            L.spark = Sprite(G + "spark.png");
            L.raindrop = Sprite(G + "raindrop.png"); L.ring = Sprite(G + "ring.png"); L.healthOrb = Sprite(G + "health_orb.png");
            L.blood = Frames("Assets/Art/FX", "blood_");
            L.unlit = EnsureUnlitMaterial();
        }

        // ------------------------------------------------------------------ enemies
        public static GameObject[] BuildEnemyPrefabs()
        {
            var z = "Assets/Art/Enemies/";
            var red = new Color(0.6f, 0.05f, 0.05f, 0.9f);
            var goo = new Color(0.45f, 0.75f, 0.15f, 0.9f);   // alien bug blood
            return new[]
            {
                Enemy("Zombie", Frames(z + "Zombie", "walk_"), 15, Frames(z + "Zombie", "attack01_"), 15, 0.9f, 1.1f, 0.35f, ZS.EnemyChase.Style.Straight, 0.9f, 1,
                      45, 0f, red, Frames(z + "Zombie", "death01_"), Frames(z + "Zombie", "death02_"), 15,
                      burstInterval: 7f, burstDuration: 0.6f, burstMultiplier: 1.8f, contactDamage: 8f),   // occasional lunge
                Enemy("Runner", Frames(z + "Runner", "move_"), 20, Frames(z + "Runner", "attack_"), 18, 0.7f, 2.4f, 0.35f, ZS.EnemyChase.Style.ZigZag, 0.9f, 2,
                      25, 0f, red, null, null, 0,
                      burstInterval: 3.5f, burstDuration: 0.9f, burstMultiplier: 1.9f, contactDamage: 6f),   // sprints like the player
                Enemy("Brute", Frames(z + "Brute", "walk_"), 7, null, 0, 1.2f, 0.8f, 0.45f, ZS.EnemyChase.Style.Straight, 1.0f, 3,
                      180, 0.7f, red, null, null, 0, contactDamage: 18f),
                Enemy("Gunman", Frames(z + "Officer", "walk_"), 10, Frames(z + "Officer", "shoot_"), 12, 1.6f, 1.5f, 0.3f, ZS.EnemyChase.Style.Straight, 4.5f, 4,
                      55, 0.2f, red, Frames(z + "Officer", "die_"), Frames(z + "Officer", "headless_"), 8, contactDamage: 5f, rangedInterval: 1.5f, shotSpeed: 9f, shotDamage: 6f),
                Enemy("BugSwarmer", Frames(z + "Bugs", "bug_00"), 1, null, 0, 0.45f, 3.2f, 0.2f, ZS.EnemyChase.Style.Wobble, 0.6f, 5,
                      10, 0f, goo, null, null, 0,
                      burstInterval: 2.5f, burstDuration: 0.4f, burstMultiplier: 1.7f, contactDamage: 4f),   // skittering
                Enemy("BugSpitter", Frames(z + "Bugs", "bug_11"), 1, null, 0, 0.7f, 1.6f, 0.3f, ZS.EnemyChase.Style.Wobble, 3.5f, 6,
                      35, 0.1f, goo, null, null, 0, contactDamage: 6f, rangedInterval: 2.2f, shotSpeed: 6.5f, shotDamage: 9f, acid: true),
                Enemy("BugCharger", Frames(z + "Bugs", "bug_22"), 1, null, 0, 0.8f, 2.2f, 0.35f, ZS.EnemyChase.Style.Wobble, 0.8f, 7,
                      70, 0.4f, goo, null, null, 0,
                      burstInterval: 3.5f, burstDuration: 0.6f, burstMultiplier: 3.4f, burstWindUp: 0.45f, contactDamage: 12f),   // wind-up rush

                // ---- new zombies (levels 4-5)
                Enemy("Bloater", Frames(z + "Brute", "walk_"), 5, null, 0, 1.45f, 0.95f, 0.5f, ZS.EnemyChase.Style.Straight, 0.9f, 3,
                      110, 0.5f, new Color(0.4f, 0.75f, 0.2f, 0.9f), null, null, 0, contactDamage: 0f,
                      tint: new Color(0.62f, 1f, 0.45f), extra: go => go.AddComponent<ZS.Bloater>()),
                Enemy("Headless", Frames(z + "Officer", "walk_"), 12, null, 0, 1.6f, 2.0f, 0.3f, ZS.EnemyChase.Style.Straight, 0.9f, 4,
                      60, 0.2f, red, null, null, 0, contactDamage: 10f,
                      tint: new Color(1f, 0.62f, 0.6f), extra: go => go.AddComponent<ZS.Headless>().headlessFrames = Frames(z + "Officer", "headless_")),
                Enemy("Eater", Frames(z + "Zombie", "walk_"), 15, Frames(z + "Zombie", "attack02_"), 15, 0.95f, 1.35f, 0.35f, ZS.EnemyChase.Style.Straight, 0.9f, 1,
                      70, 0.1f, red, Frames(z + "Zombie", "death01_"), Frames(z + "Zombie", "death02_"), 15, contactDamage: 12f,
                      tint: new Color(0.85f, 0.95f, 0.78f), extra: go => go.AddComponent<ZS.Eater>().eatFrames = Frames(z + "Zombie", "eating_")),
                Enemy("Splitter", Frames(z + "Bugs", "bug_10"), 1, null, 0, 1.0f, 1.5f, 0.45f, ZS.EnemyChase.Style.Wobble, 0.9f, 6,
                      90, 0.3f, goo, null, null, 0, contactDamage: 10f, extra: go => go.AddComponent<ZS.Splitter>()),

                // ---- bosses (one per season; wave 3 = BOSS FIGHT)
                Enemy("BossButcher", Frames(z + "Brute", "walk_"), 6, null, 0, 2.5f, 0.95f, 0.9f, ZS.EnemyChase.Style.Straight, 1.5f, 3,
                      1600, 0.92f, red, null, null, 0, burstInterval: 5f, burstDuration: 0.9f, burstMultiplier: 3.0f, burstWindUp: 0.7f, contactDamage: 26f,
                      tint: new Color(1f, 0.72f, 0.66f), extra: go => BossSetup(go, "THE BUTCHER", ZS.Boss.Ability.Butcher, new Color(1f, 0.3f, 0.25f))),
                Enemy("BossStalker", Frames(z + "Runner", "move_"), 20, Frames(z + "Runner", "attack_"), 18, 1.6f, 2.5f, 0.6f, ZS.EnemyChase.Style.ZigZag, 1.3f, 3,
                      1500, 0.88f, red, null, null, 0, burstInterval: 3f, burstDuration: 1f, burstMultiplier: 2.0f, contactDamage: 20f,
                      tint: new Color(0.75f, 0.7f, 1f), extra: go => BossSetup(go, "NIGHT STALKER", ZS.Boss.Ability.Stalker, new Color(0.6f, 0.45f, 1f))),
                Enemy("BossQueen", Frames(z + "Bugs", "bug_21"), 1, null, 0, 2.3f, 1.3f, 0.8f, ZS.EnemyChase.Style.Wobble, 6f, 7,
                      2600, 0.92f, goo, null, null, 0, contactDamage: 20f, rangedInterval: 1.6f, shotSpeed: 7f, shotDamage: 14f, acid: true,
                      tint: new Color(1f, 0.82f, 1f), extra: go => BossSetup(go, "HIVE QUEEN", ZS.Boss.Ability.Queen, new Color(0.55f, 1f, 0.3f))),
                Enemy("BossWarlord", Frames(z + "Officer", "walk_"), 10, Frames(z + "Officer", "shoot_"), 12, 3.0f, 1.2f, 0.7f, ZS.EnemyChase.Style.Straight, 7f, 4,
                      3500, 0.92f, red, Frames(z + "Officer", "die_"), null, 8, contactDamage: 15f, rangedInterval: 1.1f, shotSpeed: 10f, shotDamage: 12f,
                      tint: new Color(1f, 0.85f, 0.45f), extra: go => BossSetup(go, "THE WARLORD", ZS.Boss.Ability.Warlord, new Color(1f, 0.75f, 0.2f))),
                Enemy("BossFrost", Frames(z + "Brute", "walk_"), 6, null, 0, 2.8f, 1.0f, 1.0f, ZS.EnemyChase.Style.Straight, 1.6f, 3,
                      5000, 0.95f, new Color(0.5f, 0.8f, 1f, 0.9f), null, null, 0, burstInterval: 6f, burstDuration: 1f, burstMultiplier: 3.0f, burstWindUp: 0.8f, contactDamage: 30f,
                      tint: new Color(0.55f, 0.82f, 1f), extra: go => BossSetup(go, "FROST TITAN", ZS.Boss.Ability.Frost, new Color(0.45f, 0.85f, 1f))),
            };
        }

        static GameObject Enemy(string name, Sprite[] walk, float walkFps, Sprite[] attack, float attackFps,
                                float scale, float speed, float radius, ZS.EnemyChase.Style style, float attackRange, int order,
                                float hp, float kbResist, Color blood, Sprite[] deathA, Sprite[] deathB, float deathFps,
                                float burstInterval = 0f, float burstDuration = 0.7f, float burstMultiplier = 2f, float burstWindUp = 0f,
                                float contactDamage = 8f, float rangedInterval = 0f, float shotSpeed = 9f, float shotDamage = 6f, bool acid = false,
                                Color? tint = null, System.Action<GameObject> extra = null)
        {
            if (walk == null || walk.Length == 0) Debug.LogWarning("[ZS] No walk frames for " + name);
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            root.AddComponent<CircleCollider2D>().radius = radius;

            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = Vector3.one * scale;
            var sr = body.AddComponent<SpriteRenderer>();
            sr.sprite = walk != null && walk.Length > 0 ? walk[0] : null;
            sr.sortingOrder = order;
            var anim = body.AddComponent<ZS.SpriteAnim>();

            var ec = root.AddComponent<ZS.EnemyChase>();
            ec.typeName = name; ec.style = style; ec.moveSpeed = speed; ec.attackRange = attackRange;
            ec.separationRadius = radius * 2.4f;
            ec.body = body.transform; ec.anim = anim;
            ec.walkFrames = walk; ec.walkFps = walkFps;
            ec.attackFrames = attack; ec.attackFps = attackFps;
            ec.burstInterval = burstInterval; ec.burstDuration = burstDuration;
            ec.burstMultiplier = burstMultiplier; ec.burstWindUp = burstWindUp;
            ec.contactDamage = contactDamage; ec.rangedInterval = rangedInterval;
            ec.shotSpeed = shotSpeed; ec.shotDamage = shotDamage; ec.acidShot = acid;
            AddShadow(root, Mathf.Max(0.6f, radius * 3.2f));

            var eh = root.AddComponent<ZS.EnemyHealth>();
            eh.maxHealth = hp; eh.knockbackResist = kbResist; eh.bloodColor = blood;
            eh.deathFramesA = deathA; eh.deathFramesB = deathB; eh.deathFps = deathFps;
            if (tint.HasValue) sr.color = tint.Value;
            extra?.Invoke(root);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void BossSetup(GameObject go, string name, ZS.Boss.Ability ability, Color c)
        {
            var b = go.AddComponent<ZS.Boss>();
            b.displayName = name; b.ability = ability; b.nameColor = c;
            var eh = go.GetComponent<ZS.EnemyHealth>();
            eh.isBoss = true; eh.healthDropChance = 1f; eh.corpseTime = 12f;
            go.GetComponent<Rigidbody2D>().mass = 20f;
        }

        // ------------------------------------------------------------------ helpers
        public static void AddWall(GameObject parent, string name, Vector2 pos, Vector2 size)
        {
            var w = new GameObject(name);
            w.transform.SetParent(parent.transform);
            w.transform.position = pos;
            w.AddComponent<BoxCollider2D>().size = size;
        }

        public static Sprite Sprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning("[ZS] Missing sprite " + path);
            return s;
        }

        public static Sprite[] Frames(string folder, string prefix)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new Sprite[0];
            return AssetDatabase.FindAssets("t:Sprite", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileName(p).StartsWith(prefix))
                .OrderBy(p => p, System.StringComparer.Ordinal)
                .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p))
                .Where(s => s != null)
                .ToArray();
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // Seamless placeholder ground: dirt + patchy grass made from integer-frequency waves (tiles perfectly).
        static void EnsureGroundTexture()
        {
            if (File.Exists(GroundPath)) return;
            const int N = 512;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var rnd = new System.Random(42);
            int waves = 28;
            var kx = new int[waves]; var ky = new int[waves]; var ph = new float[waves]; var amp = new float[waves];
            for (int i = 0; i < waves; i++)
            {
                kx[i] = rnd.Next(-9, 10); ky[i] = rnd.Next(-9, 10);
                if (kx[i] == 0 && ky[i] == 0) kx[i] = 1;
                ph[i] = (float)(rnd.NextDouble() * Mathf.PI * 2);
                amp[i] = 1f / Mathf.Sqrt(kx[i] * kx[i] + ky[i] * ky[i]);
            }
            var dirt = new Color(0.29f, 0.26f, 0.20f);
            var grass = new Color(0.25f, 0.29f, 0.19f);
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float v = 0, norm = 0;
                for (int i = 0; i < waves; i++)
                {
                    v += Mathf.Sin(2 * Mathf.PI * (kx[i] * x + ky[i] * y) / N + ph[i]) * amp[i];
                    norm += amp[i];
                }
                v = v / norm * 3f;                   // roughly -1..1
                float g = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.5f, 0.5f, v));
                var c = Color.Lerp(dirt, grass, g);
                float grain = (float)(rnd.NextDouble() - 0.5) * 0.05f;
                c.r += grain; c.g += grain; c.b += grain * 0.8f; c.a = 1;
                tex.SetPixel(x, y, c);
            }
            File.WriteAllBytes(GroundPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(GroundPath, ImportAssetOptions.ForceUpdate);
        }
    }
}
