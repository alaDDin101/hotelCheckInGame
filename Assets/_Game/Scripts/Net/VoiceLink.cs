using System.IO;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CheckoutAtDawn.Net
{
    public sealed class VoiceLink : MonoBehaviour
    {
        public static VoiceLink Instance { get; private set; }

        bool handlersReady;
        bool steamVoice;
        float sendTimer;
        readonly System.Collections.Generic.Dictionary<ulong, VoiceSpeaker> speakers = new System.Collections.Generic.Dictionary<ulong, VoiceSpeaker>();
        readonly System.Collections.Generic.Dictionary<ulong, float> lastPacket = new System.Collections.Generic.Dictionary<ulong, float>();

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            StopSteamVoice();
            var manager = GameNetwork.Manager;
            if (handlersReady && manager != null && manager.CustomMessagingManager != null)
            {
                manager.CustomMessagingManager.UnregisterNamedMessageHandler("cad-voice");
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            var manager = GameNetwork.Manager;
            if (manager == null || !manager.IsListening || manager.CustomMessagingManager == null)
            {
                StopSteamVoice();
                return;
            }

            EnsureHandlers(manager);
            sendTimer -= Time.deltaTime;
            if (sendTimer > 0f)
            {
                return;
            }

            sendTimer = GameConfig.Current.voice.packetSeconds;
            byte[] payload;
            byte kind;
            int rate;
            if (!Capture(out payload, out kind, out rate) || payload == null || payload.Length == 0)
            {
                return;
            }

            var localId = manager.LocalClientId;
            if (manager.IsServer)
            {
                Relay(manager, localId, kind, rate, payload, NetworkManager.ServerClientId);
            }
            else
            {
                Send(manager, NetworkManager.ServerClientId, localId, kind, rate, payload);
            }
        }

        void EnsureHandlers(NetworkManager manager)
        {
            if (handlersReady)
            {
                return;
            }

            manager.CustomMessagingManager.RegisterNamedMessageHandler("cad-voice", OnVoice);
            handlersReady = true;
        }

        bool Capture(out byte[] payload, out byte kind, out int rate)
        {
            payload = null;
            kind = 0;
            rate = GameConfig.Current.voice.offlineRate;
            var player = PlayerAvatar.Local;
            var captureGate = VoiceCapture.Local;
            if (player == null || player.Downed || player.VoiceBand == VoiceRules.Silence || (captureGate != null && !captureGate.GateOpen()))
            {
                StopSteamVoice();
                return false;
            }

            if (FakeSteam.Ready)
            {
                try
                {
                    if (!steamVoice)
                    {
                        Steamworks.SteamUser.VoiceRecord = true;
                        steamVoice = true;
                    }

                    if (Steamworks.SteamUser.HasVoiceData)
                    {
                        payload = Steamworks.SteamUser.ReadVoiceDataBytes();
                        kind = 1;
                        rate = (int)Steamworks.SteamUser.OptimalSampleRate;
                        if (rate <= 0)
                        {
                            rate = 24000;
                        }

                        return payload != null && payload.Length > 0;
                    }
                }
                catch (System.Exception)
                {
                    steamVoice = false;
                }
            }

            var capture = VoiceCapture.Local;
            if (capture == null)
            {
                return false;
            }

            payload = capture.TakePacket(GameConfig.Current.voice.offlineRate, GameConfig.Current.voice.packetSeconds);
            kind = 0;
            rate = GameConfig.Current.voice.offlineRate;
            return payload != null && payload.Length > 0;
        }

        void StopSteamVoice()
        {
            if (!steamVoice)
            {
                return;
            }

            steamVoice = false;
            try
            {
                if (FakeSteam.Ready)
                {
                    Steamworks.SteamUser.VoiceRecord = false;
                }
            }
            catch (System.Exception)
            {
            }
        }

        void OnVoice(ulong sender, FastBufferReader reader)
        {
            ulong claimed;
            byte kind;
            int rate;
            int length;
            reader.ReadValueSafe(out claimed);
            reader.ReadValueSafe(out kind);
            reader.ReadValueSafe(out rate);
            reader.ReadValueSafe(out length);
            if (length <= 0 || length > 8192 || !VoiceRules.SampleRateAllowed(rate))
            {
                return;
            }

            var payload = new byte[length];
            reader.ReadBytesSafe(ref payload, length);
            var manager = GameNetwork.Manager;
            ulong speaker;
            if (manager == null || !VoiceRules.TryResolveSpeaker(manager.IsServer, sender, claimed, NetworkManager.ServerClientId, out speaker))
            {
                return;
            }

            var connected = IsConnected(manager, speaker);
            if (!connected)
            {
                return;
            }

            if (speaker != manager.LocalClientId && !VoiceRules.SpeakerAllowed(speaker, manager.LocalClientId, connected))
            {
                return;
            }

            float last;
            if (!lastPacket.TryGetValue(speaker, out last))
            {
                last = -1f;
            }

            var packetSeconds = GameConfig.Current != null ? GameConfig.Current.voice.packetSeconds : 0.1f;
            if (!VoiceRules.PacketAllowed(Time.time, last, packetSeconds))
            {
                return;
            }

            lastPacket[speaker] = Time.time;
            if (manager.IsServer && sender != NetworkManager.ServerClientId)
            {
                Relay(manager, speaker, kind, rate, payload, sender);
            }

            Play(speaker, kind, rate, payload);
        }

        static bool IsConnected(NetworkManager manager, ulong speaker)
        {
            if (manager == null)
            {
                return false;
            }

            foreach (var id in manager.ConnectedClientsIds)
            {
                if (id == speaker)
                {
                    return true;
                }
            }

            return false;
        }

        void Relay(NetworkManager manager, ulong speaker, byte kind, int rate, byte[] payload, ulong except)
        {
            foreach (var id in manager.ConnectedClientsIds)
            {
                if (id == except || id == speaker)
                {
                    continue;
                }

                Send(manager, id, speaker, kind, rate, payload);
            }
        }

        static void Send(NetworkManager manager, ulong target, ulong speaker, byte kind, int rate, byte[] payload)
        {
            var size = FastBufferWriter.GetWriteSize(speaker) + FastBufferWriter.GetWriteSize(kind) + FastBufferWriter.GetWriteSize(rate) + FastBufferWriter.GetWriteSize(payload.Length) + payload.Length + 16;
            using (var writer = new FastBufferWriter(size, Allocator.Temp))
            {
                writer.WriteValueSafe(speaker);
                writer.WriteValueSafe(kind);
                writer.WriteValueSafe(rate);
                writer.WriteValueSafe(payload.Length);
                writer.WriteBytesSafe(payload);
                manager.CustomMessagingManager.SendNamedMessage("cad-voice", target, writer, NetworkDelivery.Unreliable);
            }
        }

        void Play(ulong speaker, byte kind, int rate, byte[] payload)
        {
            var manager = GameNetwork.Manager;
            if (manager != null && speaker == manager.LocalClientId)
            {
                return;
            }

            var pcm = kind == 1 ? Decompress(payload) : payload;
            if (pcm == null || pcm.Length == 0)
            {
                return;
            }

            PlayerAvatar avatar;
            if (!RemoteCrew.TryGet(speaker, out avatar) || avatar == null || !avatar.RemoteControlled)
            {
                return;
            }

            VoiceSpeaker voice;
            if (!speakers.TryGetValue(speaker, out voice) || voice == null)
            {
                voice = avatar.GetComponent<VoiceSpeaker>();
                if (voice == null)
                {
                    voice = avatar.gameObject.AddComponent<VoiceSpeaker>();
                }

                speakers[speaker] = voice;
            }

            voice.PushPcm16(pcm, rate);
        }

        static byte[] Decompress(byte[] compressed)
        {
            try
            {
                using (var output = new MemoryStream())
                {
                    var written = Steamworks.SteamUser.DecompressVoice(compressed, output);
                    if (written <= 0)
                    {
                        return null;
                    }

                    var bytes = output.ToArray();
                    if (bytes.Length > written)
                    {
                        var trimmed = new byte[written];
                        System.Buffer.BlockCopy(bytes, 0, trimmed, 0, written);
                        return trimmed;
                    }

                    return bytes;
                }
            }
            catch (System.Exception)
            {
                return null;
            }
        }
    }
}
