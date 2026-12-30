using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Items;
using CheckoutAtDawn.Player;
using UnityEngine;
using UnityEngine.AI;

namespace CheckoutAtDawn.Guests
{
    public enum GuestPhase
    {
        WalkingToDesk,
        WaitingAtDesk,
        WaitingForKey,
        WalkingToRoom,
        InRoom,
        Rampaging,
        Returning,
        Leaving
    }

    public sealed class GuestActor : Interactable
    {
        public string TypeId;
        public int RoomNumber;
        public GuestPhase Phase;
        public string ActiveRequest;
        public float RequestRemaining;
        public float RequestMax;
        public bool CheckedIn;
        public float DeskWait;
        public float DndRemaining;
        public AngerState Anger = new AngerState();

        NavMeshAgent agent;
        float requestCooldown;
        float roomTimer;
        int requestsCompleted;
        int lastNoiseId;
        float ghostImmunity;
        bool paceFlip;
        float paceTimer;
        Transform angerRing;
        TextMesh angerLabel;
        Vector3 roomPoint;
        bool rampageChargePending;

        public bool RampageChargePending
        {
            get { return rampageChargePending; }
        }

        public override string Prompt
        {
            get
            {
                if (Phase == GuestPhase.Rampaging)
                {
                    return TypeId + " rampage";
                }

                if (Phase == GuestPhase.WaitingAtDesk)
                {
                    var room = NightDirector.Instance != null ? NightDirector.Instance.PendingRoom : RoomNumber;
                    return Loc.T("prompt.checkin") + " " + TypeId + " " + Loc.T("prompt.toRoom") + " " + room;
                }

                if (Phase == GuestPhase.WaitingForKey)
                {
                    return "E: Give key " + RoomNumber;
                }

                if (!string.IsNullOrEmpty(ActiveRequest) && ActiveRequest != ItemIds.Curtains)
                {
                    return "E: Deliver " + WorldItem.DisplayName(ActiveRequest);
                }

                if (ActiveRequest == ItemIds.Curtains)
                {
                    return "Close the curtains in room " + RoomNumber;
                }

                return TypeId;
            }
        }

        public override float HoldSeconds
        {
            get { return Phase == GuestPhase.WaitingAtDesk ? GameConfig.Current.desk.checkInHold : 0f; }
        }

        public void Setup(string typeId, Vector3 deskPoint)
        {
            TypeId = typeId;
            Phase = GuestPhase.WalkingToDesk;
            agent = GetComponent<NavMeshAgent>();
            var cfg = GameConfig.Current;
            agent.speed = cfg.speeds.guest;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;
            BuildAngerMark();
            MoveTo(deskPoint);
        }

        public void ApplyReplica(Vector3 position, int anger, string request, float remaining, int room, int phase, bool checkedIn)
        {
            transform.position = position;
            if (Anger != null)
            {
                Anger.Anger = anger;
            }

            ActiveRequest = request;
            RequestRemaining = remaining;
            RoomNumber = room;
            Phase = (GuestPhase)phase;
            CheckedIn = checkedIn;
            RefreshAngerMark();
        }

