#if UNITY_EDITOR
using System.IO;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Guests;
using CheckoutAtDawn.Items;
using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.Economy
{
    public sealed class NightAutopilot : MonoBehaviour
    {
        static string FlagPath
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-pilot.txt")); }
        }

        static string ResultPath
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-pilot-result.txt")); }
        }

        static float speed = 20f;
        static int runsLeft = 1;
        static int runsDone;
        static bool demo;
        static bool crash;
        static bool bootstrapped;
        static float fpsMin = 999f;
        static float fpsSum;
        static int fpsSamples;
        string status = "idle";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            speed = 20f;
            runsLeft = 1;
            runsDone = 0;
            demo = false;
            crash = false;
            bootstrapped = false;
            fpsMin = 999f;
            fpsSum = 0f;
            fpsSamples = 0;
        }

        void Start()
        {
            if (!File.Exists(FlagPath))
            {
                enabled = false;
                return;
            }

            if (!bootstrapped)
            {
                var text = File.ReadAllText(FlagPath);
                speed = ReadFloat(text, "speed", 20f);
                runsLeft = ReadInt(text, "runs", 1);
                demo = text.Contains("demo");
                crash = text.Contains("crash");
                RunSession.Ensure().BeginSolo(demo || crash);
                bootstrapped = true;
                WriteResult("running");
            }
        }

        void Update()
        {
            if (!enabled)
            {
                return;
            }

            Time.timeScale = speed;
            if (Time.unscaledDeltaTime > 0.0001f)
            {
                var fps = 1f / Time.unscaledDeltaTime;
                if (fps < fpsMin) fpsMin = fps;
                fpsSum += fps;
                fpsSamples++;
            }
            var night = NightDirector.Instance;
            var flow = RunFlow.Instance;
            var player = PlayerAvatar.Local;
            if (night == null || flow == null || player == null)
            {
                return;
            }

            if (player.flashlight != null)
            {
                player.flashlight.enabled = false;
            }

            if (night.InLobby)
            {
                night.PilotStart();
                return;
            }

            if (flow.Phase != "night")
            {
                if (flow.Phase == "result")
                {
                    FinishRun(night);
                    return;
                }

                flow.PilotAdvance();
                return;
            }

            if (night.NightOver)
            {
                return;
            }

            HandleEvent(night, player);
            HandleDesk(night, player);
            HandleRequests(night, player);
        }

        void FinishRun(NightDirector night)
        {
            runsDone++;
            runsLeft--;
            var paid = night.LastDawn != null && night.LastDawn.PaidRent;
            WriteResult((paid ? "won" : "lost") + " run " + runsDone + " wallet " + (night.LastDawn != null ? night.LastDawn.WalletAfter : 0));
            if (runsLeft > 0)
            {
                var session = RunSession.Ensure();
                session.BeginSolo(demo || crash);
                UnityEngine.SceneManagement.SceneManager.LoadScene("Hotel");
                return;
            }

            Time.timeScale = 1f;
            bootstrapped = false;
            var avg = fpsSamples > 0 ? fpsSum / fpsSamples : 0f;
            WriteResult("done runs " + runsDone + " last " + (paid ? "won" : "lost") + " fpsMin " + fpsMin.ToString("0") + " fpsAvg " + avg.ToString("0"));
            enabled = false;
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-pilot-stop.txt")), "stop");
        }

        void HandleEvent(NightDirector night, PlayerAvatar player)
        {
            if (night.ActiveEvent == "blackout")
            {
                var fuse = GameObject.Find("FuseBox");
                if (fuse != null)
                {
                    Teleport(player, fuse.transform.position + Vector3.back);
                    night.ResolveFuse();
                }
            }
            else if (night.ActiveEvent == "phone")
            {
                var phone = GameObject.Find("Phone");
                if (phone != null)
                {
                    Teleport(player, phone.transform.position + Vector3.back);
                    night.AnswerPhone();
                }
            }
        }

        void HandleDesk(NightDirector night, PlayerAvatar player)
        {
            var guest = night.DeskGuest;
            if (guest == null)
            {
                return;
            }

            if (guest.Phase == GuestPhase.WaitingAtDesk || guest.Phase == GuestPhase.WalkingToDesk)
            {
                var ledger = GameObject.Find("Ledger");
                if (ledger != null)
                {
                    Teleport(player, ledger.transform.position + Vector3.back);
                }

                night.CompleteLedger();
                return;
            }

            if (guest.Phase != GuestPhase.WaitingForKey)
            {
                return;
            }

            if (player.Inventory.Hand == null || player.Inventory.Hand.itemId != ItemIds.Key(guest.RoomNumber))
            {
                TakeItem(player, ItemIds.Key(guest.RoomNumber));
            }

            if (player.Inventory.Hand != null && player.Inventory.Hand.itemId == ItemIds.Key(guest.RoomNumber))
            {
                Teleport(player, guest.transform.position + Vector3.back);
                night.TryGiveKey(guest, player);
            }
        }

        void HandleRequests(NightDirector night, PlayerAvatar player)
        {
            GuestActor target = null;
            for (var i = 0; i < night.Guests.Count; i++)
            {
                var guest = night.Guests[i];
                if (guest == null || string.IsNullOrEmpty(guest.ActiveRequest) || guest.Phase != GuestPhase.InRoom)
                {
                    continue;
                }

                if (target == null || guest.RequestRemaining < target.RequestRemaining)
                {
                    target = guest;
                }
            }

            if (target == null)
            {
                CookIfNeeded(player);
                return;
            }

            if (target.ActiveRequest == ItemIds.Curtains)
            {
                var window = GameObject.Find("Window" + target.RoomNumber);
                var curtain = window != null ? window.GetComponent<CurtainInteractable>() : null;
                if (curtain != null)
                {
                    Teleport(player, window.transform.position + Vector3.back);
                    curtain.Interact(player);
                }

                return;
            }

            if (target.ActiveRequest == ItemIds.CookedSteak)
            {
                PrepareSteak(player);
                if (player.Inventory.Hand != null && player.Inventory.Hand.itemId == ItemIds.CookedSteak)
                {
                    Teleport(player, target.transform.position + Vector3.back);
                    night.TryDeliver(target, player);
                }

                return;
            }

            if (target.ActiveRequest == ItemIds.LitCandle)
            {
                if (player.Inventory.Hand == null || player.Inventory.Hand.itemId != ItemIds.Candle && player.Inventory.Hand.itemId != ItemIds.LitCandle)
                {
                    TakeItem(player, ItemIds.Candle);
                }

                var stove = FindAnyObjectByType<StoveStation>();
                if (stove != null && player.Inventory.Hand != null && player.Inventory.Hand.itemId == ItemIds.Candle)
                {
                    Teleport(player, stove.transform.position + Vector3.back);
                    stove.Interact(player);
                }

                if (player.Inventory.Hand != null && player.Inventory.Hand.itemId == ItemIds.LitCandle)
                {
                    Teleport(player, target.transform.position + Vector3.back);
                    night.TryDeliver(target, player);
                }

                return;
            }

            if (player.Inventory.Hand == null || player.Inventory.Hand.itemId != target.ActiveRequest)
            {
                TakeItem(player, target.ActiveRequest);
            }

            if (player.Inventory.Hand != null && player.Inventory.Hand.itemId == target.ActiveRequest)
            {
                Teleport(player, target.transform.position + Vector3.back);
                night.TryDeliver(target, player);
            }
        }

        void PrepareSteak(PlayerAvatar player)
        {
            var stove = FindAnyObjectByType<StoveStation>();
            if (stove == null)
            {
                return;
            }

            if (stove.cooking != null && stove.cooking.itemId == ItemIds.BurntSteak && player.Inventory.HasFreeSlot())
            {
                Teleport(player, stove.transform.position + Vector3.back);
                stove.Interact(player);
                return;
            }

            if (stove.cooking != null && stove.cooking.itemId == ItemIds.CookedSteak)
            {
                Teleport(player, stove.transform.position + Vector3.back);
                stove.Interact(player);
                return;
            }

            if (stove.cooking != null)
            {
                return;
            }

            if (player.Inventory.Hand == null || player.Inventory.Hand.itemId != ItemIds.RawSteak)
            {
                TakeItem(player, ItemIds.RawSteak);
            }

            if (player.Inventory.Hand != null && player.Inventory.Hand.itemId == ItemIds.RawSteak)
            {
                Teleport(player, stove.transform.position + Vector3.back);
                stove.Interact(player);
            }
        }

        void CookIfNeeded(PlayerAvatar player)
        {
            var stove = FindAnyObjectByType<StoveStation>();
            if (stove != null && stove.cooking != null && stove.cooking.itemId == ItemIds.CookedSteak && player.Inventory.HasFreeSlot())
            {
                stove.Interact(player);
            }
        }

        void TakeItem(PlayerAvatar player, string itemId)
        {
            if (!player.Inventory.HasFreeSlot())
            {
                if (player.Inventory.Hand != null)
                {
                    player.Inventory.DropHand(Vector3.zero);
                }
            }

            var sources = FindObjectsByType<ItemSource>(FindObjectsInactive.Exclude);
            for (var i = 0; i < sources.Length; i++)
            {
                if (sources[i] != null && sources[i].itemId == itemId && sources[i].CanInteract(player))
                {
                    Teleport(player, sources[i].transform.position + Vector3.back * 0.6f);
                    sources[i].Interact(player);
                    return;
                }
            }
        }

        static void Teleport(PlayerAvatar player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            player.transform.position = point + Vector3.up * 0.1f;
            if (body != null) body.enabled = true;
        }

        void WriteResult(string line)
        {
            status = line;
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, line + "\n" + status);
        }

        static float ReadFloat(string text, string key, float fallback)
        {
            var token = key + "=";
            var index = text.IndexOf(token);
            if (index < 0) return fallback;
            float value;
            return float.TryParse(text.Substring(index + token.Length).Split(' ', '\n', '\r')[0], out value) ? value : fallback;
        }

        static int ReadInt(string text, string key, int fallback)
        {
            return Mathf.RoundToInt(ReadFloat(text, key, fallback));
        }
    }
}
#endif
