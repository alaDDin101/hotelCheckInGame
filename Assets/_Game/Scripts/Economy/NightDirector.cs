using System.Collections.Generic;
using System.IO;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Guests;
using CheckoutAtDawn.Items;
using CheckoutAtDawn.Player;
using CheckoutAtDawn.UI;
using UnityEngine;
using UnityEngine.AI;

namespace CheckoutAtDawn.Economy
{
    public sealed class NightDirector : MonoBehaviour
    {
        public static NightDirector Instance { get; private set; }

        public NightClock Clock { get; private set; }
        public Wallet Wallet { get; private set; }
        public int NightIndex = 1;
        public int PlayerCount = 1;
        public bool NightOver { get; private set; }
        public GuestActor DeskGuest { get; private set; }
        public int PendingRoom { get; private set; }
        public DawnResult LastDawn { get; private set; }
        public string ResultText { get; private set; }
        public int Knockdowns { get; private set; }
        public int TipsEarned { get; private set; }
        public int DamagesPaid { get; private set; }
        public int Rampages { get; private set; }
        public float HighestAnger { get; private set; }
        public float IntroRemaining { get; private set; }

        public void IntroRemainingSkip()
        {
            IntroRemaining = 0f;
        }
        public bool InLobby { get; private set; }

        readonly bool[] occupied = new bool[8];
        readonly List<GuestActor> guests = new List<GuestActor>();
        readonly List<GuestActor> deskQueue = new List<GuestActor>();
        string[] roster;
        int nextGuest;
        int rent;
        GrayboxHud hud;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            BootNight();
        }

        void BootNight()
        {
            if (Clock != null && Wallet != null)
            {
                return;
            }

            var session = RunSession.Ensure();
            NightIndex = session.NightIndex;
            PlayerCount = session.PlayerCount;
            var cfg = GameConfig.Current;
            Clock = new NightClock(cfg.night.seconds);
            Wallet = new Wallet(session.Wallet);
            var table = cfg.PlayersFor(PlayerCount);
            var guestCount = RunModifiers.GuestCount(table.guests[NightIndex - 1]);
            rent = table.rent[NightIndex - 1];
            session.NightStarted = false;
            CheckoutAtDawn.Net.NightAuthority.Instance?.ResetWorldState();
            InLobby = true;
            IntroRemaining = 0f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
#if UNITY_EDITOR
            if (GetComponent<NightAutopilot>() == null)
            {
                gameObject.AddComponent<NightAutopilot>();
            }
#endif
            var unlocked = cfg.UnlockedGuests(NightIndex);
            var ids = new string[unlocked.Length];
            for (var i = 0; i < unlocked.Length; i++)
            {
                ids[i] = unlocked[i].id;
            }

            roster = GuestDraw.Draw(ids, guestCount, RunSeedRules.RosterSeed(session.RunSeed, NightIndex));
            hud = FindAnyObjectByType<GrayboxHud>();
            PendingRoom = DeskRules.LowestFreeRoom(occupied, 101, 108);
            PrepareDesk();
            NoiseBus.Reset();
#if UNITY_EDITOR
            var probe = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-checkin.txt"));
            if (File.Exists(probe))
            {
                try { File.Delete(probe); } catch (IOException) { }
                if (GetComponent<CheckInProbe>() == null)
                {
                    gameObject.AddComponent<CheckInProbe>();
                }
            }

            var dawnProbe = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "cad-dawn.txt"));
            if (File.Exists(dawnProbe))
            {
                try { File.Delete(dawnProbe); } catch (IOException) { }
                if (FindAnyObjectByType<DawnProbe>() == null)
                {
                    var probeObject = new GameObject("DawnProbe");
                    DontDestroyOnLoad(probeObject);
                    probeObject.AddComponent<DawnProbe>();
                }
            }