        void Update()
        {
            var night = NightDirector.Instance;
            if (night == null || night.NightOver)
            {
                return;
            }

            CheckoutAtDawn.Art.HotelArt.Idle(transform, TypeId);
            if (CheckoutAtDawn.Net.NightAuthority.ClientReplica)
            {
                RefreshAngerMark();
                return;
            }

            TickAnger(night);
            RefreshAngerMark();

            if (Phase == GuestPhase.Rampaging)
            {
                ChaseNearest();
                TryKnockDown();
                return;
            }

            if (Phase == GuestPhase.Returning)
            {
                if (Arrived())
                {
                    Phase = CheckedIn ? GuestPhase.InRoom : GuestPhase.WalkingToDesk;
                    if (!CheckedIn)
                    {
                        MoveTo(new Vector3(16f, 0.1f, 6.2f));
                    }
                }

                return;
            }

            if (Phase == GuestPhase.WalkingToDesk && (Arrived() || NearDesk()))
            {
                Phase = GuestPhase.WaitingAtDesk;
                night.NotifyGuestAtDesk(this);
            }
            else if (Phase == GuestPhase.WaitingAtDesk || Phase == GuestPhase.WaitingForKey)
            {
                DeskWait += Time.deltaTime;
                if (DeskRules.TimedOut(DeskWait, RunModifiers.DeskPatience))
                {
                    LeaveWithoutCheckIn();
                }
            }
            else if (Phase == GuestPhase.WalkingToRoom)
            {
                TryOpenAssignedDoor();
                if (Arrived())
                {
                    Phase = GuestPhase.InRoom;
                    roomTimer = 0f;
                    requestCooldown = GameConfig.Current.requests.firstDelay;
                    paceTimer = 0f;
                }
            }
            else if (Phase == GuestPhase.InRoom)
            {
                TickRequests(night);
                TickRoomMotion();
            }
            else if (Phase == GuestPhase.Leaving && Arrived())
            {
                Destroy(gameObject);
            }

            TickGhostTouch();
        }

        public override bool CanInteract(PlayerAvatar player)
        {
            if (player == null || player.Downed || Phase == GuestPhase.Rampaging)
            {
                return false;
            }

            if (Phase == GuestPhase.WaitingAtDesk || Phase == GuestPhase.WaitingForKey)
            {
                return true;
            }

            return Phase == GuestPhase.InRoom && !string.IsNullOrEmpty(ActiveRequest) && ActiveRequest != ItemIds.Curtains;
        }

        public override void Interact(PlayerAvatar player)
        {
            var night = NightDirector.Instance;
            if (night == null)
            {
                return;
            }

            if (Phase == GuestPhase.WaitingAtDesk)
            {
                night.CompleteLedger(this);
                return;
            }

            if (Phase == GuestPhase.WaitingForKey)
            {
                if (RunModifiers.MasterKey)
                {
                    night.TryGiveKeyWithoutItem(this);
                    return;
                }

                night.TryGiveKey(this, player);
                return;
            }

            if (Phase == GuestPhase.InRoom)
            {
                night.TryDeliver(this, player);
            }
        }

        public void AssignRoom(int room)
        {
            RoomNumber = room;
            Phase = GuestPhase.WaitingForKey;
        }

        public void SendToRoom(Vector3 point)
        {
            CheckedIn = true;
            roomPoint = point;
            Phase = GuestPhase.WalkingToRoom;
            MoveTo(point);
        }

        public void CompleteRequest()
        {
            var cfg = GameConfig.Current;
            AngerRules.Add(Anger, cfg.anger.onDone, cfg.anger.max);
            ActiveRequest = null;
            RequestRemaining = 0f;
            requestsCompleted++;
            var players = NightDirector.Instance != null ? NightDirector.Instance.PlayerCount : 1;
            requestCooldown = cfg.PlayersFor(players).cooldown;
        }

        public void LeaveWithoutCheckIn()
        {
            Phase = GuestPhase.Leaving;
            if (NightDirector.Instance != null)
            {
                NightDirector.Instance.NotifyGuestLeftDesk(this);
            }

            MoveTo(new Vector3(16f, 0.1f, 0.6f));
        }

        public void ConsumeRampageCharge()
        {
            rampageChargePending = false;
            Anger.DamageCharged = true;
        }

        public void Calm()
        {
            AngerRules.CalmWithTea(Anger);
            if (Phase == GuestPhase.Rampaging)
            {
                BeginReturn();
            }
        }

        void TickAnger(NightDirector night)
        {
            var cfg = GameConfig.Current;
            if (Anger.Rampaging)
            {
                if (AngerRules.TickRampage(Anger, Time.deltaTime, cfg.anger.after))
                {
                    BeginReturn();
                }

                return;
            }

            TickGuestRule(cfg);
            TickMummyNoise(cfg);
            AngerRules.TickDecay(Anger, Time.deltaTime, RunModifiers.AngerDecay, cfg.anger.decayDelay);
            night.NoteAnger(Anger.Anger);
            if (AngerRules.ShouldRampage(Anger, cfg.anger.max))
            {
                AngerRules.BeginRampage(Anger, RunModifiers.RampageSeconds, cfg.anger.max);
                Anger.DamageCharged = false;
                rampageChargePending = true;
                Phase = GuestPhase.Rampaging;
                if (agent != null)
                {
                    agent.speed = cfg.speeds.rampage;
                }

                night.NotifyGuestLeftDesk(this);
                night.NotifyRampageStarted(this);
            }
        }

