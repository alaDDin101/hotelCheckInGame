using System;
using System.Collections.Generic;
using UnityEngine;

namespace CheckoutAtDawn.Net
{
    public static class FakeSteam
    {
        static bool tried;
        static bool ready;
        static string hostedCode;
        static ulong hostedLobby;
        static ulong hostSteamId;
        static bool lobbyReady;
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

        public static bool TryInit()
        {
            if (tried)
            {
                return ready;
            }

            tried = true;
            try
            {
                if (!Steamworks.SteamClient.IsValid)
                {
                    Steamworks.SteamClient.Init(480, false);
                }

                ready = Steamworks.SteamClient.IsValid;
                if (ready)
                {
                    hostSteamId = Steamworks.SteamClient.SteamId;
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
            hostedCode = null;
            hostedLobby = 0;
            lobbyReady = false;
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
        }
    }
}
