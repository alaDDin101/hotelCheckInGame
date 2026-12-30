using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using Netcode.Transports.Facepunch;

namespace CheckoutAtDawn.Net
{
    public static class GameNetwork
    {
        public static bool SteamReady { get; private set; }
        public static string Status { get; private set; }
        public static NetworkManager Manager { get; private set; }
        public static bool LeaveSession;
        public static bool UsingLoopback { get; private set; }

        static string pendingCode;
        static bool pendingHost;
        static float pendingSince;

        public static bool StartHost(string code)
        {
            SteamReady = FakeSteam.TryInit();
            if (SteamReady)
            {
                FakeSteam.HostLobby(code);
            }

            ApplyTransportStatus(SteamReady, SteamReady, true, code);
            var session = RunSession.Ensure();
            session.Mode = SessionMode.Host;
            session.LobbyCode = code;
            session.PlayerCount = 1;
            pendingCode = code;
            pendingHost = true;
            pendingSince = Time.realtimeSinceStartup;
            UsingLoopback = false;
            if (!SteamReady)
            {
                BeginPending();
            }

            return LobbyRules.IsValidCode(code);
        }

        public static bool StartClient(string code)
        {
            SteamReady = FakeSteam.TryInit();
            if (SteamReady)
            {
                FakeSteam.FindLobby(code);
            }

            ApplyTransportStatus(SteamReady, SteamReady, false, code);
            var session = RunSession.Ensure();
            session.Mode = SessionMode.Client;
            session.JoinCode = code;
            pendingCode = code;
            pendingHost = false;
            pendingSince = Time.realtimeSinceStartup;
            UsingLoopback = false;
            if (!SteamReady)
            {
                BeginPending();
            }

            return LobbyRules.IsValidCode(code);
        }

        public static void Tick()
        {
            FakeSteam.Tick();
            if (string.IsNullOrEmpty(pendingCode) || Manager != null)
            {
                return;
            }

            if (FakeSteam.LobbyReady || Time.realtimeSinceStartup - pendingSince > 8f)
            {
                BeginPending();
            }
        }

        public static string LoopbackFallbackStatus(string code)
        {
            return "Steam lobby timed out after 8s. Using local 127.0.0.1 for " + code;
        }

        public static string SpacewarStatusSuffix()
        {
            return FakeSteam.UsingSpacewarAppId ? " (AppId 480 Spacewar; real AppId required for external tests)" : string.Empty;
        }

        static void ApplyTransportStatus(bool steamReady, bool lobbyReady, bool host, string code)
        {
            if (steamReady && lobbyReady)
            {
                Status = (host ? "Steam host " : "Steam join ") + code + SpacewarStatusSuffix();
                return;
            }

            if (steamReady)
            {
                Status = LoopbackFallbackStatus(code) + SpacewarStatusSuffix();
                return;
            }

            Status = host ? "Offline host " + code : "Offline join " + code;
        }

        static void BeginPending()
        {
            if (string.IsNullOrEmpty(pendingCode))
            {
                return;
            }

            var code = pendingCode;
            var host = pendingHost;
            pendingCode = null;
            EnsureManager(code, host);
            if (Manager == null || Manager.IsListening)
            {
                return;
            }

            if (host) Manager.StartHost();
            else Manager.StartClient();
        }

        public static void Shutdown()
        {
            pendingCode = null;
            UsingLoopback = false;
            if (Manager != null)
            {
                if (Manager.IsListening)
                {
                    Manager.Shutdown();
                }

                Object.Destroy(Manager.gameObject);
                Manager = null;
            }

            FakeSteam.Shutdown();
            RemoteCrew.Clear();
            if (NightAuthority.Instance != null)
            {
                NightAuthority.Instance.ResetWorldState();
            }
            Status = "Offline";
        }

        static void EnsureManager(string code, bool host)
        {
            if (Manager != null)
            {
                return;
            }

            var go = new GameObject("NetworkManager");
            Object.DontDestroyOnLoad(go);
            Manager = go.AddComponent<NetworkManager>();
            Manager.NetworkConfig = new NetworkConfig();
            Manager.NetworkConfig.EnableSceneManagement = false;
            Manager.NetworkConfig.PlayerPrefab = null;
            Manager.NetworkConfig.ConnectionApproval = true;
            Manager.ConnectionApprovalCallback = ApproveJoin;
            Manager.OnClientConnectedCallback += OnClientJoined;
            Manager.OnClientDisconnectCallback += OnClientGone;

            var useSteam = SteamReady && FakeSteam.LobbyReady && FakeSteam.HostSteamId != 0;
            ApplyTransportStatus(SteamReady, useSteam, host, code);
            if (useSteam)
            {
                UsingLoopback = false;
                var facepunch = go.AddComponent<FacepunchTransport>();
                if (!host)
                {
                    facepunch.targetSteamId = FakeSteam.HostSteamId;
                }

                Manager.NetworkConfig.NetworkTransport = facepunch;
            }
            else
            {
                UsingLoopback = true;
                if (SteamReady)
                {
                    Debug.LogWarning(Status);
                }

                var utp = go.AddComponent<UnityTransport>();
                var port = (ushort)UdpNightLink.PortFor(code);
                utp.SetConnectionData(host ? "0.0.0.0" : "127.0.0.1", port, "0.0.0.0");
                Manager.NetworkConfig.NetworkTransport = utp;
            }
        }

        static void OnClientJoined(ulong clientId)
        {
            if (Manager != null && Manager.IsServer)
            {
                RemoteCrew.Allow(clientId);
            }
        }

        static void OnClientGone(ulong clientId)
        {
            if (Manager == null)
            {
                return;
            }

            if (Manager.IsServer)
            {
                RemoteCrew.Forget(clientId);
                return;
            }

            LeaveSession = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
        }

        static void ApproveJoin(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;
            response.Pending = false;
            var session = RunSession.Instance;
            var full = Manager != null && Manager.ConnectedClientsIds.Count >= 4;
            var locked = session != null && session.NightStarted;
            response.Approved = !full && !locked;
            if (!response.Approved)
            {
                response.Reason = locked ? "Night already started" : "Lobby full";
            }
        }

        public static void ApplyTransportStatusForTest(bool steamReady, bool lobbyReady, bool host, string code)
        {
            ApplyTransportStatus(steamReady, lobbyReady, host, code);
        }
    }
}
