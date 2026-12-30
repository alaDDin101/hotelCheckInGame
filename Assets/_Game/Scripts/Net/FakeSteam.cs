using System;
using System.Collections.Generic;
using UnityEngine;

namespace CheckoutAtDawn.Net
{
    public static class FakeSteam
    {
        public const uint AppId = 480;
        public const uint SpacewarAppId = 480;

        static bool tried;
        static bool ready;
        static bool quitHooked;
        static bool leaveRequested;
        static string hostedCode;
        static ulong hostedLobby;
        static ulong joinedLobby;
        static ulong hostSteamId;
        static ulong localSteamId;
        static bool lobbyReady;
        static int sessionEpoch;
        static int hostEpoch;
        static int joinEpoch;
        static int friendEpoch;
        static System.Threading.Tasks.Task<Steamworks.Data.Lobby?> hostTask;
        static System.Threading.Tasks.Task<Steamworks.Data.Lobby[]> listTask;
        static string pendingJoin;
        static System.Threading.Tasks.Task<Steamworks.Data.Lobby[]> friendTask;
        static readonly List<string> friendCodes = new List<string>();

        public static bool Ready
        {
            get { return ready; }
        }

        public static ulong HostSteamId
        {
            get { return hostSteamId; }
        }

        public static bool LobbyReady
        {
            get { return lobbyReady; }
        }

        public static bool LeaveRequested
        {
            get { return leaveRequested; }
        }

        public static bool UsingSpacewarAppId
        {
            get { return AppId == SpacewarAppId; }
        }

        public static string SpacewarLimitation
        {
            get
            {
                return "Steam AppId 480 is Spacewar. Public lobbies are shared with Spacewar. A real Steam AppId is required before external tests.";
            }
        }

        public static bool TryInit()
        {
            HookQuit();
            if (tried)
            {
                return ready;
            }

            tried = true;
            try
            {
                if (!Steamworks.SteamClient.IsValid)
                {
                    Steamworks.SteamClient.Init(AppId, false);
                }

                ready = Steamworks.SteamClient.IsValid;
                if (ready)
                {
                    localSteamId = Steamworks.SteamClient.SteamId;
                    hostSteamId = localSteamId;
                    if (UsingSpacewarAppId)
                    {
                        Debug.LogWarning(SpacewarLimitation);
                    }
                }
            }
            catch (Exception e)
            {
                ready = false;
                Debug.Log("Steam unavailable, using offline lobby. " + e.Message);
            }

            return ready;
        }

        public static void Tick()
        {
            if (!ready)
            {
                return;
            }

            try
            {
                Steamworks.SteamClient.RunCallbacks();
                FinishHostLobby();
                FinishJoinLobby();
                FinishFriendLobbies();
            }
            catch (Exception)
            {
                ready = false;
            }
        }

        public static void HostLobby(string code)
        {
            hostedCode = code;
            if (!TryInit())
            {
                return;
            }

            try
            {
                hostEpoch = sessionEpoch;
                hostTask = Steamworks.SteamMatchmaking.CreateLobbyAsync(4);
            }
            catch (Exception e)
            {
                Debug.Log("Steam lobby host failed: " + e.Message);
            }
        }

