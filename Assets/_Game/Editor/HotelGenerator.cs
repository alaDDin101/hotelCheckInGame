using System.Collections.Generic;
using System.IO;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Net;
using CheckoutAtDawn.Items;
using CheckoutAtDawn.Player;
using CheckoutAtDawn.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CheckoutAtDawn.Editor
{
    public static class HotelGenerator
    {
        const string HotelScenePath = "Assets/_Game/Scenes/Hotel.unity";
        const string ArtFolder = "Assets/_Game/Art";

        [MenuItem("Checkout at Dawn/Generate Hotel")]
        public static void GenerateMenu()
        {
            Generate();
        }

        public static void GenerateAndValidate()
        {
            Generate();
            var report = M1Validator.Validate();
            if (!report.Passed)
            {
                Debug.LogError(report.Summary);
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log(report.Summary);
            EditorApplication.Exit(0);
        }

        public static void Generate()
        {
            EnsureFolders();
            var config = EnsureConfigAsset();
            var mats = EnsureMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var root = new GameObject("Hotel");
            BuildLighting(root.transform, mats);
            BuildStructure(root.transform, config, mats);
            PlaceFurnitureAndItems(root.transform, config, mats);
            var player = BuildPlayer(config);
            BuildHud(player);
            PlaceNightObjects(root.transform);
            CheckoutAtDawn.Art.HotelArt.DecorateHotel(root.transform);
            MarkNonWalkableProps(root);
            BakeNavMesh(root);
            AddStairLinks(root, config);

            EditorSceneManager.SaveScene(scene, HotelScenePath);
            MenuGenerator.Generate();
            EditorSceneManager.OpenScene(HotelScenePath, OpenSceneMode.Single);
            EnsureBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("Generated " + HotelScenePath);
        }

        static void EnsureFolders()
        {
            Directory.CreateDirectory("Assets/_Game/Scenes");
            Directory.CreateDirectory(ArtFolder);
            Directory.CreateDirectory("Assets/_Game/Config");
            Directory.CreateDirectory("Assets/_Game/Resources");
            File.Copy(GameConfig.JsonPath, "Assets/_Game/Resources/game-config.json", true);
            AssetDatabase.Refresh();
        }

        static GameConfig EnsureConfigAsset()
        {
            var json = File.ReadAllText(GameConfig.JsonPath);
            var asset = AssetDatabase.LoadAssetAtPath<GameConfig>(GameConfig.AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<GameConfig>();
                AssetDatabase.CreateAsset(asset, GameConfig.AssetPath);
            }

            asset.ApplyJson(json);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static MaterialSet EnsureMaterials()
        {
            return new MaterialSet
            {
                Wall = Mat("Wall", Hex("#2B2440")),
                Wood = Mat("Wood", Hex("#7A4E3A")),
                Carpet = Mat("Carpet", Hex("#8E2F45")),
                Floor = Mat("Floor", Hex("#3A3148")),
                Lamp = Mat("Lamp", Hex("#FFC36B")),
                Door = Mat("Door", Hex("#5A3828")),
                Accent = Mat("Accent", Hex("#7FE0D0"))
            };
        }

        static Material Mat(string name, Color color)
        {
            var path = ArtFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildLighting(Transform root, MaterialSet mats)
        {
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.color = new Color(0.45f, 0.55f, 0.85f);
                sun.intensity = 0.7f;
                sun.transform.rotation = Quaternion.Euler(40f, 30f, 0f);
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.22f, 0.38f);

            CreateLamp(root, new Vector3(16f, 2.8f, 5f), mats);
            CreateLamp(root, new Vector3(4f, 2.8f, 15f), mats);
            CreateLamp(root, new Vector3(28f, 2.8f, 15f), mats);
            CreateLamp(root, new Vector3(16f, 6.3f, 10f), mats);
            CreateLamp(root, new Vector3(8f, 2.8f, 5f), mats);
            CreateLamp(root, new Vector3(24f, 2.8f, 5f), mats);
            CreateLamp(root, new Vector3(16f, 6.3f, 4f), mats);
            CreateLamp(root, new Vector3(16f, 6.3f, 16f), mats);
        }

        static void CreateLamp(Transform root, Vector3 position, MaterialSet mats)
        {
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lamp.name = "Lamp";
            lamp.transform.SetParent(root, true);
            lamp.transform.position = position;
            lamp.transform.localScale = Vector3.one * 0.25f;
            lamp.GetComponent<Renderer>().sharedMaterial = mats.Lamp;
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Hex("#FFC36B");
            light.range = 13f;
            light.intensity = 4.2f;
        }

        static void BuildStructure(Transform root, GameConfig config, MaterialSet mats)
        {
            var h = config.hotel;
            foreach (var area in HotelLayout.Areas)
            {
                var floorY = area.Floor * h.floorGap;
                if (area.Id == "westStairs" || area.Id == "eastStairs")
                {
                    continue;
                }

                CreateSlab(root, area.Id + "_floor", area.MinX, area.MaxX, area.MinZ, area.MaxZ, floorY, 0.2f, area.Floor == 0 ? mats.Carpet : mats.Floor);
                var marker = new GameObject("Area_" + area.Id);
                marker.transform.SetParent(root, true);
                marker.transform.position = area.Center(h.floorGap);
                var tag = marker.AddComponent<HotelAreaMarker>();
                tag.areaId = area.Id;
                tag.label = area.Label;
            }

            BuildGroundWalls(root, config, mats);
            BuildUpperWalls(root, config, mats);
            BuildStairs(root, config, mats, true);
            BuildStairs(root, config, mats, false);
        }

        static void BuildGroundWalls(Transform root, GameConfig config, MaterialSet mats)
        {
            var y = 0f;
            var height = config.hotel.wallHeight;
            var t = config.hotel.wallThickness;

            WallZ(root, mats.Wall, 0f, 0f, 20f, y, height, t, Open(8.5f, 11.5f));
            WallZ(root, mats.Wall, 32f, 0f, 20f, y, height, t, Open(8.5f, 11.5f));
            WallX(root, mats.Wall, 0f, 0f, 32f, y, height, t, Open(14f, 18f));
            WallX(root, mats.Wall, 20f, 0f, 32f, y, height, t, null);

            WallZ(root, mats.Wall, 8f, 0f, 10f, y, height, t, Open(4f, 6f));
            WallZ(root, mats.Wall, 8f, 10f, 20f, y, height, t, Open(14f, 16f));
            WallZ(root, mats.Wall, 24f, 0f, 10f, y, height, t, Open(4f, 6f));
            WallZ(root, mats.Wall, 24f, 10f, 12f, y, height, t, Open(10.2f, 11.8f));
            WallZ(root, mats.Wall, 24f, 12f, 20f, y, height, t, Open(15f, 17f));
            WallZ(root, mats.Wall, 16f, 12f, 20f, y, height, t, Open(15f, 17f));
            WallZ(root, mats.Wall, 20f, 12f, 20f, y, height, t, Open(15f, 17f));

            WallX(root, mats.Wall, 10f, 0f, 8f, y, height, t, Open(3f, 5f));
            WallX(root, mats.Wall, 10f, 8f, 24f, y, height, t, Open(15f, 17f));
            WallX(root, mats.Wall, 10f, 24f, 32f, y, height, t, Open(27f, 29f));
            WallX(root, mats.Wall, 12f, 8f, 16f, y, height, t, Open(11f, 13f));
            WallX(root, mats.Wall, 12f, 16f, 20f, y, height, t, Open(17.2f, 18.8f));
            WallX(root, mats.Wall, 12f, 20f, 24f, y, height, t, Open(21.2f, 22.8f));
        }

        static void BuildUpperWalls(Transform root, GameConfig config, MaterialSet mats)
        {
            var y = config.hotel.floorGap;
            var height = config.hotel.wallHeight;
            var t = config.hotel.wallThickness;
            var door = config.hotel.doorWidth;

            WallZ(root, mats.Wall, 0f, 0f, 20f, y, height, t, Open(8.5f, 11.5f));
            WallZ(root, mats.Wall, 32f, 0f, 20f, y, height, t, Open(8.5f, 11.5f));
            WallX(root, mats.Wall, 0f, 0f, 32f, y, height, t, null);
            WallX(root, mats.Wall, 20f, 0f, 32f, y, height, t, null);

            for (var i = 1; i <= 3; i++)
            {
                WallZ(root, mats.Wall, i * 8f, 0f, 8.5f, y, height, t, null);
                WallZ(root, mats.Wall, i * 8f, 11.5f, 20f, y, height, t, null);
            }

            for (var i = 0; i < 4; i++)
            {
                var minX = i * 8f;
                var center = minX + 4f;
                var half = door * 0.5f;
                WallX(root, mats.Wall, 8.5f, minX, minX + 8f, y, height, t, Open(center - half, center + half));
                WallX(root, mats.Wall, 11.5f, minX, minX + 8f, y, height, t, Open(center - half, center + half));
                CreateDoor(root, mats, "Door" + (101 + i), new Vector3(center, y, 8.5f), true);
                CreateDoor(root, mats, "Door" + (105 + i), new Vector3(center, y, 11.5f), true);
            }
        }

        static void CreateDoor(Transform root, MaterialSet mats, string name, Vector3 hingeCenter, bool alongX)
        {
            var doorWidth = 1.4f;
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = name;
            door.transform.SetParent(root, true);
            door.transform.localScale = alongX ? new Vector3(doorWidth, 2.2f, 0.12f) : new Vector3(0.12f, 2.2f, doorWidth);
            var closed = hingeCenter + Vector3.up * 1.1f;
            var open = closed + (alongX ? Vector3.right * 1.3f : Vector3.forward * 1.3f);
            door.transform.position = closed;
            door.GetComponent<Renderer>().sharedMaterial = mats.Door;
            var interact = door.AddComponent<DoorInteractable>();
            interact.door = door.transform;
            interact.closedPosition = closed;
            interact.openPosition = open;
            interact.open = false;
        }

        static void BuildStairs(Transform root, GameConfig config, MaterialSet mats, bool west)
        {
            var z0 = 8.5f;
            var z1 = 11.5f;
            var rampZ1 = 10.05f;
            var walkZ0 = 10.1f;
            var rise = config.hotel.floorGap;
            var run = 4f;
            var length = Mathf.Sqrt(run * run + rise * rise);
            var angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = west ? "WestRamp" : "EastRamp";
            ramp.transform.SetParent(root, true);
            ramp.transform.position = new Vector3(west ? -2f : 34f, rise * 0.5f, (z0 + rampZ1) * 0.5f);
            ramp.transform.localScale = new Vector3(length, 0.2f, rampZ1 - z0);
            ramp.transform.rotation = Quaternion.Euler(0f, 0f, west ? -angle : angle);
            ramp.GetComponent<Renderer>().sharedMaterial = mats.Wood;

            var landY = config.hotel.floorGap;
            if (west)
            {
                CreateSlab(root, "WestUpperLanding", -4f, -3.3f, z0, z1, landY, 0.2f, mats.Floor);
                CreateSlab(root, "WestUpperWalk", -4f, 0.2f, walkZ0, z1, landY, 0.2f, mats.Floor);
                CreateSlab(root, "WestGroundLanding", -4f, 0f, z0, z1, 0f, 0.2f, mats.Floor);
                WallZ(root, mats.Wall, -4f, z0, z1, 0f, landY + config.hotel.wallHeight, config.hotel.wallThickness, null);
                WallX(root, mats.Wall, z0, -4f, 0f, 0f, landY + config.hotel.wallHeight, config.hotel.wallThickness, null);
                WallX(root, mats.Wall, z1, -4f, 0f, 0f, landY + config.hotel.wallHeight, config.hotel.wallThickness, null);
            }
            else
            {
                CreateSlab(root, "EastUpperLanding", 35.3f, 36f, z0, z1, landY, 0.2f, mats.Floor);
                CreateSlab(root, "EastUpperWalk", 31.8f, 36f, walkZ0, z1, landY, 0.2f, mats.Floor);
                CreateSlab(root, "EastGroundLanding", 32f, 36f, z0, z1, 0f, 0.2f, mats.Floor);
                WallZ(root, mats.Wall, 36f, z0, z1, 0f, landY + config.hotel.wallHeight, config.hotel.wallThickness, null);
                WallX(root, mats.Wall, z0, 32f, 36f, 0f, landY + config.hotel.wallHeight, config.hotel.wallThickness, null);
                WallX(root, mats.Wall, z1, 32f, 36f, 0f, landY + config.hotel.wallHeight, config.hotel.wallThickness, null);
            }

            var marker = new GameObject(west ? "Area_westStairs" : "Area_eastStairs");
            marker.transform.SetParent(root, true);
            marker.transform.position = new Vector3(west ? -2f : 34f, 0.1f, 10f);
            var tag = marker.AddComponent<HotelAreaMarker>();
            tag.areaId = west ? "westStairs" : "eastStairs";
            tag.label = west ? "West stairs" : "East stairs";
        }

        static void PlaceFurnitureAndItems(Transform root, GameConfig config, MaterialSet mats)
        {
            CreateProp(root, "FrontDesk", new Vector3(16f, 0.6f, 7.2f), new Vector3(3.2f, 1.2f, 1.1f), mats.Wood);
            var desk = GameObject.Find("FrontDesk");
            if (desk != null && desk.GetComponent<LedgerInteractable>() == null)
            {
                desk.AddComponent<LedgerInteractable>();
            }

            CreateProp(root, "Ledger", new Vector3(16f, 1.28f, 6.85f), new Vector3(0.7f, 0.12f, 0.45f), mats.Accent);
            CreateProp(root, "Phone", new Vector3(17.4f, 1.3f, 7.2f), new Vector3(0.25f, 0.15f, 0.25f), mats.Accent);
            CreateProp(root, "Fridge", new Vector3(1.2f, 1f, 18.5f), new Vector3(1.1f, 2f, 0.9f), mats.Accent);
            CreateProp(root, "StoveBody", new Vector3(3.4f, 0.5f, 18.5f), new Vector3(1.2f, 1f, 0.9f), mats.Wood);
            CreateProp(root, "PillowShelf", new Vector3(12f, 1f, 18.6f), new Vector3(1.6f, 2f, 0.5f), mats.Wood);
            CreateProp(root, "SupplyShelf", new Vector3(18f, 1f, 18.6f), new Vector3(1.6f, 2f, 0.5f), mats.Wood);
            CreateProp(root, "LostShelf", new Vector3(22f, 1f, 18.6f), new Vector3(1.6f, 2f, 0.5f), mats.Wood);
            CreateProp(root, "TeaShelf", new Vector3(30.4f, 1f, 18.6f), new Vector3(1.2f, 2f, 0.5f), mats.Wood);
            CreateProp(root, "FuseBox", new Vector3(25.2f, 1.4f, 18.6f), new Vector3(0.5f, 0.7f, 0.2f), mats.Accent);
            CreateProp(root, "ShopCounter", new Vector3(28f, 0.6f, 12.2f), new Vector3(2.2f, 1.2f, 0.8f), mats.Wood);

            for (var i = 0; i < 4; i++)
            {
                CreateProp(root, "Bed" + (101 + i), new Vector3(i * 8f + 4f, 3.8f, 3.2f), new Vector3(2.2f, 0.5f, 1.6f), mats.Carpet);
                CreateProp(root, "Bed" + (105 + i), new Vector3(i * 8f + 4f, 3.8f, 16.8f), new Vector3(2.2f, 0.5f, 1.6f), mats.Carpet);
                CreateWindow(root, 101 + i, new Vector3(i * 8f + 4f, 5f, 0.2f), mats);
                CreateWindow(root, 105 + i, new Vector3(i * 8f + 4f, 5f, 19.8f), mats);
            }

            var items = config.items;
            for (var room = 101; room <= 108; room++)
            {
                var x = 13.2f + (room - 101) * 0.35f;
                CreateSource(root, ItemIds.Key(room), new Vector3(x, 1.05f, 6.35f), 0f, mats);
            }

            CreateSource(root, ItemIds.BloodJuice, new Vector3(1.2f, 1.1f, 17.8f), items.bloodJuiceHold, mats);
            CreateSource(root, ItemIds.RawSteak, new Vector3(1.6f, 0.7f, 17.8f), items.rawSteakHold, mats);
            CreateSource(root, ItemIds.Bandage, new Vector3(17.6f, 1.1f, 18.2f), items.bandageHold, mats);
            CreateSource(root, ItemIds.Candle, new Vector3(18.4f, 1.1f, 18.2f), 1f, mats);
            CreateSource(root, ItemIds.Pillow, new Vector3(12f, 1.1f, 18.2f), items.pillowHold, mats);
            CreateSource(root, ItemIds.ChewToy, new Vector3(21.6f, 1.1f, 18.2f), items.chewToyHold, mats);
            CreateSource(root, ItemIds.MusicBox, new Vector3(22.4f, 1.1f, 18.2f), items.musicBoxHold, mats);
            CreateSource(root, ItemIds.ChamomileTea, new Vector3(30.4f, 1.1f, 18.2f), 0f, mats);

            var stove = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stove.name = "Stove";
            stove.transform.SetParent(root, true);
            stove.transform.position = new Vector3(3.4f, 1.05f, 18.5f);
            stove.transform.localScale = new Vector3(1.1f, 0.1f, 0.8f);
            stove.GetComponent<Renderer>().sharedMaterial = mats.Lamp;
            stove.AddComponent<StoveStation>();
        }

        static GameObject BuildPlayer(GameConfig config)
        {
            var spawn = HotelLayout.SpawnPoint(config.hotel.floorGap);
            var player = new GameObject("Player");
            player.transform.position = spawn + Vector3.up * 0.05f;
            var controller = player.AddComponent<CharacterController>();
            controller.height = config.player.capsuleHeight;
            controller.radius = config.player.capsuleRadius;
            controller.center = new Vector3(0f, config.player.capsuleHeight * 0.5f, 0f);
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 50f;

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, config.player.eyeHeight, 0f);
            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = config.player.fov;
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";

            var defaultCam = GameObject.Find("Main Camera");
            if (defaultCam != null && defaultCam != camGo)
            {
                Object.DestroyImmediate(defaultCam);
            }

            var hold = new GameObject("HoldPoint");
            hold.transform.SetParent(camGo.transform, false);
            hold.transform.localPosition = new Vector3(0.35f, -0.25f, 0.7f);

            var flashGo = new GameObject("Flashlight");
            flashGo.transform.SetParent(camGo.transform, false);
            var flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.range = config.vampire.range;
            flash.spotAngle = config.vampire.cone;
            flash.intensity = 4f;
            flash.enabled = false;

            player.AddComponent<PlayerInventory>();
            var motor = player.AddComponent<FirstPersonController>();
            motor.cameraPivot = pivot.transform;
            var avatar = player.AddComponent<PlayerAvatar>();
            avatar.viewCamera = cam;
            avatar.holdPoint = hold.transform;
            avatar.flashlight = flash;
            CheckoutAtDawn.Art.HotelArt.DressPlayer(player, Hex("#C4453C"), false);
            return player;
        }

        static void BuildHud(GameObject player)
        {
            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var prompt = CreateText(canvasGo.transform, "Prompt", new Vector2(0.5f, 0.5f), new Vector2(0f, -36f), 22, TextAnchor.MiddleCenter);
            var stamina = CreateText(canvasGo.transform, "Stamina", new Vector2(0f, 0f), new Vector2(140f, 40f), 18, TextAnchor.MiddleLeft);
            var slots = CreateText(canvasGo.transform, "Slots", new Vector2(1f, 0f), new Vector2(-220f, 40f), 18, TextAnchor.MiddleRight);
            var hint = CreateText(canvasGo.transform, "Hint", new Vector2(0.5f, 0f), new Vector2(0f, 108f), 16, TextAnchor.LowerCenter);
            hint.text = "Night 1  ·  Check guests in  ·  Flashlight angers vampires  ·  Noise angers mummies";
            var voice = CreateText(canvasGo.transform, "Voice", new Vector2(0.5f, 0f), new Vector2(0f, 48f), 16, TextAnchor.LowerCenter);
            voice.text = "Voice silence   Z whisper  X talk  C shout";
            var clock = CreateText(canvasGo.transform, "Clock", new Vector2(0.5f, 1f), new Vector2(0f, -16f), 28, TextAnchor.UpperCenter);
            var wallet = CreateText(canvasGo.transform, "Wallet", new Vector2(1f, 1f), new Vector2(-20f, -16f), 22, TextAnchor.UpperRight);
            var requests = CreateText(canvasGo.transform, "Requests", new Vector2(0f, 1f), new Vector2(20f, -64f), 18, TextAnchor.UpperLeft);
            requests.rectTransform.sizeDelta = new Vector2(640f, 160f);
            requests.horizontalOverflow = HorizontalWrapMode.Wrap;
            requests.verticalOverflow = VerticalWrapMode.Overflow;
            var result = CreateText(canvasGo.transform, "Result", new Vector2(0.5f, 0.5f), new Vector2(0f, 72f), 24, TextAnchor.MiddleCenter);

            var fillGo = new GameObject("StaminaFill");
            fillGo.transform.SetParent(canvasGo.transform, false);
            var fill = fillGo.AddComponent<Image>();
            fill.color = Hex("#7FE0D0");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 0f);
            fillRect.pivot = new Vector2(0f, 0f);
            fillRect.anchoredPosition = new Vector2(24f, 64f);
            fillRect.sizeDelta = new Vector2(180f, 12f);

            var hud = canvasGo.AddComponent<GrayboxHud>();
            hud.Bind(prompt, stamina, slots, fill);
            hud.clock = clock;
            hud.wallet = wallet;
            hud.requests = requests;
            hud.result = result;
            hud.hint = hint;
            hud.voice = voice;
            hud.ApplyLayout();
            player.GetComponent<PlayerAvatar>().hud = hud;

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }
        }

        static Text CreateText(Transform parent, string name, Vector2 anchor, Vector2 pos, int size, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            UiFonts.Apply(text, name == "Clock" || name == "Result");

            text.fontSize = size;
            text.color = Hex("#FFF4E0");
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rect = text.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(700f, 40f);
            return text;
        }

        static void MarkNonWalkableProps(GameObject root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                var n = renderer.gameObject.name;
                if (n.Contains("floor") || n.Contains("Step") || n.Contains("Ramp") || n.Contains("Landing") || n.Contains("Walk") || n.StartsWith("Wall"))
                {
                    continue;
                }

                var modifier = renderer.gameObject.GetComponent<NavMeshModifier>();
                if (modifier == null)
                {
                    modifier = renderer.gameObject.AddComponent<NavMeshModifier>();
                }

                modifier.ignoreFromBuild = true;
            }
        }

        static void BakeNavMesh(GameObject root)
        {
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.08f;
            surface.BuildNavMesh();
        }

        static void AddStairLinks(GameObject root, GameConfig config)
        {
            CreateLink(root, "WestGroundLink", new Vector3(1.2f, 0.1f, 9.2f), new Vector3(-0.4f, 0.15f, 9.2f));
            CreateLink(root, "EastGroundLink", new Vector3(30.8f, 0.1f, 9.2f), new Vector3(32.4f, 0.15f, 9.2f));
            CreateLink(root, "WestUpperLink", new Vector3(-0.2f, config.hotel.floorGap + 0.1f, 10.8f), new Vector3(1.2f, config.hotel.floorGap + 0.1f, 10.8f));
            CreateLink(root, "EastUpperLink", new Vector3(32.2f, config.hotel.floorGap + 0.1f, 10.8f), new Vector3(30.8f, config.hotel.floorGap + 0.1f, 10.8f));
            CreateLink(root, "WestRampLink", new Vector3(-0.3f, 0.2f, 9.2f), new Vector3(-3.6f, config.hotel.floorGap + 0.1f, 9.2f));
            CreateLink(root, "EastRampLink", new Vector3(32.3f, 0.2f, 9.2f), new Vector3(35.6f, config.hotel.floorGap + 0.1f, 9.2f));
            CreateLink(root, "WestTurnLink", new Vector3(-3.6f, config.hotel.floorGap + 0.1f, 9.2f), new Vector3(-3.6f, config.hotel.floorGap + 0.1f, 10.8f));
            CreateLink(root, "EastTurnLink", new Vector3(35.6f, config.hotel.floorGap + 0.1f, 9.2f), new Vector3(35.6f, config.hotel.floorGap + 0.1f, 10.8f));
        }

        static void CreateLink(GameObject root, string name, Vector3 start, Vector3 end)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, true);
            var link = go.AddComponent<NavMeshLink>();
            link.startPoint = start;
            link.endPoint = end;
            link.width = 2f;
            link.bidirectional = true;
        }

        static void EnsureBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuGenerator.BootPath, true),
                new EditorBuildSettingsScene(MenuGenerator.MenuPath, true),
                new EditorBuildSettingsScene(HotelScenePath, true)
            };
        }

        static void CreateSource(Transform root, string itemId, Vector3 position, float hold, MaterialSet mats)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Source_" + itemId;
            go.transform.SetParent(root, true);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
            go.GetComponent<Renderer>().sharedMaterial = mats.Accent;
            var source = go.AddComponent<ItemSource>();
            source.itemId = itemId;
            source.holdSeconds = hold;
            source.spawnPoint = go.transform;
        }

        static void PlaceNightObjects(Transform root)
        {
            var ledger = GameObject.Find("Ledger");
            if (ledger != null)
            {
                ledger.transform.localScale = new Vector3(1.2f, 0.35f, 0.8f);
                if (ledger.GetComponent<LedgerInteractable>() == null)
                {
                    ledger.AddComponent<LedgerInteractable>();
                }
            }

            var director = new GameObject("NightDirector");
            director.AddComponent<NightDirector>();
            director.AddComponent<RunFlow>();
            director.AddComponent<CheckoutAtDawn.Net.NightAuthority>();
            director.AddComponent<CheckoutAtDawn.UI.AudioDirector>();
            director.AddComponent<CheckoutAtDawn.UI.TutorialDirector>();
            director.AddComponent<CheckoutAtDawn.UI.PauseDirector>();

            var phone = GameObject.Find("Phone");
            if (phone != null && phone.GetComponent<CheckoutAtDawn.Items.PhoneInteractable>() == null)
            {
                phone.AddComponent<CheckoutAtDawn.Items.PhoneInteractable>();
            }

            var fuse = GameObject.Find("FuseBox");
            if (fuse != null && fuse.GetComponent<CheckoutAtDawn.Items.FuseInteractable>() == null)
            {
                fuse.AddComponent<CheckoutAtDawn.Items.FuseInteractable>();
            }
        }

        static void CreateWindow(Transform root, int room, Vector3 position, MaterialSet mats)
        {
            CreateProp(root, "Window" + room, position, new Vector3(1.6f, 1.2f, 0.25f), mats.Accent);
            var window = GameObject.Find("Window" + room);
            if (window != null)
            {
                var curtain = window.AddComponent<CurtainInteractable>();
                curtain.roomNumber = room;
            }
        }

        static void CreateProp(Transform root, string name, Vector3 position, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, true);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void CreateSlab(Transform root, string name, float x0, float x1, float z0, float z1, float topY, float thickness, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, true);
            go.transform.position = new Vector3((x0 + x1) * 0.5f, topY - thickness * 0.5f, (z0 + z1) * 0.5f);
            go.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), thickness, Mathf.Abs(z1 - z0));
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void WallX(Transform root, Material mat, float z, float x0, float x1, float y, float height, float thickness, List<Vector2> openings)
        {
            foreach (var span in Spans(x0, x1, openings))
            {
                CreateSlab(root, "WallX", span.x, span.y, z - thickness * 0.5f, z + thickness * 0.5f, y + height, height, mat);
            }
        }

        static void WallZ(Transform root, Material mat, float x, float z0, float z1, float y, float height, float thickness, List<Vector2> openings)
        {
            foreach (var span in Spans(z0, z1, openings))
            {
                CreateSlab(root, "WallZ", x - thickness * 0.5f, x + thickness * 0.5f, span.x, span.y, y + height, height, mat);
            }
        }

        static List<Vector2> Spans(float start, float end, List<Vector2> openings)
        {
            var spans = new List<Vector2>();
            var cursor = start;
            if (openings != null)
            {
                openings.Sort((a, b) => a.x.CompareTo(b.x));
                foreach (var opening in openings)
                {
                    if (opening.x > cursor)
                    {
                        spans.Add(new Vector2(cursor, opening.x));
                    }

                    cursor = Mathf.Max(cursor, opening.y);
                }
            }

            if (end > cursor)
            {
                spans.Add(new Vector2(cursor, end));
            }

            return spans;
        }

        static List<Vector2> Open(float a, float b)
        {
            return new List<Vector2> { new Vector2(a, b) };
        }

        static Color Hex(string html)
        {
            Color color;
            ColorUtility.TryParseHtmlString(html, out color);
            return color;
        }

        sealed class MaterialSet
        {
            public Material Wall;
            public Material Wood;
            public Material Carpet;
            public Material Floor;
            public Material Lamp;
            public Material Door;
            public Material Accent;
        }
    }
}
