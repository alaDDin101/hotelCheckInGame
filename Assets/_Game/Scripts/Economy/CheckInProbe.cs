using System.IO;
using CheckoutAtDawn.Guests;
using CheckoutAtDawn.Items;
using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.Economy
{
    public sealed class CheckInProbe : MonoBehaviour
    {
        float waited;
        float settle;
        string stage = "start";
        bool finished;

        void Update()
        {
            if (finished)
            {
                return;
            }

            waited += Time.deltaTime;
            var night = NightDirector.Instance;
            var player = PlayerAvatar.Local;
            if (night == null || player == null)
            {
                FailIfLate("night or player missing");
                return;
            }

            if (player.Motor != null)
            {
                player.Motor.Locked = true;
            }

            if (stage == "start")
            {
                night.PilotStart();
                night.IntroRemainingSkip();
                stage = "guest";
                waited = 0f;
                return;
            }

            if (stage == "guest")
            {
                var guest = night.DeskGuest;
                if (guest != null && guest.Phase == GuestPhase.WaitingAtDesk)
                {
                    Place(player, new Vector3(16f, 0.1f, 5.4f));
                    Aim(player, new Vector3(16f, 0.9f, 7.1f));
                    if (!Settled())
                    {
                        return;
                    }

                    var target = player.PeekTarget();
                    if (target == null)
                    {
                        Fail("desk look found no target");
                        return;
                    }

                    if (!(target is LedgerInteractable) && target != guest)
                    {
                        Fail("desk look hit " + target.gameObject.name);
                        return;
                    }

                    player.DebugInteractHeld = true;
                    stage = "hold";
                    waited = 0f;
                    return;
                }

                FailIfLate("guest never reached the desk");
                return;
            }

            if (stage == "hold")
            {
                var guest = night.DeskGuest;
                if (guest == null)
                {
                    player.DebugInteractHeld = false;
                    Fail("desk guest left during the check-in hold");
                    return;
                }

                Place(player, new Vector3(16f, 0.1f, 5.4f));
                Aim(player, new Vector3(16f, 0.9f, 7.1f));
                player.DebugInteractHeld = true;
                if (guest.Phase == GuestPhase.WaitingForKey && guest.RoomNumber >= 101)
                {
                    player.DebugInteractHeld = false;
                    var desk = GameObject.Find("FrontDesk");
                    var ledger = desk != null ? desk.GetComponent<LedgerInteractable>() : null;
                    if (ledger != null && (ledger.CanInteract(player) || ledger.HoldSeconds > 0f))
                    {
                        Fail("desk still asks for a check-in hold after the room was assigned");
                        return;
                    }

                    if (guest.HoldSeconds > 0f)
                    {
                        Fail("guest still asks for a check-in hold after the room was assigned");
                        return;
                    }

                    stage = "key";
                    waited = 0f;
                    return;
                }

                if (waited > 4f)
                {
                    var target = player.PeekTarget();
                    var session = CheckoutAtDawn.Core.RunSession.Instance;
                    player.DebugInteractHeld = false;
                    Fail("hold did not assign a room. phase " + guest.Phase + " mode " + (session != null ? session.Mode.ToString() : "none") + " target " + (target != null ? target.gameObject.name : "none"));
                }

                return;
            }

            if (stage == "key")
            {
                var room = night.DeskGuest != null ? night.DeskGuest.RoomNumber : night.PendingRoom;
                var source = GameObject.Find("Source_key" + room);
                if (source == null)
                {
                    Fail("missing key source " + room);
                    return;
                }

                var keyPos = source.transform.position;
                Place(player, new Vector3(keyPos.x, 0.1f, keyPos.z - 1.15f));
                Aim(player, keyPos);
                if (!Settled())
                {
                    return;
                }

                var target = player.PeekTarget();
                var keySource = target as ItemSource;
                if (keySource == null || keySource.itemId != "key" + room)
                {
                    var cam = player.viewCamera;
                    var hits = cam == null ? new RaycastHit[0] : Physics.RaycastAll(cam.transform.position, cam.transform.forward, 2.2f);
                    var names = hits.Length + " hits";
                    for (var h = 0; h < hits.Length && h < 4; h++)
                    {
                        names += " " + hits[h].collider.gameObject.name;
                    }

                    var keyInteract = source.GetComponent<ItemSource>();
                    Fail("key look hit " + (target != null ? target.gameObject.name : "nothing") + " key at " + source.transform.position + " player " + player.transform.position + " cam " + (cam != null ? cam.transform.position.ToString() : "none") + " can " + (keyInteract != null && keyInteract.CanInteract(player)) + " " + names);
                    return;
                }

                keySource.Interact(player);
                if (player.Inventory.Hand == null || player.Inventory.Hand.itemId != "key" + room)
                {
                    Fail("key was not taken");
                    return;
                }

                stage = "give";
                waited = 0f;
                return;
            }

            if (stage == "give")
            {
                var guest = night.DeskGuest;
                if (guest == null)
                {
                    Fail("desk guest left before the key");
                    return;
                }

                Place(player, new Vector3(16f, 0.1f, 4.9f));
                Aim(player, guest.transform.position + Vector3.up * 0.8f);
                if (!Settled())
                {
                    return;
                }

                var target = player.PeekTarget();
                if (target != guest)
                {
                    Fail("guest look hit " + (target != null ? target.gameObject.name : "nothing"));
                    return;
                }

                guest.Interact(player);
                if (!guest.CheckedIn)
                {
                    Fail("guest was not checked in");
                    return;
                }

                Finish("check-in passed: room " + guest.RoomNumber + " " + guest.TypeId);
            }
        }

        bool Settled()
        {
            settle += Time.deltaTime;
            if (settle < 0.2f)
            {
                return false;
            }

            settle = 0f;
            return true;
        }

        static void Place(PlayerAvatar player, Vector3 position)
        {
            var body = player.GetComponent<CharacterController>();
            if (body != null)
            {
                body.enabled = false;
            }

            player.transform.position = position;
            if (body != null)
            {
                body.enabled = true;
            }
        }

        static void Aim(PlayerAvatar player, Vector3 point)
        {
            var flat = point - player.transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.001f)
            {
                player.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            }

            if (player.viewCamera == null)
            {
                return;
            }

            var eye = player.transform.position + Vector3.up * 1.6f;
            player.viewCamera.transform.position = eye;
            player.viewCamera.transform.rotation = Quaternion.LookRotation((point - eye).normalized, Vector3.up);
            if (player.Motor != null && player.Motor.cameraPivot != null)
            {
                player.Motor.cameraPivot.rotation = player.viewCamera.transform.rotation;
            }
        }

        void FailIfLate(string reason)
        {
            if (waited > 40f)
            {
                Fail(reason);
            }
        }

        void Fail(string reason)
        {
            Finish("check-in failed: " + reason);
        }

        void Finish(string line)
        {
            finished = true;
            var local = PlayerAvatar.Local;
            if (local != null)
            {
                local.DebugInteractHeld = false;
                if (local.Motor != null)
                {
                    local.Motor.Locked = false;
                }
            }

            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-checkin-result.txt"));
            File.WriteAllText(path, line);
            Debug.Log(line);
        }
    }
}