        static void FinishHostLobby()
        {
            if (hostTask == null || !hostTask.IsCompleted)
            {
                return;
            }

            if (hostEpoch != sessionEpoch)
            {
                LeaveFinishedHostLobby(hostTask);
                hostTask = null;
                return;
            }

            try
            {
                if (hostTask.Result.HasValue)
                {
                    var lobby = hostTask.Result.Value;
                    lobby.SetPublic();
                    lobby.SetJoinable(true);
                    lobby.SetData("code", hostedCode);
                    hostedLobby = lobby.Id;
                    hostSteamId = Steamworks.SteamClient.SteamId;
                    lobbyReady = hostedLobby != 0;
                    if (UsingSpacewarAppId)
                    {
                        Debug.LogWarning("Hosting a public Spacewar lobby because AppId is 480.");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.Log("Steam lobby host failed: " + e.Message);
            }

            hostTask = null;
        }

        public static bool FindLobby(string code)
        {
            if (!TryInit())
            {
                return false;
            }

            pendingJoin = code;
            try
            {
                joinEpoch = sessionEpoch;
                listTask = Steamworks.SteamMatchmaking.LobbyList.WithKeyValue("code", code).RequestAsync();
            }
            catch (Exception e)
            {
                Debug.Log("Steam lobby join failed: " + e.Message);
            }

            return false;
        }

        static void FinishJoinLobby()
        {
            if (listTask == null || !listTask.IsCompleted || string.IsNullOrEmpty(pendingJoin))
            {
                return;
            }

            if (joinEpoch != sessionEpoch)
            {
                listTask = null;
                pendingJoin = null;
                return;
            }

            try
            {
                var lobbies = listTask.Result;
                if (lobbies != null)
                {
                    foreach (var lobby in lobbies)
                    {
                        if (lobby.GetData("code") == pendingJoin)
                        {
                            hostSteamId = lobby.Owner.Id;
                            joinedLobby = lobby.Id;
                            lobby.Join();
                            lobbyReady = true;
                            break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.Log("Steam lobby join failed: " + e.Message);
            }

            listTask = null;
            pendingJoin = null;
        }

        public static List<string> FriendLobbies()
        {
            if (!TryInit())
            {
                return friendCodes;
            }

            if (friendTask == null)
            {
                try
                {
                    friendEpoch = sessionEpoch;
                    friendTask = Steamworks.SteamMatchmaking.LobbyList.RequestAsync();
                }
                catch (Exception)
                {
                    friendTask = null;
                }
            }

            return friendCodes;
        }

        static void FinishFriendLobbies()
        {
            if (friendTask == null || !friendTask.IsCompleted)
            {
                return;
            }

            if (friendEpoch != sessionEpoch)
            {
                friendTask = null;
                return;
            }

            friendCodes.Clear();
            try
            {
                var lobbies = friendTask.Result;
                if (lobbies != null)
                {
                    foreach (var lobby in lobbies)
                    {
                        var code = lobby.GetData("code");
                        if (!string.IsNullOrEmpty(code) && !friendCodes.Contains(code))
                        {
                            friendCodes.Add(code);
                        }
                    }
                }
            }
            catch (Exception)
            {
            }

            friendTask = null;
        }

        public static void WriteCloud(string json)
        {
            if (string.IsNullOrEmpty(json) || !TryInit())
            {
                return;
            }

            try
            {
                Steamworks.SteamRemoteStorage.FileWrite("checkout-at-dawn.json", System.Text.Encoding.UTF8.GetBytes(json));
            }
            catch (Exception e)
            {
                Debug.Log("Steam cloud write failed: " + e.Message);
            }
        }

        public static string ReadCloud()
        {
            if (!TryInit())
            {
                return null;
            }

            try
            {
                if (!Steamworks.SteamRemoteStorage.FileExists("checkout-at-dawn.json"))
                {
                    return null;
                }

                var bytes = Steamworks.SteamRemoteStorage.FileRead("checkout-at-dawn.json");
                return bytes == null ? null : System.Text.Encoding.UTF8.GetString(bytes);
            }
            catch (Exception e)
            {
                Debug.Log("Steam cloud read failed: " + e.Message);
                return null;
            }
        }

        public static bool OpenInvite()
        {
            if (!TryInit() || hostedLobby == 0)
            {
                return false;
            }

            try
            {
                var friends = System.Type.GetType("Steamworks.SteamFriends, Facepunch.Steamworks");
                if (friends == null)
                {
                    foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
                    {
                        friends = assembly.GetType("Steamworks.SteamFriends");
                        if (friends != null)
                        {
                            break;
                        }
                    }
                }

                if (friends == null)
                {
                    return false;
                }

                var method = friends.GetMethod("OpenGameInviteOverlay");
                if (method == null)
                {
                    return false;
                }

                var args = method.GetParameters();
                if (args.Length != 1)
                {
                    return false;
                }

                object lobbyId = hostedLobby;
                if (args[0].ParameterType != typeof(ulong))
                {
                    lobbyId = System.Activator.CreateInstance(args[0].ParameterType);
                    var field = args[0].ParameterType.GetField("Value");
                    if (field != null)
                    {
                        field.SetValue(lobbyId, hostedLobby);
                    }
                    else
                    {
                        return false;
                    }
                }

                method.Invoke(null, new[] { lobbyId });
                return true;
            }
            catch (Exception e)
            {
                Debug.Log("Steam invite failed: " + e.Message);
                return false;
            }
        }

        public static void Shutdown()
        {
            EndSession();
        }

        public static void EndSession()
        {
            sessionEpoch++;
            CancelPendingTasks();
            LeaveActiveLobbies();
            hostedCode = null;
            hostedLobby = 0;
            joinedLobby = 0;
            lobbyReady = false;
            if (ready)
            {
                hostSteamId = localSteamId;
            }
            else
            {
                tried = false;
            }
        }

        public static void Quit()
        {
            EndSession();
            if (!ready)
            {
                tried = false;
                return;
            }

            try
            {
                Steamworks.SteamClient.Shutdown();
            }
            catch (Exception)
            {
            }

            ready = false;
            tried = false;
            localSteamId = 0;
            hostSteamId = 0;
        }

        static void CancelPendingTasks()
        {
            if (hostTask != null && hostTask.IsCompleted)
            {
                LeaveFinishedHostLobby(hostTask);
            }

            if (listTask != null && listTask.IsCompleted && !string.IsNullOrEmpty(pendingJoin))
            {
                try
                {
                    var lobbies = listTask.Result;
                    if (lobbies != null)
                    {
                        foreach (var lobby in lobbies)
                        {
                            if (lobby.GetData("code") == pendingJoin)
                            {
                                joinedLobby = lobby.Id;
                                break;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                }
            }

            hostTask = null;
            listTask = null;
            friendTask = null;
            pendingJoin = null;
        }

        static void LeaveFinishedHostLobby(System.Threading.Tasks.Task<Steamworks.Data.Lobby?> task)
        {
            if (task == null || !task.IsCompleted)
            {
                return;
            }

            try
            {
                if (task.Result.HasValue)
                {
                    LeaveLobbyId(task.Result.Value.Id);
                    leaveRequested = true;
                }
            }
            catch (Exception)
            {
            }
        }

        public static void ApplyStaleHostLobbyForTest(ulong lobbyId)
        {
            LeaveLobbyId(lobbyId);
            if (lobbyId != 0)
            {
                leaveRequested = true;
            }

            hostedLobby = 0;
            lobbyReady = false;
        }

        static void LeaveActiveLobbies()
        {
            leaveRequested = hostedLobby != 0 || joinedLobby != 0;
            if (!leaveRequested)
            {
                return;
            }

            if (!ready)
            {
                return;
            }

            LeaveLobbyId(hostedLobby);
            if (joinedLobby != 0 && joinedLobby != hostedLobby)
            {
                LeaveLobbyId(joinedLobby);
            }
        }

        static void LeaveLobbyId(ulong lobbyId)
        {
            if (lobbyId == 0)
            {
                return;
            }

            try
            {
                var lobby = new Steamworks.Data.Lobby(lobbyId);
                lobby.Leave();
            }
            catch (Exception e)
            {
                Debug.Log("Steam lobby leave failed: " + e.Message);
            }
        }

        static void HookQuit()
        {
            if (quitHooked)
            {
                return;
            }

            quitHooked = true;
            Application.quitting += Quit;
        }

        public static void BindLobbyForTest(ulong lobbyId)
        {
            hostedLobby = lobbyId;
            lobbyReady = lobbyId != 0;
        }
    }
}
