using System.Collections.Generic;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Items;
using UnityEngine;

namespace CheckoutAtDawn.Art
{
    public static class HotelArt
    {
        static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();

        public static readonly Color Wall = Hex("#2B2440");
        public static readonly Color Wood = Hex("#7A4E3A");
        public static readonly Color Lamp = Hex("#FFC36B");
        public static readonly Color Carpet = Hex("#8E2F45");
        public static readonly Color Accent = Hex("#7FE0D0");
        public static readonly Color Danger = Hex("#FF4D4D");
        public static readonly Color Cream = Hex("#FFF4E0");
        public static readonly Color Night = Hex("#1A1630");

        public static void DressGuest(GameObject body, string typeId)
        {
            if (body == null)
            {
                return;
            }

            HideRootRenderer(body);
            var look = Fresh(body.transform, "Look");
            if (typeId == "vampire")
            {
                Part(look, "Body", PrimitiveType.Cube, new Vector3(0f, -0.05f, 0f), new Vector3(0.42f, 1.15f, 0.28f), Hex("#3A1020"));
                Part(look, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0.02f), new Vector3(0.38f, 0.42f, 0.36f), Hex("#E7D3C4"));
                Part(look, "Collar", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), new Vector3(0.72f, 0.38f, 0.22f), Hex("#1A0A12"));
                Part(look, "Cape", PrimitiveType.Cube, new Vector3(0f, -0.05f, -0.22f), new Vector3(0.7f, 1.2f, 0.08f), Hex("#4A1020"));
                Part(look, "EarL", PrimitiveType.Cube, new Vector3(-0.16f, 0.92f, 0f), new Vector3(0.08f, 0.18f, 0.06f), Hex("#E7D3C4"));
                Part(look, "EarR", PrimitiveType.Cube, new Vector3(0.16f, 0.92f, 0f), new Vector3(0.08f, 0.18f, 0.06f), Hex("#E7D3C4"));
                Part(look, "EyeL", PrimitiveType.Sphere, new Vector3(-0.08f, 0.76f, 0.16f), Vector3.one * 0.07f, Danger);
                Part(look, "EyeR", PrimitiveType.Sphere, new Vector3(0.08f, 0.76f, 0.16f), Vector3.one * 0.07f, Danger);
            }
            else if (typeId == "werewolf")
            {
                Part(look, "Body", PrimitiveType.Cube, new Vector3(0f, -0.12f, 0.04f), new Vector3(0.7f, 0.85f, 0.48f), Hex("#5A4030"));
                Part(look, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.42f, 0.22f), new Vector3(0.48f, 0.4f, 0.46f), Hex("#6A4A34"));
                Part(look, "Snout", PrimitiveType.Cube, new Vector3(0f, 0.34f, 0.48f), new Vector3(0.22f, 0.16f, 0.28f), Hex("#3A281C"));
                Part(look, "EarL", PrimitiveType.Cube, new Vector3(-0.16f, 0.66f, 0.16f), new Vector3(0.1f, 0.22f, 0.08f), Hex("#5A4030"));
                Part(look, "EarR", PrimitiveType.Cube, new Vector3(0.16f, 0.66f, 0.16f), new Vector3(0.1f, 0.22f, 0.08f), Hex("#5A4030"));
                Part(look, "PawL", PrimitiveType.Cube, new Vector3(-0.38f, -0.62f, 0.16f), new Vector3(0.28f, 0.16f, 0.36f), Hex("#3A281C"));
                Part(look, "PawR", PrimitiveType.Cube, new Vector3(0.38f, -0.62f, 0.16f), new Vector3(0.28f, 0.16f, 0.36f), Hex("#3A281C"));
                Part(look, "Tail", PrimitiveType.Cube, new Vector3(0f, -0.2f, -0.42f), new Vector3(0.14f, 0.14f, 0.55f), Hex("#5A4030"));
                look.localRotation = Quaternion.Euler(16f, 0f, 0f);
            }
            else if (typeId == "ghost")
            {
                Part(look, "Sheet", PrimitiveType.Cube, new Vector3(0f, -0.05f, 0f), new Vector3(0.85f, 1.15f, 0.55f), Hex("#D7F6F0"));
                Part(look, "Hem", PrimitiveType.Cube, new Vector3(0f, -0.62f, 0f), new Vector3(1.05f, 0.22f, 0.7f), Accent);
                Part(look, "EyeL", PrimitiveType.Sphere, new Vector3(-0.16f, 0.28f, 0.28f), Vector3.one * 0.16f, Lamp, true);
                Part(look, "EyeR", PrimitiveType.Sphere, new Vector3(0.16f, 0.28f, 0.28f), Vector3.one * 0.16f, Lamp, true);
            }
            else
            {
                Part(look, "Body", PrimitiveType.Cube, new Vector3(0f, -0.08f, 0f), new Vector3(0.92f, 1.05f, 0.58f), Hex("#D9C89A"));
                Part(look, "Head", PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.02f), new Vector3(0.5f, 0.42f, 0.44f), Hex("#EFE4C4"));
                Part(look, "WrapA", PrimitiveType.Cube, new Vector3(0f, 0.18f, 0.3f), new Vector3(0.98f, 0.12f, 0.08f), Hex("#F7F0DC"));
                Part(look, "WrapB", PrimitiveType.Cube, new Vector3(0.08f, -0.14f, 0.3f), new Vector3(0.98f, 0.12f, 0.08f), Hex("#F7F0DC"));
                Part(look, "WrapBackA", PrimitiveType.Cube, new Vector3(0f, 0.16f, -0.3f), new Vector3(0.98f, 0.12f, 0.08f), Hex("#F7F0DC"));
                Part(look, "WrapBackB", PrimitiveType.Cube, new Vector3(-0.06f, -0.16f, -0.3f), new Vector3(0.98f, 0.12f, 0.08f), Hex("#F7F0DC"));
                Part(look, "Trail", PrimitiveType.Cube, new Vector3(0.48f, -0.42f, -0.18f), new Vector3(0.14f, 0.1f, 0.95f), Hex("#F7F0DC"));
                Part(look, "EyeL", PrimitiveType.Sphere, new Vector3(-0.1f, 0.64f, 0.22f), Vector3.one * 0.08f, Night);
                Part(look, "EyeR", PrimitiveType.Sphere, new Vector3(0.1f, 0.64f, 0.22f), Vector3.one * 0.08f, Night);
            }
        }

        public static void Idle(Transform body, string typeId)
        {
            if (body == null)
            {
                return;
            }

            var look = body.Find("Look");
            if (look == null)
            {
                return;
            }

            if (typeId == "ghost")
            {
                var bob = Mathf.Sin(Time.time * 2.2f) * 0.08f;
                look.localPosition = new Vector3(0f, bob, 0f);
            }
        }

        public static void DressPlayer(GameObject body, Color uniform, bool visible)
        {
            if (body == null)
            {
                return;
            }

            HideRootRenderer(body);
            var look = Fresh(body.transform, "Look");
            Part(look, "Body", PrimitiveType.Cube, new Vector3(0f, 0.72f, 0f), new Vector3(0.46f, 0.7f, 0.3f), uniform);
            Part(look, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.28f, 0.02f), new Vector3(0.42f, 0.42f, 0.42f), Hex("#F0D2B6"));
            Part(look, "Cap", PrimitiveType.Cube, new Vector3(0f, 1.5f, 0.02f), new Vector3(0.4f, 0.12f, 0.4f), uniform);
            Part(look, "Brim", PrimitiveType.Cube, new Vector3(0f, 1.44f, 0.16f), new Vector3(0.34f, 0.04f, 0.16f), Wood);
            Part(look, "LegL", PrimitiveType.Cube, new Vector3(-0.12f, 0.28f, 0f), new Vector3(0.16f, 0.5f, 0.16f), Night);
            Part(look, "LegR", PrimitiveType.Cube, new Vector3(0.12f, 0.28f, 0f), new Vector3(0.16f, 0.5f, 0.16f), Night);
            if (body.transform.Find("Mouth") == null)
            {
                Part(body.transform, "Mouth", PrimitiveType.Cube, new Vector3(0f, 1.2f, 0.2f), new Vector3(0.14f, 0.04f, 0.04f), Hex("#6A3030"));
            }

            if (!visible)
            {
                var renderers = look.GetComponentsInChildren<Renderer>();
                for (var i = 0; i < renderers.Length; i++)
                {
                    renderers[i].enabled = false;
                }
            }
        }

        public static void DressItem(GameObject item, string itemId)
        {
            if (item == null)
            {
                return;
            }

            HideRootRenderer(item);
            var look = Fresh(item.transform, "Look");
            BuildItem(look, itemId);
        }

        public static void DressSource(GameObject source, string itemId)
        {
            if (source == null)
            {
                return;
            }

            HideRootRenderer(source);
            var look = Fresh(source.transform, "Look");
            BuildItem(look, itemId);
        }

        public static void DecorateHotel(Transform root)
        {
            if (root == null || root.Find("Decor") != null)
            {
                return;
            }

            var decor = new GameObject("Decor");
            decor.transform.SetParent(root, false);

            Prop(decor.transform, "DeskTop", new Vector3(16f, 1.22f, 7.2f), new Vector3(3.3f, 0.08f, 1.2f), Wood);
            Sphere(decor.transform, "DeskBell", new Vector3(15.2f, 1.36f, 6.9f), new Vector3(0.18f, 0.12f, 0.18f), Lamp);
            Prop(decor.transform, "DeskBellBase", new Vector3(15.2f, 1.28f, 6.9f), new Vector3(0.2f, 0.04f, 0.2f), Wood);
            Prop(decor.transform, "KeyRail", new Vector3(14.4f, 1.22f, 6.55f), new Vector3(2.8f, 0.06f, 0.08f), Lamp);
            Prop(decor.transform, "LobbyRug", new Vector3(16f, 0.03f, 4.6f), new Vector3(4.2f, 0.04f, 3.2f), Carpet);
            Prop(decor.transform, "Sign", new Vector3(16f, 2.5f, 7.7f), new Vector3(1.8f, 0.4f, 0.08f), Accent);
            Sphere(decor.transform, "SignMoon", new Vector3(15.35f, 2.5f, 7.62f), new Vector3(0.24f, 0.24f, 0.08f), Cream);
            Prop(decor.transform, "SignMark", new Vector3(16.15f, 2.5f, 7.64f), new Vector3(0.7f, 0.08f, 0.03f), Cream);

            for (var room = 101; room <= 108; room++)
            {
                var bed = GameObject.Find("Bed" + room);
                if (bed == null)
                {
                    continue;
                }

                var p = bed.transform.position;
                Prop(decor.transform, "Pillow" + room, p + new Vector3(0f, 0.32f, -0.45f), new Vector3(0.7f, 0.16f, 0.4f), Cream);
                Prop(decor.transform, "Headboard" + room, p + new Vector3(0f, 0.45f, -0.85f), new Vector3(2.2f, 0.9f, 0.12f), Wood);
            }

            DressNamed("FrontDesk");
            DressNamed("Ledger");
            DressNamed("Phone");
            DressNamed("Fridge");
            DressNamed("FuseBox");
            DressNamed("ShopCounter");

            var sources = Object.FindObjectsByType<ItemSource>(FindObjectsInactive.Exclude);
            for (var i = 0; i < sources.Length; i++)
            {
                if (sources[i] != null)
                {
                    DressSource(sources[i].gameObject, sources[i].itemId);
                }
            }
        }

        static void DressNamed(string name)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                return;
            }

            if (name == "Ledger")
            {
                HideRootRenderer(go);
                var look = Fresh(go.transform, "Look");
                Part(look, "Page", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.7f, 0.04f, 0.45f), Cream);
                Part(look, "Cover", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0f), new Vector3(0.76f, 0.03f, 0.5f), Carpet);
            }
            else if (name == "Phone")
            {
                HideRootRenderer(go);
                var look = Fresh(go.transform, "Look");
                Part(look, "Base", PrimitiveType.Cube, Vector3.zero, new Vector3(0.28f, 0.1f, 0.22f), Night);
                Part(look, "Handset", PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), new Vector3(0.26f, 0.06f, 0.08f), Accent);
            }
            else if (name == "Fridge")
            {
                Tint(go, Hex("#D5E4EA"));
                var look = Fresh(go.transform, "Look");
                Part(look, "Handle", PrimitiveType.Cube, new Vector3(0.42f, 0.1f, -0.52f), new Vector3(0.06f, 0.4f, 0.06f), Lamp);
            }
            else if (name == "FuseBox")
            {
                Tint(go, Hex("#3A3348"));
                var look = Fresh(go.transform, "Look");
                Part(look, "Switch", PrimitiveType.Cube, new Vector3(0f, 0f, -0.12f), new Vector3(0.12f, 0.22f, 0.06f), Danger);
            }
        }

        static void BuildItem(Transform look, string itemId)
        {
            if (itemId != null && itemId.StartsWith("key"))
            {
                Part(look, "Head", PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), new Vector3(0.16f, 0.16f, 0.05f), Lamp);
                Part(look, "Shaft", PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(0.05f, 0.22f, 0.05f), Lamp);
                Part(look, "Tooth", PrimitiveType.Cube, new Vector3(0.06f, -0.14f, 0f), new Vector3(0.08f, 0.04f, 0.04f), Lamp);
                return;
            }

            var color = WorldItem.ColorFor(itemId);
            if (itemId == ItemIds.BloodJuice)
            {
                Part(look, "Bottle", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.12f, 0.16f, 0.12f), color);
                Part(look, "Cork", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.06f, 0.04f, 0.06f), Wood);
            }
            else if (itemId == ItemIds.Pillow)
            {
                Part(look, "Pillow", PrimitiveType.Cube, Vector3.zero, new Vector3(0.34f, 0.12f, 0.24f), color);
            }
            else if (itemId == ItemIds.Candle || itemId == ItemIds.LitCandle)
            {
                Part(look, "Wax", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.08f, 0.14f, 0.08f), color);
                Part(look, "Flame", PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0f), Vector3.one * 0.08f, itemId == ItemIds.LitCandle ? Lamp : Cream, itemId == ItemIds.LitCandle);
            }
            else if (itemId == ItemIds.Bandage)
            {
                Part(look, "Roll", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.16f, 0.08f, 0.16f), color);
            }
            else if (itemId == ItemIds.MusicBox)
            {
                Part(look, "Box", PrimitiveType.Cube, Vector3.zero, new Vector3(0.22f, 0.14f, 0.18f), color);
                Part(look, "Lid", PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), new Vector3(0.22f, 0.04f, 0.18f), Lamp);
            }
            else if (itemId == ItemIds.ChewToy)
            {
                Part(look, "Bone", PrimitiveType.Cube, Vector3.zero, new Vector3(0.28f, 0.08f, 0.08f), color);
                Part(look, "EndA", PrimitiveType.Sphere, new Vector3(-0.14f, 0f, 0f), Vector3.one * 0.12f, color);
                Part(look, "EndB", PrimitiveType.Sphere, new Vector3(0.14f, 0f, 0f), Vector3.one * 0.12f, color);
            }
            else if (itemId == ItemIds.ChamomileTea)
            {
                Part(look, "Cup", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.12f, 0.08f, 0.12f), Cream);
                Part(look, "Tea", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(0.1f, 0.03f, 0.1f), color);
            }
            else
            {
                Part(look, "Steak", PrimitiveType.Cube, Vector3.zero, new Vector3(0.26f, 0.08f, 0.18f), color);
            }
        }

        static Transform Fresh(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(existing.gameObject);
                }
                else
                {
                    Object.DestroyImmediate(existing.gameObject);
                }
            }

            var look = new GameObject(name);
            look.transform.SetParent(parent, false);
            return look.transform;
        }

        static void Part(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Color color, bool glow = false)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            var scale = parent.lossyScale;
            part.transform.localPosition = Divide(localPosition, scale);
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = Divide(localScale, scale);
            var collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(collider);
                }
                else
                {
                    Object.DestroyImmediate(collider);
                }
            }

            var renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = Mat(color, glow);
            }
        }

        static void Sphere(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.name = name;
            part.transform.SetParent(parent, true);
            part.transform.position = position;
            part.transform.localScale = scale;
            var collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            part.GetComponent<Renderer>().sharedMaterial = Mat(color, false);
        }

        static void Prop(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, true);
            part.transform.position = position;
            part.transform.localScale = scale;
            var collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            part.GetComponent<Renderer>().sharedMaterial = Mat(color, false);
        }

        static void HideRootRenderer(GameObject body)
        {
            var renderer = body.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }
        }

        static void Tint(GameObject body, Color color)
        {
            var renderer = body.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = Mat(color, false);
            }
        }

        static Material Mat(Color color, bool glow)
        {
            var key = color.GetHashCode() ^ (glow ? 1 : 0);
            Material material;
            if (Materials.TryGetValue(key, out material) && material != null)
            {
                return material;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (glow && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.4f);
            }

            Materials[key] = material;
            return material;
        }

        static Vector3 Divide(Vector3 value, Vector3 scale)
        {
            return new Vector3(
                Mathf.Abs(scale.x) < 0.0001f ? value.x : value.x / scale.x,
                Mathf.Abs(scale.y) < 0.0001f ? value.y : value.y / scale.y,
                Mathf.Abs(scale.z) < 0.0001f ? value.z : value.z / scale.z);
        }

        static Color Hex(string html)
        {
            Color color;
            ColorUtility.TryParseHtmlString(html, out color);
            return color;
        }
    }
}