#endif
            if (GetComponent<CheckoutAtDawn.Net.VoiceLink>() == null)
            {
                gameObject.AddComponent<CheckoutAtDawn.Net.VoiceLink>();
            }
        }

        void Update()
        {
            if (Clock == null || Wallet == null)
            {
                BootNight();
            }

            if (NightOver)
            {
                RefreshHud();
                return;
            }

            if (RunSession.Instance != null && RunSession.Instance.Mode == SessionMode.Client)
            {
                if (InLobby)
                {
                    HandleLobby(RunSession.Ensure(), false);
                }
                else if (IntroRemaining > 0f)
                {
                    IntroRemaining -= Time.deltaTime;
                }

                RefreshHud();
                return;
            }

            if (InLobby)
            {
                if (SmokeDrive.Take() == "start")
                {
                    BeginNight(RunSession.Ensure());
                    RefreshHud();
                    return;
                }

                HandleLobby(RunSession.Ensure(), true);
                RefreshHud();
                return;
            }

            if (IntroRemaining > 0f)
            {
                IntroRemaining -= Time.deltaTime;
                RefreshHud();
                return;
            }

            Clock.Tick(Time.deltaTime);
            TickAllDown();
            TrySpawnGuest();
            ChargeRampageDamage();
            TickEvent();
            if (Clock.Finished)
            {
                EndNight(false);
            }

            RefreshHud();
        }

        void LateUpdate()
        {
            NoiseBus.EndFrame();
        }

        public void NotifyGuestAtDesk(GuestActor guest)
        {
            if (guest == null)
            {
                return;
            }

            if (DeskGuest == guest)
            {
                return;
            }

            if (!deskQueue.Contains(guest))
            {
                deskQueue.Add(guest);
            }

            if (DeskGuest == null)
            {
                PromoteNextDeskGuest();
            }
        }

        public void NotifyGuestLeftDesk(GuestActor guest)
        {
            deskQueue.Remove(guest);
            if (DeskGuest == guest)
            {
                DeskGuest = null;
                PromoteNextDeskGuest();
            }
        }

        void PromoteNextDeskGuest()
        {
            while (deskQueue.Count > 0)
            {
                var next = deskQueue[0];
                deskQueue.RemoveAt(0);
                if (next == null)
                {
                    continue;
                }

                if (next.Phase != CheckoutAtDawn.Guests.GuestPhase.WaitingAtDesk
                    && next.Phase != CheckoutAtDawn.Guests.GuestPhase.WaitingForKey)
                {
                    continue;
                }

                DeskGuest = next;
                PendingRoom = DeskRules.LowestFreeRoom(occupied, 101, 108);
                return;
            }
        }

        public void CompleteLedger()
        {
            CompleteLedger(DeskGuest);
        }

        public void CompleteLedger(GuestActor guest)
        {
            if (guest == null || guest.Phase != CheckoutAtDawn.Guests.GuestPhase.WaitingAtDesk)
            {
                return;
            }

            PendingRoom = DeskRules.LowestFreeRoom(occupied, 101, 108);
            if (PendingRoom < 0)
            {
                return;
            }

            guest.AssignRoom(PendingRoom);
        }

        public void TryGiveKeyWithoutItem(GuestActor guest)
        {
            if (guest == null || guest.RoomNumber < 101)
            {
                return;
            }

            FinishCheckIn(guest);
        }

        public void TryGiveKey(GuestActor guest, PlayerAvatar player)
        {
            var hand = player.Inventory.Hand;
            if (hand == null || !DeskRules.KeyMatches(hand.itemId, guest.RoomNumber))
            {
                SubtitleBus.Show("Need key " + guest.RoomNumber);
                return;
            }

            player.Inventory.ConsumeHand();
            FinishCheckIn(guest);
        }

        void FinishCheckIn(GuestActor guest)
        {
            occupied[guest.RoomNumber - 101] = true;
            var tip = RunModifiers.DeskTip;
            Wallet.Add(tip);
            TipsEarned += tip;
            AudioDirector.Instance?.Play("coin");
            guest.SendToRoom(HotelLayout.GetArea("room" + guest.RoomNumber).Center(GameConfig.Current.hotel.floorGap));
            NotifyGuestLeftDesk(guest);
        }

        public void TryDeliver(GuestActor guest, PlayerAvatar player)
        {
            var hand = player.Inventory.Hand;
            if (hand == null || hand.itemId != guest.ActiveRequest)
            {
                return;
            }

            player.Inventory.ConsumeHand();
            AwardRequestTip(guest);
        }

        public void NotifyCurtainsClosed(int room)
        {
            for (var i = 0; i < guests.Count; i++)
            {
                var guest = guests[i];
                if (guest != null && guest.RoomNumber == room && guest.ActiveRequest == ItemIds.Curtains)
                {
                    AwardRequestTip(guest);
                    return;
                }
            }
        }

        public void NotifyRequestStarted(GuestActor guest)
        {
            if (guest == null || guest.ActiveRequest != ItemIds.Curtains)
            {
                return;
            }

            if (CurtainsClosedInRoom(guest.RoomNumber))
            {
                AwardRequestTip(guest);
            }
        }

        static bool CurtainsClosedInRoom(int room)
        {
            var curtains = Object.FindObjectsByType<CurtainInteractable>(FindObjectsInactive.Exclude);
            for (var i = 0; i < curtains.Length; i++)
            {
                var curtain = curtains[i];
                if (curtain != null && curtain.roomNumber == room && curtain.closed)
                {
                    return true;
                }
            }

            return false;
        }

        public void NotifyRequestExpired(GuestActor guest)
        {
        }

        public void NotifyRampageStarted(GuestActor guest)
        {
            Rampages++;
        }

        public void NoteAnger(float anger)
        {
            if (anger > HighestAnger)
            {
                HighestAnger = anger;
            }
        }

        public void NotifyKnockdown()
        {
            if (NightOver)
            {
                return;
            }

            Knockdowns++;
            if (KnockdownRules.EndsNight(PlayerCount, Knockdowns, GameConfig.Current.knockdown.soloLimit))
            {
                EndNight(true);
            }
        }

        readonly System.Collections.Generic.HashSet<ulong> remoteReady = new System.Collections.Generic.HashSet<ulong>();
        public string LobbyNote { get; private set; }
        bool micTest;

        public int ReadyCount
        {
            get
            {
                var session = RunSession.Instance;
                var count = session != null && session.LocalReady ? 1 : 0;
                return count + remoteReady.Count;
            }
        }

        public bool MicTest
        {
            get { return micTest; }
        }

        public void PilotStart()
        {
            if (InLobby)
            {
                BeginNight(RunSession.Ensure());
            }
        }

        void HandleLobby(RunSession session, bool host)
        {
            PlayerCount = Mathf.Clamp(session.PlayerCount, 1, 4);
            var authority = CheckoutAtDawn.Net.NightAuthority.Instance;
            if (host && authority != null && authority.HasPendingLobby)
            {
                if (authority.PendingLobbyReady) remoteReady.Add(authority.PendingLobbySender);
                else remoteReady.Remove(authority.PendingLobbySender);
                authority.HasPendingLobby = false;
            }

            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (keyboard == null && pad == null)
            {
                return;
            }

            var readyPressed = (keyboard != null && keyboard.rKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame);
            if (readyPressed)
            {
                session.LocalReady = !session.LocalReady;
                if (!host)
                {
                    authority?.RequestRun(session.LocalReady ? "lobby:1" : "lobby:0");
                }
            }

            var micPressed = (keyboard != null && keyboard.mKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            if (micPressed)
            {
                micTest = !micTest;
                if (micTest)
                {
                    CheckoutAtDawn.Player.VoiceCapture.EnsurePreview();
                }
            }

            var invitePressed = (keyboard != null && keyboard.iKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame);
            if (invitePressed)
            {
                LobbyNote = CheckoutAtDawn.Net.FakeSteam.OpenInvite() ? Loc.T("lobby.inviteSteam") : Loc.T("lobby.inviteOffline");
            }

            var leavePressed = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (leavePressed)
            {
                CheckoutAtDawn.Net.GameNetwork.LeaveSession = true;
                UnityEngine.SceneManagement.SceneManager.LoadScene("Menu");
                return;
            }

            var startPressed = (keyboard != null && keyboard.enterKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (host && startPressed && LobbyRules.CanStart(session.Mode == SessionMode.Solo, PlayerCount, ReadyCount))
            {
                BeginNight(session);
            }
        }

        void BeginNight(RunSession session)
        {
            PlayerCount = Mathf.Clamp(session.PlayerCount, 1, 4);
            var cfg = GameConfig.Current;
            var table = cfg.PlayersFor(PlayerCount);
            var guestCount = RunModifiers.GuestCount(table.guests[NightIndex - 1]);
            rent = table.rent[NightIndex - 1];
            var unlocked = cfg.UnlockedGuests(NightIndex);
            var ids = new string[unlocked.Length];
            for (var i = 0; i < unlocked.Length; i++)
            {
                ids[i] = unlocked[i].id;
            }

            roster = GuestDraw.Draw(ids, guestCount, RunSeedRules.RosterSeed(session.RunSeed, NightIndex));
            nextGuest = 0;
            deskQueue.Clear();
            DeskGuest = null;
            InLobby = false;
            session.NightStarted = true;
            session.LocalReady = false;
            remoteReady.Clear();
            IntroRemaining = cfg.run.introSeconds;
        }

        public void ApplyKnockdownFine()
        {
            if (NightOver || Wallet == null)
            {
                return;
            }

            Wallet.SpendAvailable(GameConfig.Current.money.knockdownFine);
        }

        void TickAllDown()
        {
            if (PlayerCount <= 1 || CheckoutAtDawn.Player.PlayerAvatar.All.Count == 0)
            {
                return;
            }

            for (var i = 0; i < CheckoutAtDawn.Player.PlayerAvatar.All.Count; i++)
            {
                var player = CheckoutAtDawn.Player.PlayerAvatar.All[i];
                if (player != null && !player.Downed)
                {
                    return;
                }
            }

            EndNight(true);
        }

        public void ApplyNetworkFlags(bool nightOver, string activeEvent, string resultText)
        {
            NightOver = nightOver;
            ActiveEvent = activeEvent;
            if (nightOver)
            {
                ResultText = resultText;
            }
        }

        public GuestActor FindGuest(string guestName)
        {
            for (var i = 0; i < guests.Count; i++)
            {
                if (guests[i] != null && guests[i].name == guestName)
                {
                    return guests[i];
                }
            }

            return null;
        }

        public GuestActor SpawnReplica(string typeId, string guestName)
        {
            SpawnGuest(typeId);
            var guest = guests[guests.Count - 1];
            if (guest != null)
            {
                guest.name = guestName;
                var agent = guest.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent != null)
                {
                    agent.enabled = false;
                }
            }

            return guest;
        }

        public void ApplyRemoteAct(CheckoutAtDawn.Player.PlayerAvatar player, string targetName)
        {
            if (player == null || string.IsNullOrEmpty(targetName))
            {
                return;
            }

            if (targetName.StartsWith("ping:"))
            {
                var bits = targetName.Substring(5).Split('|');
                float px;
                float py;
                float pz;
                if (bits.Length == 3
                    && CheckoutAtDawn.Core.Rules.NetRules.TryParseFloat(bits[0], out px)
                    && CheckoutAtDawn.Core.Rules.NetRules.TryParseFloat(bits[1], out py)
                    && CheckoutAtDawn.Core.Rules.NetRules.TryParseFloat(bits[2], out pz))
                {
                    var point = new Vector3(px, py, pz);
                    player.ShowPing(point);
                    CheckoutAtDawn.Net.NightAuthority.Instance?.BroadcastPing(point);
                }

                return;
            }

            if (targetName == "drop")
            {
                player.Inventory.DropHand(Vector3.zero);
                return;
            }

            if (targetName.StartsWith("throw:"))
            {
                float speed;
                if (CheckoutAtDawn.Core.Rules.NetRules.TryClampThrowSpeed(targetName.Substring(6), out speed))
                {
                    var forward = player.viewCamera != null ? player.viewCamera.transform.forward : player.transform.forward;
                    player.Inventory.DropHand(forward * speed);
                }

                return;
            }

            if (targetName.StartsWith("pocket:"))
            {
                int pocket;
                if (int.TryParse(targetName.Substring(7), out pocket))
                {
                    player.Inventory.SwapHandWithPocket(pocket);
                }

                return;
            }

            if (targetName.StartsWith("cycle:"))
            {
                int direction;
                if (int.TryParse(targetName.Substring(6), out direction))
                {
                    player.Inventory.Cycle(direction);
                }

                return;
            }

            if (targetName.StartsWith("dnd:"))
            {
                var guestObject = GameObject.Find(targetName.Substring(4));
                var guest = guestObject != null ? guestObject.GetComponent<CheckoutAtDawn.Guests.GuestActor>() : null;
                var session = RunSession.Ensure();
                if (guest != null && session.DndSigns > 0 && RemoteActInRange(player, guest.transform))
                {
                    session.DndSigns--;
                    guest.DndRemaining = GameConfig.Current.shop.dndSeconds;
                }

                return;
            }

            var target = GameObject.Find(targetName);
            if (target == null)
            {
                return;
            }

            var interactable = target.GetComponent<CheckoutAtDawn.Items.Interactable>();
            if (interactable == null)
            {
                interactable = target.GetComponentInParent<CheckoutAtDawn.Items.Interactable>();
            }

            if (interactable != null && interactable.CanInteract(player) && RemoteActInRange(player, interactable.transform))
            {
                interactable.Interact(player);
            }
        }

        public static bool RemoteActInRange(CheckoutAtDawn.Player.PlayerAvatar player, Transform target)
        {
            if (player == null || target == null)
            {
                return false;
            }

            var reach = GameConfig.Current.player.interactRange + 0.75f;
            return Vector3.Distance(player.transform.position, target.position) <= reach;
        }

        public int Rent
        {
            get { return rent; }
        }

        public int GuestCount
        {
            get { return roster != null ? roster.Length : guests.Count; }
        }

        public void ApplyNetworkView(bool inLobby, float intro, int nightIndex, int playerCount, string deskName, int pendingRoom)
        {
            InLobby = inLobby;
            IntroRemaining = intro;
            NightIndex = nightIndex;
            PlayerCount = playerCount;
            PendingRoom = pendingRoom;
            DeskGuest = string.IsNullOrEmpty(deskName) ? null : FindGuest(deskName);
        }

        public List<GuestActor> Guests
        {
            get { return guests; }
        }

        void ChargeRampageDamage()
        {
            for (var i = 0; i < guests.Count; i++)
            {
                var guest = guests[i];
                if (guest != null && guest.RampageChargePending)
                {
                    var paid = Wallet.SpendAvailable(RunModifiers.Damage);
                    DamagesPaid += paid;
                    AudioDirector.Instance?.Play("rampage");
                    SubtitleBus.Show(guest.TypeId + " rampage");
                    guest.ConsumeRampageCharge();
                }
            }
        }

        void AwardRequestTip(GuestActor guest)
        {
            var cfg = GameConfig.Current;
            var tip = RequestRules.TipFor(guest.RequestRemaining, guest.RequestMax, RunModifiers.RequestTip, RunModifiers.FastTip, cfg.requests.fastRemaining);
            tip = (int)(tip * RunModifiers.TipMult);
            Wallet.Add(tip);
            TipsEarned += tip;
            AudioDirector.Instance?.Play("coin");
            guest.CompleteRequest();
        }

        void TrySpawnGuest()
        {
            if (roster == null || nextGuest >= roster.Length)
            {
                return;
            }

            var arriveAt = ArrivalSchedule.ArrivalTime(nextGuest, roster.Length, GameConfig.Current.night.arrivalWindow);
            if (Clock.Elapsed < arriveAt)
            {
                return;
            }

            SpawnGuest(roster[nextGuest]);
            nextGuest++;
        }

        void SpawnGuest(string typeId)
        {
            var cfg = GameConfig.Current;
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Guest_" + typeId + "_" + nextGuest;
            var height = HeightFor(typeId);
            go.transform.position = new Vector3(16f, height * 0.5f, 0.8f);
            go.transform.localScale = ScaleFor(typeId, height);
            var renderer = go.GetComponent<Renderer>();
            if (Application.isPlaying && renderer != null)
            {
                renderer.material.color = ColorFor(typeId);
            }
            var agent = go.AddComponent<NavMeshAgent>();
            agent.speed = cfg.speeds.guest;
            agent.radius = 0.3f;
            agent.height = height;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(go.transform.position, out hit, 2f, NavMesh.AllAreas))
            {
                go.transform.position = hit.position;
                agent.Warp(hit.position);
            }

            CheckoutAtDawn.Guests.GuestLook.Dress(go, typeId);
            var actor = go.AddComponent<GuestActor>();
            actor.Setup(typeId, new Vector3(16f, 0.1f, 6.2f));
            guests.Add(actor);
            AudioDirector.Instance?.Play("bell");
            SubtitleBus.Show(typeId + " arrived at the desk");
        }

        void EndNight(bool early)
        {
            NightOver = true;
            ClearActiveEvent();
            if (early)
            {
                var earlySession = RunSession.Ensure();
                LastDawn = new DawnResult();
                LastDawn.Failed = true;
                LastDawn.RoomFees = 0;
                LastDawn.WalletBeforeRent = Wallet != null ? Wallet.Coins : earlySession.Wallet;
                LastDawn.Rent = rent;
                LastDawn.PaidRent = false;
                LastDawn.WonRun = false;
                LastDawn.WalletAfter = LastDawn.WalletBeforeRent;
                earlySession.Wallet = LastDawn.WalletAfter;
                earlySession.NightStarted = false;
                ResultText = Loc.T("dawn.failed");
                return;
            }

            var paidFees = 0;
            for (var i = 0; i < guests.Count; i++)
            {
                var guest = guests[i];
                if (guest != null && AngerRules.PaysRoomFee(guest.CheckedIn, guest.Anger))
                {
                    paidFees++;
                }
            }

            LastDawn = DawnResolver.Resolve(Wallet, paidFees, RunModifiers.RoomFee, rent, NightIndex, RunSession.Ensure().LastNight);
            var session = RunSession.Ensure();
            session.Wallet = LastDawn.WalletAfter;
            session.NightStarted = false;
            if (LastDawn.PaidRent && !DawnProbe.Running)
            {
                var earned = RunRules.StarsForNight(true, LastDawn.WonRun);
                session.Stars += earned;
                SaveStore.AddStars(earned);
            }

            AudioDirector.Instance?.Play("dawn");

            ResultText = LastDawn.PaidRent
                ? "Dawn: rent paid. Wallet " + LastDawn.WalletAfter
                : "Dawn: rent missed. Run lost.";
        }

        public string ActiveEvent { get; private set; }
        public float EventRemaining { get; private set; }
        bool eventFired;
        public int DndSigns;

        void TickEvent()
        {
            var cfg = GameConfig.Current;
            var eventSeed = RunSeedRules.EventSeed(RunSession.Ensure().RunSeed, NightIndex, PlayerCount);
            var eventAt = EventRules.TimeAt(eventSeed, cfg.night.eventAtMin, cfg.night.eventAtMax);
            if (EventRules.ShouldFire(NightIndex, Clock.Elapsed, eventAt, eventFired))
            {
                eventFired = true;
                ActiveEvent = EventRules.Choose(eventSeed);
                EventRemaining = ActiveEvent == EventRules.Blackout ? cfg.run.blackoutSeconds : cfg.run.phoneRing;
                AudioDirector.Instance?.Play(ActiveEvent == EventRules.Phone ? "phone" : "bell");
                SubtitleBus.Show(ActiveEvent == EventRules.Blackout ? Loc.T("event.blackoutSub") : Loc.T("event.phoneSub"));
                if (ActiveEvent == EventRules.Blackout)
                {
                    SetLamps(false);
                }
            }

            if (string.IsNullOrEmpty(ActiveEvent))
            {
                return;
            }

            EventRemaining -= Time.deltaTime;
            if (EventRemaining <= 0f)
            {
                if (ActiveEvent == EventRules.Blackout)
                {
                    SetLamps(true);
                }

                ActiveEvent = null;
            }
        }

        public void ResolveFuse()
        {
            if (ActiveEvent != EventRules.Blackout)
            {
                return;
            }

            SetLamps(true);
            ActiveEvent = null;
            EventRemaining = 0f;
        }

        public void AnswerPhone()
        {
            if (ActiveEvent != EventRules.Phone)
            {
                return;
            }

            Wallet.Add(GameConfig.Current.money.phone);
            ActiveEvent = null;
            EventRemaining = 0f;
        }

        void ClearActiveEvent()
        {
            if (ActiveEvent == EventRules.Blackout)
            {
                SetLamps(true);
            }

            ActiveEvent = null;
            EventRemaining = 0f;
        }

        static void SetLamps(bool on)
        {
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (var i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].gameObject.name == "Lamp")
                {
                    lights[i].enabled = on;
                }
            }
        }

        void PrepareDesk()
        {
            var desk = GameObject.Find("FrontDesk");
            if (desk != null && desk.GetComponent<LedgerInteractable>() == null)
            {
                desk.AddComponent<LedgerInteractable>();
            }

            var ledger = GameObject.Find("Ledger");
            if (ledger != null && ledger.GetComponent<LedgerInteractable>() == null)
            {
                ledger.AddComponent<LedgerInteractable>();
            }

            var sources = FindObjectsByType<ItemSource>(FindObjectsSortMode.None);
            for (var i = 0; i < sources.Length; i++)
            {
                var source = sources[i];
                if (source == null || source.itemId == null || !source.itemId.StartsWith("key"))
                {
                    continue;
                }

                int room;
                if (!int.TryParse(source.itemId.Substring(3), out room))
                {
                    continue;
                }

                source.transform.position = new Vector3(13.2f + (room - 101) * 0.35f, 1.05f, 6.35f);
            }
        }

        void RefreshHud()
        {
            if (hud == null)
            {
                hud = FindAnyObjectByType<GrayboxHud>();
            }

            if (hud != null)
            {
                hud.RefreshNight(this);
            }
        }

        static float HeightFor(string typeId)
        {
            if (typeId == "vampire") return 2.0f;
            if (typeId == "werewolf") return 1.9f;
            if (typeId == "ghost") return 1.6f;
            return 1.8f;
        }

        static Vector3 ScaleFor(string typeId, float height)
        {
            if (typeId == "vampire") return new Vector3(0.7f, height * 0.5f, 0.7f);
            if (typeId == "werewolf") return new Vector3(1.15f, height * 0.5f, 0.85f);
            if (typeId == "ghost") return new Vector3(0.9f, height * 0.5f, 0.7f);
            return new Vector3(1.05f, height * 0.5f, 0.9f);
        }

        static Color ColorFor(string typeId)
        {
            if (typeId == "vampire") return new Color(0.35f, 0.08f, 0.12f);
            if (typeId == "werewolf") return new Color(0.45f, 0.32f, 0.22f);
            if (typeId == "ghost") return new Color(0.55f, 0.85f, 0.8f);
            return new Color(0.82f, 0.78f, 0.62f);
        }
    }
}