        void TickGuestRule(GameConfig cfg)
        {
            var type = cfg.Guest(TypeId);
            for (var i = 0; i < PlayerAvatar.All.Count; i++)
            {
                var player = PlayerAvatar.All[i];
                if (player == null || player.Downed)
                {
                    continue;
                }

                if (TypeId == "vampire")
                {
                    var cam = player.ViewCamera;
                    var flash = player.flashlight;
                    if (cam == null)
                    {
                        continue;
                    }

                    var origin = cam.transform.position;
                    var target = transform.position + Vector3.up * 0.6f;
                    var lit = flash != null && flash.enabled;
                    var blocked = NoiseBus.Occluded(origin, target, player.transform, transform);
                    if (GuestRules.FlashlightHits(
                        origin.x, origin.y, origin.z,
                        cam.transform.forward.x, cam.transform.forward.y, cam.transform.forward.z,
                        target.x, target.y, target.z,
                        type.range, type.cone, lit, !blocked))
                    {
                        AngerRules.Add(Anger, GuestRules.AngerOverTime(type.perSecond, Time.deltaTime) * RunModifiers.AngerMult, cfg.anger.max);
                    }
                }
                else if (TypeId == "werewolf")
                {
                    var distance = Vector3.Distance(Flat(player.transform.position), Flat(transform.position));
                    var blocked = NoiseBus.Occluded(transform.position + Vector3.up, player.transform.position + Vector3.up, transform, player.transform);
                    if (GuestRules.WerewolfSeesSprint(distance, type.range, player.SprintingNow, !blocked))
                    {
                        AngerRules.Add(Anger, GuestRules.AngerOverTime(type.perSecond, Time.deltaTime) * RunModifiers.AngerMult, cfg.anger.max);
                    }
                }
            }

            if (ghostImmunity > 0f)
            {
                ghostImmunity -= Time.deltaTime;
            }
        }

        void TickMummyNoise(GameConfig cfg)
        {
            if (TypeId != "mummy")
            {
                return;
            }

            var type = cfg.Guest(TypeId);
            var events = NoiseBus.Events;
            for (var i = 0; i < events.Count; i++)
            {
                var noise = events[i];
                if (noise.Id <= lastNoiseId)
                {
                    continue;
                }

                lastNoiseId = noise.Id;
                var listener = transform.position + Vector3.up * 0.8f;
                var source = noise.Position + Vector3.up * 0.4f;
                var blocked = NoiseBus.Occluded(source, listener, transform, null);
                var distance = Vector3.Distance(source, listener);
                if (NoiseRules.Reaches(
                    distance,
                    noise.Position.y,
                    transform.position.y,
                    cfg.hotel.floorGap,
                    noise.Radius,
                    blocked,
                    cfg.noise.doorFactor,
                    RunModifiers.PaddedDoors))
                {
                    AngerRules.Add(Anger, type.perNoise * RunModifiers.AngerMult, cfg.anger.max);
                }
            }
        }

