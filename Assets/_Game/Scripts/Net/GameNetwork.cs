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

            Status = SteamReady ? "Steam host " + code : "Offline host " + code;
            var session = RunSession.Ensure();
            session.Mode = SessionMode.Host;
            session.LobbyCode = code;
            session.PlayerCount = 1;
            pendingCode = code;
            pendingHost = true;
            pendingSince = Time.realtimeSinceStartup;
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

            Status = SteamReady ? "Steam join " + code : "Offline join " + code;
            var session = RunSession.Ensure();
            session.Mode = SessionMode.Client;
            session.JoinCode = code;
            pendingCode = code;
            pendingHost = false;
            pendingSince = Time.realtimeSinceStartup;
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
            Manager.OnClientDisconnectCallback += OnClientGone;

            var useSteam = SteamReady && FakeSteam.LobbyReady && FakeSteam.HostSteamId != 0;
            if (useSteam)
            {
                var facepunch = go.AddComponent<FacepunchTransport>();
                if (!host)
                {
                    facepunch.targetSteamId = FakeSteam.HostSteamId;
                }

                Manager.NetworkConfig.NetworkTransport = facepunch;
            }
            else
            {
                var utp = go.AddComponent<UnityTransport>();
                var port = (ushort)UdpNightLink.PortFor(code);
                utp.SetConnectionData(host ? "0.0.0.0" : "127.0.0.1", port, "0.0.0.0");
                Manager.NetworkConfig.NetworkTransport = utp;
            }
        }

        static void OnClientGone(ulong clientId)
        {
            if (Manager == null || Manager.IsServer)
            {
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
    }
}
