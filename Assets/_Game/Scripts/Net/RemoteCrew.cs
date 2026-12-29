using System.Collections.Generic;
using System.Globalization;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.Net
{
    public static class RemoteCrew
    {
        static readonly Dictionary<ulong, PlayerAvatar> players = new Dictionary<ulong, PlayerAvatar>();
        static readonly Dictionary<ulong, float> lastVoice = new Dictionary<ulong, float>();
        static readonly Dictionary<ulong, float> lastSprint = new Dictionary<ulong, float>();

        public static IEnumerable<KeyValuePair<ulong, PlayerAvatar>> All
        {
            get { return players; }
        }

        public static PlayerAvatar PlayerFor(ulong id)
        {
            PlayerAvatar player;
            if (players.TryGetValue(id, out player) && player != null)
            {
                return player;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Remote_" + id;
            go.transform.localScale = new Vector3(0.56f, 0.85f, 0.56f);
            var renderer = go.GetComponent<Renderer>();
            renderer.material.color = ColorFor(id);
            Object.Destroy(go.GetComponent<Collider>());
            CheckoutAtDawn.Art.HotelArt.DressPlayer(go, ColorFor(id), true);
            var body = go.AddComponent<CharacterController>();
            body.height = 1.7f;
            body.radius = 0.28f;
            go.AddComponent<PlayerInventory>();
            var hold = new GameObject("Hold");
            hold.transform.SetParent(go.transform, false);
            hold.transform.localPosition = new Vector3(0.25f, 1.2f, 0.45f);
            PlayerAvatar.CreatingRemote = true;
            var avatar = go.AddComponent<PlayerAvatar>();
            PlayerAvatar.CreatingRemote = false;
            avatar.RemoteControlled = true;
            avatar.holdPoint = hold.transform;
            if (avatar.Inventory != null)
            {
                avatar.Inventory.Setup(hold.transform, RunModifiers.PocketSlots);
            }

            var flashGo = new GameObject("Flashlight");
            flashGo.transform.SetParent(go.transform, false);
            flashGo.transform.localPosition = new Vector3(0f, 1.5f, 0.2f);
            var flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.range = 8f;
            flash.spotAngle = 30f;
            flash.enabled = false;
            avatar.flashlight = flash;
            var camGo = new GameObject("RemoteView");
            camGo.transform.SetParent(go.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            avatar.viewCamera = camGo.AddComponent<Camera>();
            avatar.viewCamera.enabled = false;
            players[id] = avatar;
            return avatar;
        }

        public static void Apply(ulong id, string payload)
        {
            var player = PlayerFor(id);
            var parts = payload.Split('|');
            if (parts.Length < 7)
            {
                return;
            }

            player.transform.position = new Vector3(
                float.Parse(parts[0], CultureInfo.InvariantCulture),
                float.Parse(parts[1], CultureInfo.InvariantCulture),
                float.Parse(parts[2], CultureInfo.InvariantCulture));
            if (player.flashlight != null)
            {
                player.flashlight.enabled = parts[3] == "1";
            }

            player.RemoteSprinting = parts[4] == "1";
            player.SetVoiceBand(parts[5]);
            player.RemoteDowned = parts[6] == "1";
            if (parts.Length >= 9)
            {
                player.transform.rotation = Quaternion.Euler(0f, float.Parse(parts[7], CultureInfo.InvariantCulture), 0f);
                if (player.viewCamera != null)
                {
                    player.viewCamera.transform.localRotation = Quaternion.Euler(float.Parse(parts[8], CultureInfo.InvariantCulture), 0f, 0f);
                }
            }

            EmitNoise(id, player);
        }

        public static void ApplyPose(PlayerAvatar player, string[] bits)
        {
            if (player == null || bits.Length < 11)
            {
                return;
            }

            player.transform.position = new Vector3(
                float.Parse(bits[2], CultureInfo.InvariantCulture),
                float.Parse(bits[3], CultureInfo.InvariantCulture),
                float.Parse(bits[4], CultureInfo.InvariantCulture));
            player.transform.rotation = Quaternion.Euler(0f, float.Parse(bits[5], CultureInfo.InvariantCulture), 0f);
            if (player.viewCamera != null)
            {
                player.viewCamera.transform.localRotation = Quaternion.Euler(float.Parse(bits[6], CultureInfo.InvariantCulture), 0f, 0f);
            }

            if (player.flashlight != null)
            {
                player.flashlight.enabled = bits[7] == "1";
            }

            player.RemoteSprinting = bits[8] == "1";
            player.SetVoiceBand(bits[9]);
            player.RemoteDowned = bits[10] == "1";
        }

        public static void TickAll()
        {
            foreach (var pair in players)
            {
                if (pair.Value != null)
                {
                    pair.Value.TickRemoteDown();
                }
            }
        }

        static void EmitNoise(ulong id, PlayerAvatar player)
        {
            if (player == null || player.Downed)
            {
                return;
            }

            var cfg = GameConfig.Current;
            var now = Time.time;
            float last;
            if (player.RemoteSprinting)
            {
                lastSprint.TryGetValue(id, out last);
                if (NoiseRules.CanEmit(now, last, cfg.noise.eventInterval))
                {
                    NoiseBus.Emit(player.transform.position, RunModifiers.SprintNoise);
                    lastSprint[id] = now;
                }
            }

            var radius = NoiseRules.RadiusForVoice(player.VoiceBand, cfg.noise.whisper, cfg.noise.talk, cfg.noise.shout);
            if (radius <= 0f)
            {
                return;
            }

            lastVoice.TryGetValue(id, out last);
            if (NoiseRules.CanEmit(now, last, cfg.noise.eventInterval))
            {
                NoiseBus.Emit(player.transform.position, radius);
                lastVoice[id] = now;
            }
        }

        static Color ColorFor(ulong id)
        {
            var colors = new[]
            {
                new Color(0.75f, 0.18f, 0.18f),
                new Color(0.2f, 0.4f, 0.8f),
                new Color(0.2f, 0.65f, 0.3f),
                new Color(0.85f, 0.75f, 0.2f)
            };
            return colors[id % 4];
        }
    }
}