        void TickGhostTouch()
        {
            if (TypeId != "ghost" || Anger.Rampaging)
            {
                return;
            }

            var cfg = GameConfig.Current;
            var reach = cfg.player.capsuleRadius + 0.45f;
            for (var i = 0; i < PlayerAvatar.All.Count; i++)
            {
                var player = PlayerAvatar.All[i];
                if (player == null || player.Downed)
                {
                    continue;
                }

                if (Vector3.Distance(player.transform.position, transform.position) <= reach)
                {
                    ApplyGhostTouch();
                    return;
                }
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            var item = collision.collider.GetComponentInParent<WorldItem>();
            if (item == null || item.held)
            {
                return;
            }

            if (item.itemId == ItemIds.ChamomileTea)
            {
                Calm();
                Destroy(item.gameObject);
                return;
            }

            if (TypeId == "ghost")
            {
                ApplyGhostTouch();
            }
        }

        void ApplyGhostTouch()
        {
            var cfg = GameConfig.Current;
            var type = cfg.Guest("ghost");
            var gain = GuestRules.GhostTouchAnger(type.perTouch, ghostImmunity);
            if (gain <= 0f)
            {
                return;
            }

            AngerRules.Add(Anger, gain * RunModifiers.AngerMult, cfg.anger.max);
            ghostImmunity = type.immunity;
        }

        void ChaseNearest()
        {
            PlayerAvatar nearest = null;
            var best = float.MaxValue;
            for (var i = 0; i < PlayerAvatar.All.Count; i++)
            {
                var player = PlayerAvatar.All[i];
                if (player == null || player.Downed)
                {
                    continue;
                }

                var distance = Vector3.Distance(player.transform.position, transform.position);
                if (distance < best)
                {
                    best = distance;
                    nearest = player;
                }
            }

            if (nearest != null)
            {
                MoveTo(nearest.transform.position);
            }
        }

        void TryKnockDown()
        {
            var reach = GameConfig.Current.player.capsuleRadius + 0.55f;
            for (var i = 0; i < PlayerAvatar.All.Count; i++)
            {
                var player = PlayerAvatar.All[i];
                if (player == null || player.Downed)
                {
                    continue;
                }

                if (Vector3.Distance(Flat(player.transform.position), Flat(transform.position)) <= reach)
                {
                    player.KnockDown();
                }
            }
        }

        void BeginReturn()
        {
            Phase = GuestPhase.Returning;
            if (agent != null)
            {
                agent.speed = GameConfig.Current.speeds.guest;
            }

            if (CheckedIn)
            {
                MoveTo(roomPoint);
            }
            else
            {
                MoveTo(new Vector3(16f, 0.1f, 6.2f));
            }
        }

        void TickRequests(NightDirector night)
        {
            var cfg = GameConfig.Current;
            roomTimer += Time.deltaTime;
            if (!string.IsNullOrEmpty(ActiveRequest))
            {
                RequestRemaining -= Time.deltaTime;
                if (RequestRules.Expired(RequestRemaining))
                {
                    ActiveRequest = null;
                    var players = night.PlayerCount;
                    requestCooldown = cfg.PlayersFor(players).cooldown;
                    AngerRules.Add(Anger, cfg.anger.onExpired * RunModifiers.AngerMult, cfg.anger.max);
                    night.NotifyRequestExpired(this);
                }

                return;
            }

            if (DndRemaining > 0f)
            {
                DndRemaining -= Time.deltaTime;
                return;
            }

            if (!RequestRules.CanStartRequest(night.Clock.Elapsed, cfg.night.lastRequestAt, false))
            {
                return;
            }

            requestCooldown -= Time.deltaTime;
            if (requestCooldown > 0f)
            {
                return;
            }

            var type = cfg.Guest(TypeId);
            if (type.requests == null || type.requests.Length == 0)
            {
                return;
            }

            ActiveRequest = type.requests[requestsCompleted % type.requests.Length];
            RequestMax = RequestRules.PatienceForNight(cfg.requests.patience, night.NightIndex) + RunModifiers.PatienceAdd;
            RequestRemaining = RequestMax;
            night.NotifyRequestStarted(this);
            if (string.IsNullOrEmpty(ActiveRequest))
            {
                return;
            }

            CheckoutAtDawn.UI.AudioDirector.Instance?.Play("request");
            CheckoutAtDawn.UI.AudioDirector.Instance?.Play(TypeId);
            CheckoutAtDawn.UI.SubtitleBus.Show(TypeId + " " + CheckoutAtDawn.Core.Loc.T("guest.asks") + " " + CheckoutAtDawn.Core.Loc.ItemFor(ActiveRequest));
        }

        void TickRoomMotion()
        {
            var cfg = GameConfig.Current;
            if (TypeId != "werewolf" && TypeId != "ghost")
            {
                return;
            }

            paceTimer -= Time.deltaTime;
            if (paceTimer > 0f && !Arrived())
            {
                return;
            }

            var area = HotelLayout.GetArea("room" + RoomNumber);
            paceFlip = !paceFlip;
            var x = paceFlip ? area.MinX + 2f : area.MaxX - 2f;
            var z = paceFlip ? area.MinZ + 2f : area.MaxZ - 2f;
            var y = area.Floor * cfg.hotel.floorGap + 0.1f;
            if (agent != null)
            {
                agent.speed = TypeId == "ghost" ? cfg.speeds.ghost : cfg.speeds.werewolfPace;
            }

            MoveTo(new Vector3(x, y, z));
            paceTimer = 4f;
        }

        void TryOpenAssignedDoor()
        {
            var door = GameObject.Find("Door" + RoomNumber);
            if (door == null)
            {
                return;
            }

            if (Vector3.Distance(transform.position, door.transform.position) > 2.4f)
            {
                return;
            }

            var interact = door.GetComponent<DoorInteractable>();
            if (interact != null && !interact.open)
            {
                interact.Interact(null);
            }
        }

        void MoveTo(Vector3 point)
        {
            if (agent != null && agent.isOnNavMesh)
            {
                agent.SetDestination(point);
            }
        }

        bool Arrived()
        {
            if (agent == null || !agent.isOnNavMesh)
            {
                return false;
            }

            return !agent.pathPending && agent.remainingDistance <= 0.45f;
        }

        bool NearDesk()
        {
            var desk = new Vector3(16f, transform.position.y, 6.2f);
            var delta = transform.position - desk;
            delta.y = 0f;
            return delta.sqrMagnitude <= 1.1f * 1.1f;
        }

        void BuildAngerMark()
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "AngerRing";
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            ring.transform.localScale = new Vector3(0.55f, 0.03f, 0.55f);
            var col = ring.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(col);
                }
                else
                {
                    DestroyImmediate(col);
                }
            }

