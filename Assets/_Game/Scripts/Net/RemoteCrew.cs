using System.Collections.Generic;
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
        static readonly Dictionary<ulong, float> lastState = new Dictionary<ulong, float>();
        static readonly Dictionary<ulong, float> lastPoseTime = new Dictionary<ulong, float>();
        static readonly Dictionary<ulong, Vector3> lastPose = new Dictionary<ulong, Vector3>();
        static readonly HashSet<ulong> posed = new HashSet<ulong>();
        static readonly HashSet<ulong> gone = new HashSet<ulong>();

        public static IEnumerable<KeyValuePair<ulong, PlayerAvatar>> All
        {
            get { return players; }
        }

        public static bool TryGet(ulong id, out PlayerAvatar player)
        {
            return players.TryGetValue(id, out player) && player != null;
        }

        public static bool TryGetId(PlayerAvatar player, out ulong id)
        {
            foreach (var pair in players)
            {
                if (pair.Value == player)
                {
                    id = pair.Key;
                    return true;
                }
            }

            id = 0;
            return false;
        }

        public static PlayerAvatar Existing(ulong id)
        {
            PlayerAvatar player;
            if (TryGet(id, out player))
            {
                return player;
            }

            return null;
        }

        public static bool IsGone(ulong id)
        {
            return gone.Contains(id);
        }

        public static void Allow(ulong id)
        {
            gone.Remove(id);
        }

        public static void Forget(ulong id)
        {
            gone.Add(id);
            Drop(id);
        }

        public static void Drop(ulong id)
        {
            PlayerAvatar player;
            if (players.TryGetValue(id, out player) && player != null)
            {
                Object.Destroy(player.gameObject);
            }

            players.Remove(id);
            lastVoice.Remove(id);
            lastSprint.Remove(id);
            lastState.Remove(id);
            lastPoseTime.Remove(id);
            lastPose.Remove(id);
            posed.Remove(id);
        }

        public static void Clear()
        {
            var ids = new List<ulong>(players.Keys);
            for (var i = 0; i < ids.Count; i++)
            {
                Drop(ids[i]);
            }

            players.Clear();
            lastVoice.Clear();
            lastSprint.Clear();
            lastState.Clear();
            lastPoseTime.Clear();
            lastPose.Clear();
            posed.Clear();
            gone.Clear();
        }

        public static PlayerAvatar PlayerFor(ulong id)
        {
            if (gone.Contains(id))
            {
                return null;
            }

            PlayerAvatar player;
            if (TryGet(id, out player))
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
            if (gone.Contains(id))
            {
                return;
            }

            float x;
            float y;
            float z;
            float yaw;
            float pitch;
            bool hasLook;
            if (!NetRules.TryParseState(payload, out x, out y, out z, out yaw, out pitch, out hasLook))
            {
                return;
            }

            var now = Time.time;
            float last;
            if (!lastState.TryGetValue(id, out last))
            {
                last = -1f;
            }

            if (!NetRules.RateAllowed(now, last, NetRules.StateMinInterval))
            {
                return;
            }

            lastState[id] = now;
            var player = PlayerFor(id);
            if (player == null)
            {
                return;
            }

            var parts = payload.Split('|');
            if (player.flashlight != null)
            {
                player.flashlight.enabled = parts[3] == "1";
            }

            player.RemoteSprinting = parts[4] == "1";
            player.SetVoiceBand(parts[5]);
            var clientDown = parts[6] == "1";
            player.ApplyNetworkDown(clientDown);
            var acceptPose = !posed.Contains(id) || (!player.Downed && !clientDown);
            if (!acceptPose)
            {
                lastPose.Remove(id);
                lastPoseTime.Remove(id);
                EmitNoise(id, player);
                return;
            }

            Vector3 previous;
            var hasLast = lastPose.TryGetValue(id, out previous);
            float acceptedAt;
            var dt = hasLast && lastPoseTime.TryGetValue(id, out acceptedAt) ? now - acceptedAt : 0f;
            if (!NetRules.MoveAllowed(hasLast, previous.x, previous.y, previous.z, x, y, z, dt))
            {
                return;
            }

            player.transform.position = new Vector3(x, y, z);
            if (hasLook)
            {
                player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (player.viewCamera != null)
                {
                    player.viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
            }

            posed.Add(id);
            lastPose[id] = player.transform.position;
            lastPoseTime[id] = now;
            EmitNoise(id, player);
        }

        public static void ApplyPose(PlayerAvatar player, string[] bits)
        {
            if (player == null || bits.Length < 11)
            {
                return;
            }

            float x;
            float y;
            float z;
            float yaw;
            float pitch;
            if (!NetRules.TryParseFloat(bits[2], out x) || !NetRules.TryParseFloat(bits[3], out y) || !NetRules.TryParseFloat(bits[4], out z)
                || !NetRules.TryParseFloat(bits[5], out yaw) || !NetRules.TryParseFloat(bits[6], out pitch))
            {
                return;
            }

            player.transform.position = new Vector3(x, y, z);
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (player.viewCamera != null)
            {
                player.viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            if (player.flashlight != null)
            {
                player.flashlight.enabled = bits[7] == "1";
            }

            player.RemoteSprinting = bits[8] == "1";
            player.SetVoiceBand(bits[9]);
            player.ApplyNetworkDown(bits[10] == "1");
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
