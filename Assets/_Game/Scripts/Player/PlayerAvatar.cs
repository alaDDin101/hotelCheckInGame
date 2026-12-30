using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Items;
using CheckoutAtDawn.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CheckoutAtDawn.Player
{
    public sealed class PlayerAvatar : MonoBehaviour
    {
        public static PlayerAvatar Local { get; private set; }
        public static bool CreatingRemote;
        public static readonly System.Collections.Generic.List<PlayerAvatar> All = new System.Collections.Generic.List<PlayerAvatar>();

        public Camera viewCamera;
        public Transform holdPoint;
        public Light flashlight;
        public GrayboxHud hud;
        public bool RemoteControlled;
        public bool RemoteSprinting;
        public bool RemoteDowned;

        public PlayerInventory Inventory { get; private set; }
        public FirstPersonController Motor { get; private set; }
        public Camera ViewCamera { get { return viewCamera; } }
        public bool Downed { get { return RemoteControlled ? RemoteDowned : downed; } }
        public string VoiceBand { get; private set; }
        public bool SprintingNow
        {
            get { return RemoteControlled ? RemoteSprinting : Motor != null && Motor.Sprinting; }
        }

        public float DownRemaining { get { return downTimer; } }
        public float LookPitch
        {
            get { return viewCamera != null ? viewCamera.transform.localEulerAngles.x : 0f; }
        }

        Interactable current;
        float holdTimer;
        bool holdSpent;
        bool debugInteractWasHeld;
        public bool DebugInteractHeld;
        float throwCharge;
        bool chargingThrow;
        float downTimer;
        float lastVoiceNoise = -999f;
        float lastSprintNoise = -999f;
        CharacterController body;
        bool downed;
        float stagger;
        float reviveHold;
        GameObject pingMarker;
        float pingLeft;

        void Awake()
        {
            Inventory = GetComponent<PlayerInventory>();
            Motor = GetComponent<FirstPersonController>();
            body = GetComponent<CharacterController>();
            VoiceBand = VoiceRules.Silence;
            if (CreatingRemote)
            {
                RemoteControlled = true;
                if (Inventory != null)
                {
                    Inventory.Setup(holdPoint, RunModifiers.PocketSlots);
                }

                All.Add(this);
                return;
            }

            if (hud == null)
            {
                hud = FindFirstObjectByType<GrayboxHud>();
            }

            if (Inventory != null)
            {
                Inventory.Setup(holdPoint, RunModifiers.PocketSlots);
            }

            Local = this;
            if (!All.Contains(this))
            {
                All.Add(this);
            }
            if (GetComponent<VoiceCapture>() == null)
            {
                gameObject.AddComponent<VoiceCapture>();
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            var save = SaveStore.Load();
            if (viewCamera != null)
            {
                viewCamera.fieldOfView = save.fov > 0f ? save.fov : GameConfig.Current.player.fov;
            }
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (Local == this)
            {
                Local = null;
            }
        }

        public void SetVoiceBand(string band)
        {
            VoiceBand = string.IsNullOrEmpty(band) ? VoiceRules.Silence : band;
            var mouth = transform.Find("Mouth");
            if (mouth != null)
            {
                var open = VoiceBand == VoiceRules.Shout ? 0.16f : VoiceBand == VoiceRules.Talk ? 0.1f : VoiceBand == VoiceRules.Whisper ? 0.06f : 0.04f;
                mouth.localScale = new Vector3(0.18f, open, 0.04f);
            }
        }

        void Update()
        {
            if (RemoteControlled || Local != this)
            {
                return;
            }

            if (CheckoutAtDawn.UI.PauseDirector.Open)
            {
                return;
            }

            if (stagger > 0f)
            {
                stagger -= Time.deltaTime;
                return;
            }

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            if (Downed)
            {
                TickDowned();
                SpectateTeammate();
                if (hud != null)
                {
                    hud.Refresh(this, null, 0f);
                }

                return;
            }

            EmitSprintNoise();
            HandleVoice(keyboard);
            HandlePing(Mouse.current);
            ScanTarget();
            HandleRevive(keyboard);
            HandleInteract(keyboard, pad);
            HandleThrow(mouse, pad);
            HandleHotkeys(keyboard, mouse, pad);
            if (hud != null)
            {
                hud.Refresh(this, current, holdTimer);
            }
        }

        public Interactable PeekTarget()
        {
            ScanTarget();
            return current;
        }

        void ScanTarget()
        {
            current = null;
            if (viewCamera == null)
            {
                return;
            }

            var range = GameConfig.Current.player.interactRange;
            var origin = viewCamera.transform.position;
            var direction = viewCamera.transform.forward;
            var hits = Physics.RaycastAll(origin, direction, range);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            Interactable best = null;
            var bestDistance = range + 0.01f;
            for (var i = 0; i < hits.Length; i++)
            {
                var interact = hits[i].collider.GetComponentInParent<Interactable>();
                if (interact == null || hits[i].distance >= bestDistance)
                {
                    continue;
                }

                if (interact.CanInteract(this) || interact is StoveStation || interact is DoorInteractable || interact is LedgerInteractable)
                {
                    best = interact;
                    bestDistance = hits[i].distance;
                }
            }

            if (best == null)
            {
                return;
            }

            for (var i = 0; i < hits.Length; i++)
            {
                if (hits[i].distance >= bestDistance)
                {
                    break;
                }

                if (hits[i].collider.transform.IsChildOf(transform) || hits[i].collider.GetComponentInParent<Interactable>() == best)
                {
                    continue;
                }

                if (BlocksSight(hits[i].collider))
                {
                    return;
                }
            }

            current = best;
        }

        static bool BlocksSight(Collider collider)
        {
            if (collider == null)
            {
                return false;
            }

            var n = collider.gameObject.name;
            return n.StartsWith("Wall") || n.StartsWith("Door") || n.Contains("Ramp");
        }

        void HandleInteract(Keyboard keyboard, Gamepad pad)
        {
            var debugPressed = DebugInteractHeld && !debugInteractWasHeld;
            debugInteractWasHeld = DebugInteractHeld;
            var pressed = debugPressed || KeyBindings.Pressed(keyboard, "interact") || (pad != null && pad.buttonWest.wasPressedThisFrame);
            var held = DebugInteractHeld || KeyBindings.Held(keyboard, "interact") || (pad != null && pad.buttonWest.isPressed);
            if (!held)
            {
                holdSpent = false;
            }

            if (current == null)
            {
                holdTimer = 0f;
                return;
            }

            var needed = current.HoldSeconds;
            if (needed <= 0f)
            {
                if (pressed && current.CanInteract(this))
                {
                    Act(current);
                }

                holdTimer = 0f;
                return;
            }

            if (held && current.CanInteract(this))
            {
                if (holdSpent)
                {
                    holdTimer = needed;
                    return;
                }

                holdTimer += Time.deltaTime;
                if (holdTimer >= needed)
                {
                    Act(current);
                    holdSpent = true;
                    holdTimer = needed;
                }
            }
            else
            {
                holdTimer = 0f;
            }
        }

        void HandleThrow(Mouse mouse, Gamepad pad)
        {
            if (Inventory.Hand == null)
            {
                chargingThrow = false;
                throwCharge = 0f;
                return;
            }

            var cfg = GameConfig.Current.player;
            var held = (mouse != null && mouse.leftButton.isPressed) || (pad != null && pad.rightTrigger.isPressed);
            var released = (mouse != null && mouse.leftButton.wasReleasedThisFrame) || (pad != null && pad.rightTrigger.wasReleasedThisFrame);
            if (held)
            {
                chargingThrow = true;
                throwCharge = Mathf.Min(cfg.throwChargeSeconds, throwCharge + Time.deltaTime);
            }
            else if (chargingThrow && released)
            {
                var t = cfg.throwChargeSeconds <= 0f ? 1f : throwCharge / cfg.throwChargeSeconds;
                var speed = Mathf.Lerp(cfg.throwSpeedMin, cfg.throwSpeedMax, t);
                if (IsClient())
                {
                    CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("throw:" + speed.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                    chargingThrow = false;
                    throwCharge = 0f;
                    return;
                }

                Inventory.DropHand(viewCamera.transform.forward * speed);
                chargingThrow = false;
                throwCharge = 0f;
            }
        }

        void HandleHotkeys(Keyboard keyboard, Mouse mouse, Gamepad pad)
        {
            if (keyboard == null && pad == null)
            {
                return;
            }

            if (KeyBindings.Pressed(keyboard, "sign") && current is CheckoutAtDawn.Guests.GuestActor)
            {
                if (IsClient())
                {
                    CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("dnd:" + current.gameObject.name);
                }
                else
                {
                    var session = RunSession.Ensure();
                    if (session.DndSigns > 0)
                    {
                        session.DndSigns--;
                        ((CheckoutAtDawn.Guests.GuestActor)current).DndRemaining = GameConfig.Current.shop.dndSeconds;
                    }
                }
            }

            if (KeyBindings.Pressed(keyboard, "drop") || (pad != null && pad.buttonNorth.wasPressedThisFrame))
            {
                if (IsClient()) CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("drop");
                else Inventory.DropHand(Vector3.zero);
            }

            if (KeyBindings.Pressed(keyboard, "pocket1") || (pad != null && pad.leftShoulder.wasPressedThisFrame))
            {
                if (IsClient()) CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("pocket:0");
                else Inventory.SwapHandWithPocket(0);
            }

            if (KeyBindings.Pressed(keyboard, "pocket2") || (pad != null && pad.rightShoulder.wasPressedThisFrame))
            {
                if (IsClient()) CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("pocket:1");
                else Inventory.SwapHandWithPocket(1);
            }

            if (mouse != null)
            {
                var scroll = mouse.scroll.ReadValue().y;
                if (scroll > 0.1f)
                {
                    if (IsClient()) CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("cycle:1");
                    else Inventory.Cycle(1);
                }

                if (scroll < -0.1f)
                {
                    if (IsClient()) CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("cycle:-1");
                    else Inventory.Cycle(-1);
                }
            }

            if ((KeyBindings.Pressed(keyboard, "flashlight") || (pad != null && pad.dpad.up.wasPressedThisFrame)) && flashlight != null)
            {
                flashlight.enabled = !flashlight.enabled;
            }

            if (KeyBindings.Pressed(keyboard, "pocket3"))
            {
                if (IsClient()) CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("pocket:2");
                else Inventory.SwapHandWithPocket(2);
            }

            if (KeyBindings.Pressed(keyboard, "pocket4"))
            {
                if (IsClient()) CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("pocket:3");
                else Inventory.SwapHandWithPocket(3);
            }
        }

        static bool IsClient()
        {
            return RunSession.Instance != null && RunSession.Instance.Mode == SessionMode.Client;
        }

        public void ApplyNetworkDown(bool nowDown)
        {
            if (RemoteControlled)
            {
                RemoteDowned = nowDown;
                downed = nowDown;
                if (nowDown && downTimer <= 0f)
                {
                    downTimer = RespawnDelay();
                }

                return;
            }

            if (nowDown && !downed)
            {
                downed = true;
                RemoteDowned = true;
                downTimer = RespawnDelay();
                if (Motor != null)
                {
                    Motor.Locked = true;
                }
            }
            else if (!nowDown && downed)
            {
                var timedOut = downTimer <= 0f;
                Revive();
                if (timedOut)
                {
                    MoveToSpawn();
                }
            }
        }

        public void TickRemoteDown()
        {
            if (!RemoteControlled || !RemoteDowned)
            {
                return;
            }

            if (!downed)
            {
                downed = true;
                downTimer = RespawnDelay();
            }

            TickDowned();
        }

        public void SnapTo(Vector3 position)
        {
            if (body != null)
            {
                body.enabled = false;
            }

            transform.position = position;
            if (body != null)
            {
                body.enabled = true;
            }
        }

        static float RespawnDelay()
        {
            var night = NightDirector.Instance;
            return night != null
                ? KnockdownRules.RespawnSeconds(night.PlayerCount, GameConfig.Current.knockdown.soloRespawn, GameConfig.Current.knockdown.teamRespawn)
                : GameConfig.Current.knockdown.teamRespawn;
        }

        void Act(Interactable target)
        {
            var session = RunSession.Instance;
            var manager = CheckoutAtDawn.Net.GameNetwork.Manager;
            var remoteClient = session != null
                && session.Mode == SessionMode.Client
                && manager != null
                && manager.IsListening
                && manager.IsClient
                && !manager.IsServer;
            if (remoteClient)
            {
                CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct(target.gameObject.name);
                return;
            }

            target.Interact(this);
        }

        public void Stagger()
        {
            stagger = GameConfig.Current.player.throwStagger;
        }

        public void KnockDown()
        {
            var night = NightDirector.Instance;
            if (Downed || night == null || night.NightOver)
            {
                return;
            }

            downed = true;
            RemoteDowned = true;
            downTimer = RespawnDelay();
            if (Motor != null)
            {
                Motor.Locked = true;
            }

            night.NotifyKnockdown();
        }

        public void Revive()
        {
            if (!Downed)
            {
                return;
            }

            downed = false;
            RemoteDowned = false;
            downTimer = 0f;
            if (Motor != null)
            {
                Motor.Locked = false;
            }

            RestoreView();
        }

        void SpectateTeammate()
        {
            if (viewCamera == null)
            {
                return;
            }

            PlayerAvatar watch = null;
            for (var i = 0; i < All.Count; i++)
            {
                var other = All[i];
                if (other != null && other != this && !other.Downed)
                {
                    watch = other;
                    break;
                }
            }

            if (watch == null)
            {
                return;
            }

            var eye = watch.transform.position + Vector3.up * GameConfig.Current.player.eyeHeight;
            if (viewCamera.transform.parent != watch.transform)
            {
                viewCamera.transform.SetParent(watch.transform, true);
            }

            viewCamera.transform.position = eye;
            viewCamera.transform.rotation = Quaternion.LookRotation(watch.transform.forward, Vector3.up);
        }

        void TickDowned()
        {
            var night = NightDirector.Instance;
            if (night != null && night.NightOver)
            {
                return;
            }

            downTimer -= Time.deltaTime;
            if (downTimer > 0f)
            {
                return;
            }

            if (IsClient())
            {
                if (downTimer < 0f)
                {
                    downTimer = 0f;
                }

                return;
            }

            MoveToSpawn();
            downed = false;
            RemoteDowned = false;
            if (Motor != null)
            {
                Motor.Locked = false;
            }

            RestoreView();
            if (night != null)
            {
                night.ApplyKnockdownFine();
            }
        }

        void MoveToSpawn()
        {
            SnapTo(HotelLayout.SpawnPoint(GameConfig.Current.hotel.floorGap) + Vector3.up * 0.1f);
        }

        public void RestoreView()
        {
            if (Local != this || viewCamera == null)
            {
                return;
            }

            var pivot = Motor != null && Motor.cameraPivot != null ? Motor.cameraPivot : viewCamera.transform.parent;
            if (pivot == null)
            {
                return;
            }

            if (viewCamera.transform.parent != pivot)
            {
                viewCamera.transform.SetParent(pivot, false);
            }

            viewCamera.transform.localPosition = Vector3.zero;
            viewCamera.transform.localRotation = Quaternion.identity;
        }

        void LateUpdate()
        {
            if (Local != this || Downed || Motor == null || !Motor.LandedThisFrame)
            {
                return;
            }

            NoiseBus.Emit(transform.position, GameConfig.Current.noise.landing);
        }

        void EmitSprintNoise()
        {
            var cfg = GameConfig.Current;
            var now = Time.time;
            if (SprintingNow && NoiseRules.CanEmit(now, lastSprintNoise, cfg.noise.eventInterval))
            {
                NoiseBus.Emit(transform.position, RunModifiers.SprintNoise);
                lastSprintNoise = now;
            }
        }

        void HandleRevive(Keyboard keyboard)
        {
            var pad = Gamepad.current;
            if ((keyboard == null && pad == null) || viewCamera == null)
            {
                reviveHold = 0f;
                return;
            }

            PlayerAvatar target = null;
            RaycastHit hit;
            if (Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out hit, GameConfig.Current.player.interactRange))
            {
                target = hit.collider.GetComponentInParent<PlayerAvatar>();
            }

            var reviving = KeyBindings.Held(keyboard, "interact") || (pad != null && pad.buttonWest.isPressed);
            if (target == null || target == this || !target.Downed || !reviving)
            {
                reviveHold = 0f;
                return;
            }

            reviveHold += Time.deltaTime;
            if (reviveHold >= GameConfig.Current.run.reviveHold)
            {
                if (IsClient())
                {
                    ulong targetId;
                    if (CheckoutAtDawn.Net.RemoteCrew.TryGetId(target, out targetId))
                    {
                        CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct("revive:" + targetId);
                    }
                }
                else
                {
                    target.Revive();
                }

                reviveHold = 0f;
            }
        }

        void HandlePing(Mouse mouse)
        {
            if (pingLeft > 0f)
            {
                pingLeft -= Time.deltaTime;
                if (pingLeft <= 0f && pingMarker != null)
                {
                    Destroy(pingMarker);
                }
            }

            var pad = Gamepad.current;
            var pinged = (mouse != null && mouse.middleButton.wasPressedThisFrame) || (pad != null && pad.rightStickButton.wasPressedThisFrame);
            if (!pinged || viewCamera == null)
            {
                return;
            }

            RaycastHit hit;
            if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out hit, 30f))
            {
                return;
            }

            if (pingMarker != null)
            {
                Destroy(pingMarker);
            }

            pingMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pingMarker.name = "Ping";
            pingMarker.transform.position = hit.point + Vector3.up * 0.2f;
            pingMarker.transform.localScale = Vector3.one * 0.25f;
            pingMarker.GetComponent<Renderer>().material.color = new Color(0.5f, 0.88f, 0.82f);
            Object.Destroy(pingMarker.GetComponent<Collider>());
            pingLeft = GameConfig.Current.player.pingSeconds;
            var point = hit.point;
            var payload = "ping:" + point.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "|" + point.y.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "|" + point.z.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            if (IsClient())
            {
                CheckoutAtDawn.Net.NightAuthority.Instance?.RequestAct(payload);
            }
            else
            {
                CheckoutAtDawn.Net.NightAuthority.Instance?.BroadcastPing(point);
            }
        }

        public void ShowPing(Vector3 point)
        {
            if (pingMarker != null)
            {
                Destroy(pingMarker);
            }

            pingMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pingMarker.name = "Ping";
            pingMarker.transform.position = point + Vector3.up * 0.2f;
            pingMarker.transform.localScale = Vector3.one * 0.25f;
            pingMarker.GetComponent<Renderer>().material.color = new Color(0.5f, 0.88f, 0.82f);
            Object.Destroy(pingMarker.GetComponent<Collider>());
            pingLeft = GameConfig.Current.player.pingSeconds;
        }

        void HandleVoice(Keyboard keyboard)
        {
            var capture = VoiceCapture.Local;
            var pad = Gamepad.current;
            var pushToTalk = capture != null ? capture.PushToTalk : SaveStore.Load().pushToTalk;
            var held = KeyBindings.Held(keyboard, "pushToTalk") || (pad != null && pad.leftTrigger.isPressed);
            var gateOpen = VoiceRules.VoiceGateOpen(pushToTalk, held);
            var emote = VoiceRules.BandForEmote(
                KeyBindings.Held(keyboard, "whisper") || (pad != null && pad.dpad.left.isPressed),
                KeyBindings.Held(keyboard, "talk") || (pad != null && pad.dpad.down.isPressed),
                KeyBindings.Held(keyboard, "shout") || (pad != null && pad.dpad.right.isPressed));
            VoiceBand = VoiceRules.BandAfterGate(gateOpen, emote, capture != null && capture.MicReady, capture != null ? capture.Band : VoiceRules.Silence);

            var radius = NoiseRules.RadiusForVoice(VoiceBand, GameConfig.Current.noise.whisper, GameConfig.Current.noise.talk, GameConfig.Current.noise.shout);
            if (radius <= 0f)
            {
                return;
            }

            var now = Time.time;
            if (NoiseRules.CanEmit(now, lastVoiceNoise, GameConfig.Current.noise.eventInterval))
            {
                NoiseBus.Emit(transform.position, radius);
                lastVoiceNoise = now;
            }
        }
    }
}