            angerRing = ring.transform;
            var labelGo = new GameObject("AngerLabel");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            angerLabel = labelGo.AddComponent<TextMesh>();
            angerLabel.anchor = TextAnchor.MiddleCenter;
            angerLabel.alignment = TextAlignment.Center;
            angerLabel.characterSize = 0.08f;
            angerLabel.fontSize = 48;
            angerLabel.color = Color.white;
        }

        void RefreshAngerMark()
        {
            if (angerRing == null)
            {
                return;
            }

            var max = GameConfig.Current.anger.max;
            var t = max <= 0f ? 0f : Mathf.Clamp01(Anger.Anger / max);
            var save = CheckoutAtDawn.Core.SaveStore.Load();
            var color = Color.Lerp(new Color(0.5f, 0.88f, 0.82f), new Color(1f, 0.3f, 0.3f), t);
            if (save.colorblind)
            {
                color = t < 0.34f ? new Color(0.2f, 0.55f, 0.95f) : t < 0.67f ? new Color(0.95f, 0.8f, 0.15f) : new Color(0.95f, 0.35f, 0.1f);
                angerRing.localRotation = t < 0.34f ? Quaternion.identity : t < 0.67f ? Quaternion.Euler(0f, 45f, 0f) : Quaternion.Euler(0f, 0f, 90f);
            }
            var renderer = angerRing.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = color;
            }

            var tall = save.colorblind && t >= 0.67f ? 0.12f : 0.03f;
            angerRing.localScale = new Vector3(0.35f + t * 0.45f, tall, 0.35f + t * 0.45f);
            if (angerLabel != null)
            {
                angerLabel.text = Anger.Rampaging ? "RAMPAGE" : Mathf.RoundToInt(Anger.Anger).ToString();
                if (Camera.main != null)
                {
                    angerLabel.transform.rotation = Quaternion.LookRotation(angerLabel.transform.position - Camera.main.transform.position);
                }
            }
        }

        static Vector3 Flat(Vector3 point)
        {
            point.y = 0f;
            return point;
        }
    }
}
