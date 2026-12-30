using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Guests;
using CheckoutAtDawn.Items;
using CheckoutAtDawn.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CheckoutAtDawn.Net
{
    public sealed class NightAuthority : MonoBehaviour
    {
        public static NightAuthority Instance { get; private set; }
        public static bool ClientReplica
        {
            get
            {
                return RunSession.Instance != null && RunSession.Instance.Mode == SessionMode.Client;
            }
        }

        public string RunPhase { get; private set; }
        public string CardOffer { get; private set; }
        public string Votes { get; private set; }
        public float PhaseTimer { get; private set; }
        public bool HasPendingLobby;
        public ulong PendingLobbySender;
        public bool PendingLobbyReady;
        public bool PendingContinue;
        public bool PendingAgain;
        public bool PendingMenu;

        float sendTimer;
        bool handlersReady;
        readonly Dictionary<ulong, float> lastAct = new Dictionary<ulong, float>();
        readonly HashSet<string> goneItems = new HashSet<string>();
        readonly PendingRunQueue pending = new PendingRunQueue();

        public int PendingVoteCount
        {
            get { return pending.VoteCount; }
        }

        public int PendingBuyCount
        {
            get { return pending.BuyCount; }
        }

        public int PendingReadyCount
        {
            get { return pending.ReadyCount; }
        }

        void Awake()
        {
            Instance = this;
            RunPhase = "night";
            CardOffer = string.Empty;
            Votes = "0,0,0";
            ResetWorldState();
        }

        void OnDestroy()
        {
            var manager = GameNetwork.Manager;
            if (handlersReady && manager != null && manager.CustomMessagingManager != null)
            {
                manager.CustomMessagingManager.UnregisterNamedMessageHandler("cad-snap");
                manager.CustomMessagingManager.UnregisterNamedMessageHandler("cad-state");
                manager.CustomMessagingManager.UnregisterNamedMessageHandler("cad-act");
                manager.CustomMessagingManager.UnregisterNamedMessageHandler("cad-run");
                manager.CustomMessagingManager.UnregisterNamedMessageHandler("cad-scene");
                manager.CustomMessagingManager.UnregisterNamedMessageHandler("cad-ping");
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            GameNetwork.Tick();
            var manager = GameNetwork.Manager;
            if (manager == null || !manager.IsListening)
            {
                return;
            }

            EnsureHandlers(manager);
            var session = RunSession.Instance;
            var night = NightDirector.Instance;
            if (session == null || night == null)
            {
                return;
            }

            if (manager.IsServer)
            {
                if (manager.ConnectedClientsIds.Count > 0)
                {
                    session.PlayerCount = Mathf.Clamp(manager.ConnectedClientsIds.Count, 1, 4);
                }

                RemoteCrew.TickAll();
                sendTimer -= Time.deltaTime;
                if (sendTimer <= 0f)
                {
                    sendTimer = 1f / 15f;
                    Broadcast(manager, BuildSnapshot(night, session));
                }
            }
            else if (PlayerAvatar.Local != null)
            {
                SendLocalState(manager, PlayerAvatar.Local);
            }
        }

        void EnsureHandlers(NetworkManager manager)
        {
            if (handlersReady || manager.CustomMessagingManager == null)
            {
                return;
            }

            manager.CustomMessagingManager.RegisterNamedMessageHandler("cad-snap", OnSnapshot);
            manager.CustomMessagingManager.RegisterNamedMessageHandler("cad-state", OnClientState);
            manager.CustomMessagingManager.RegisterNamedMessageHandler("cad-act", OnClientAct);
            manager.CustomMessagingManager.RegisterNamedMessageHandler("cad-run", OnRunCommand);
            manager.CustomMessagingManager.RegisterNamedMessageHandler("cad-scene", OnScene);
            manager.CustomMessagingManager.RegisterNamedMessageHandler("cad-ping", OnPing);
            handlersReady = true;
        }

        public void ResetWorldState()
        {
            goneItems.Clear();
            lastAct.Clear();
        }

        public bool ItemIsGone(string itemName)
        {
            return !string.IsNullOrEmpty(itemName) && goneItems.Contains(itemName);
        }

        public void MarkItemGone(string itemName)
        {
            if (!string.IsNullOrEmpty(itemName))
            {
                goneItems.Add(itemName);
            }
        }

        public void PublishRun(string phase, string offer, string votes, float timer)
        {
            var next = phase ?? "night";
            if (RunPhase != next)
            {
                pending.DropForPhase(next);
            }

            RunPhase = next;
            CardOffer = offer ?? string.Empty;
            Votes = votes ?? "0,0,0";
            PhaseTimer = timer;
        }

        public bool ApplyRunCommand(ulong sender, string command)
        {
            return pending.Accept(sender, command, CurrentRunPhase());
        }

        public bool TryDequeueVote(out int vote)
        {
            return pending.TryDequeueVote(out vote);
        }

        public bool TryDequeueBuy(out string item)
        {
            return pending.TryDequeueBuy(out item);
        }

        public bool ConsumeReady()
        {
            return pending.ConsumeReady();
        }

        public void DropStalePending(string phase)
        {
            pending.DropForPhase(phase);
        }

        string CurrentRunPhase()
        {
            var flow = RunFlow.Instance;
            return flow != null && !string.IsNullOrEmpty(flow.Phase) ? flow.Phase : RunPhase;
        }

        public void RequestAct(string targetName)
        {
            SendRunOrAct("cad-act", targetName);
        }

        public void RequestRun(string command)
        {
            SendRunOrAct("cad-run", command);
        }

        public void BroadcastPing(Vector3 point)
        {
            var manager = GameNetwork.Manager;
            if (manager == null || !manager.IsServer || manager.CustomMessagingManager == null)
            {
                return;
            }

            var payload = point.x.ToString("0.00", CultureInfo.InvariantCulture) + "|" + point.y.ToString("0.00", CultureInfo.InvariantCulture) + "|" + point.z.ToString("0.00", CultureInfo.InvariantCulture);
            using (var writer = MakeWriter(payload))
            {
                writer.WriteValueSafe(payload);
                manager.CustomMessagingManager.SendNamedMessageToAll("cad-ping", writer);
            }
        }

        void OnPing(ulong sender, FastBufferReader reader)
        {
            if (!NetRules.ServerMessageAllowed(sender, NetworkManager.ServerClientId))
            {
                return;
            }

            string payload;
            reader.ReadValueSafe(out payload);
            if (string.IsNullOrEmpty(payload) || PlayerAvatar.Local == null)
            {
                return;
            }

            var bits = payload.Split('|');
            float x;
            float y;
            float z;
            if (bits.Length < 3 || !NetRules.TryParseFloat(bits[0], out x) || !NetRules.TryParseFloat(bits[1], out y) || !NetRules.TryParseFloat(bits[2], out z))
            {
                return;
            }

            PlayerAvatar.Local.ShowPing(new Vector3(x, y, z));
        }

        public void BroadcastScene(string sceneName)
        {
            var manager = GameNetwork.Manager;
            if (manager == null || !manager.IsServer || manager.CustomMessagingManager == null)
            {
                return;
            }

            using (var writer = MakeWriter(sceneName ?? "Hotel"))
            {
                writer.WriteValueSafe(sceneName ?? "Hotel");
                manager.CustomMessagingManager.SendNamedMessageToAll("cad-scene", writer);
            }
        }

        void SendRunOrAct(string message, string payload)
        {
            var manager = GameNetwork.Manager;
            if (manager == null || !manager.IsClient || manager.IsServer)
            {
                return;
            }

            using (var writer = MakeWriter(payload ?? string.Empty))
            {
                writer.WriteValueSafe(payload ?? string.Empty);
                manager.CustomMessagingManager.SendNamedMessage(message, NetworkManager.ServerClientId, writer);
            }
        }

        string BuildSnapshot(NightDirector night, RunSession session)
        {
            var builder = new StringBuilder();
            builder.Append(night.Clock != null ? night.Clock.Elapsed.ToString("0.00", CultureInfo.InvariantCulture) : "0");
            builder.Append('|').Append(night.Wallet != null ? night.Wallet.Coins : 0);
            builder.Append('|').Append(night.NightOver ? 1 : 0);
            builder.Append('|').Append(session.NightStarted ? 1 : 0);
            builder.Append('|').Append(night.ActiveEvent ?? string.Empty);
            builder.Append('|').Append((night.ResultText ?? string.Empty).Replace("|", "/"));
            builder.Append('|').Append(night.InLobby ? 1 : 0);
            builder.Append('|').Append(night.IntroRemaining.ToString("0.00", CultureInfo.InvariantCulture));
            builder.Append('|').Append(night.NightIndex);
            builder.Append('|').Append(session.PlayerCount);
            builder.Append('|').Append(night.PendingRoom);
            builder.Append('|').Append(night.DeskGuest != null ? night.DeskGuest.name : string.Empty);
            builder.Append('|').Append(session.Wallet);
            builder.Append('|').Append(session.Stars);
            builder.Append('|').Append(session.TeaStock);
            builder.Append('|').Append(session.DndSigns);
            builder.Append('|').Append(RunPhase ?? "night");
            builder.Append('|').Append(CardOffer ?? string.Empty);
            builder.Append('|').Append(Votes ?? "0,0,0");
            builder.Append('|').Append(PhaseTimer.ToString("0.00", CultureInfo.InvariantCulture));
            builder.Append('|').Append(session.SoftShoes ? 1 : 0);
            builder.Append('|').Append(session.Espresso ? 1 : 0);
            builder.Append('|').Append(session.MasterKey ? 1 : 0);
            builder.Append('|').Append(session.Belt ? 1 : 0);
            builder.Append('|').Append(session.PaddedDoors ? 1 : 0);
            builder.Append('|').Append(string.Join(",", session.Cards.ToArray()));

            var guests = night.Guests;
            for (var i = 0; i < guests.Count; i++)
            {
                var guest = guests[i];
                if (guest == null)
                {
                    continue;
                }

                var p = guest.transform.position;
                builder.Append("|G,").Append(guest.name).Append(',').Append(guest.TypeId);
                builder.Append(',').Append(p.x.ToString("0.00", CultureInfo.InvariantCulture));
                builder.Append(',').Append(p.y.ToString("0.00", CultureInfo.InvariantCulture));
                builder.Append(',').Append(p.z.ToString("0.00", CultureInfo.InvariantCulture));
                builder.Append(',').Append(Mathf.RoundToInt(guest.Anger.Anger));
                builder.Append(',').Append(guest.ActiveRequest ?? string.Empty);
                builder.Append(',').Append(guest.RequestRemaining.ToString("0.0", CultureInfo.InvariantCulture));
                builder.Append(',').Append(guest.RoomNumber);
                builder.Append(',').Append((int)guest.Phase);
                builder.Append(',').Append(guest.CheckedIn ? 1 : 0);
            }

            AppendPlayer(builder, NetworkManager.ServerClientId, PlayerAvatar.Local);
            foreach (var pair in RemoteCrew.All)
            {
                AppendPlayer(builder, pair.Key, pair.Value);
            }

            for (var i = 0; i < WorldItem.All.Count; i++)
            {
                var item = WorldItem.All[i];
                if (item == null)
                {
                    continue;
                }

                var p = item.transform.position;
                builder.Append("|I,").Append(item.name).Append(',').Append(item.itemId);
                builder.Append(',').Append(p.x.ToString("0.00", CultureInfo.InvariantCulture));
                builder.Append(',').Append(p.y.ToString("0.00", CultureInfo.InvariantCulture));
                builder.Append(',').Append(p.z.ToString("0.00", CultureInfo.InvariantCulture));
                builder.Append(',').Append(item.held ? 1 : 0);
            }

            return builder.ToString();
        }

        static void AppendPlayer(StringBuilder builder, ulong id, PlayerAvatar player)
        {
            if (player == null)
            {
                return;
            }

            var p = player.transform.position;
            var hand = player.Inventory != null && player.Inventory.Hand != null ? player.Inventory.Hand.name : string.Empty;
            builder.Append("|P,").Append(id);
            builder.Append(',').Append(p.x.ToString("0.00", CultureInfo.InvariantCulture));
            builder.Append(',').Append(p.y.ToString("0.00", CultureInfo.InvariantCulture));
            builder.Append(',').Append(p.z.ToString("0.00", CultureInfo.InvariantCulture));
            builder.Append(',').Append(player.transform.eulerAngles.y.ToString("0.0", CultureInfo.InvariantCulture));
            builder.Append(',').Append(player.LookPitch.ToString("0.0", CultureInfo.InvariantCulture));
            builder.Append(',').Append(player.flashlight != null && player.flashlight.enabled ? 1 : 0);
            builder.Append(',').Append(player.SprintingNow ? 1 : 0);
            builder.Append(',').Append(player.VoiceBand ?? "silence");
            builder.Append(',').Append(player.Downed ? 1 : 0);
            builder.Append(',').Append(hand);
            if (player.Inventory != null && player.Inventory.Pockets != null)
            {
                for (var i = 0; i < player.Inventory.Pockets.Length; i++)
                {
                    builder.Append(',').Append(player.Inventory.Pockets[i] != null ? player.Inventory.Pockets[i].name : string.Empty);
                }
            }
        }

        static void Broadcast(NetworkManager manager, string payload)
        {
            using (var writer = MakeWriter(payload))
            {
                writer.WriteValueSafe(payload);
                manager.CustomMessagingManager.SendNamedMessageToAll("cad-snap", writer, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        static FastBufferWriter MakeWriter(string payload)
        {
            if (payload == null)
            {
                payload = string.Empty;
            }

            return new FastBufferWriter(FastBufferWriter.GetWriteSize(payload), Allocator.Temp);
        }

        void OnSnapshot(ulong sender, FastBufferReader reader)
        {
            if (!NetRules.ServerMessageAllowed(sender, NetworkManager.ServerClientId))
            {
                return;
            }

            var session = RunSession.Instance;
            var night = NightDirector.Instance;
            if (session == null || session.Mode != SessionMode.Client || night == null)
            {
                return;
            }

            string payload;
            reader.ReadValueSafe(out payload);
            ApplySnapshot(night, session, payload);
        }

        public static void ApplySnapshot(NightDirector night, RunSession session, string payload)
        {
            if (string.IsNullOrEmpty(payload) || night.Clock == null || night.Wallet == null)
            {
                return;
            }

            var parts = payload.Split('|');
            if (parts.Length < 26)
            {
                return;
            }

            float elapsed;
            int wallet;
            float intro;
            int nightIndex;
            int playerCount;
            int pendingRoom;
            int sessionWallet;
            int stars;
            int teaStock;
            int dndSigns;
            float phaseTimer;
            if (!NetRules.TryParseFloat(parts[0], out elapsed)
                || !NetRules.TryParseInt(parts[1], out wallet)
                || !NetRules.TryParseFloat(parts[7], out intro)
                || !NetRules.TryParseInt(parts[8], out nightIndex)
                || !NetRules.TryParseInt(parts[9], out playerCount)
                || !NetRules.TryParseInt(parts[10], out pendingRoom)
                || !NetRules.TryParseInt(parts[12], out sessionWallet)
                || !NetRules.TryParseInt(parts[13], out stars)
                || !NetRules.TryParseInt(parts[14], out teaStock)
                || !NetRules.TryParseInt(parts[15], out dndSigns)
                || !NetRules.TryParseFloat(parts[19], out phaseTimer))
            {
                return;
            }

            night.Clock.SetElapsed(elapsed);
            var delta = wallet - night.Wallet.Coins;
            if (delta > 0) night.Wallet.Add(delta);
            else if (delta < 0) night.Wallet.SpendAvailable(-delta);
            night.ApplyNetworkFlags(parts[2] == "1", parts[4], parts[5]);
            night.ApplyNetworkView(parts[6] == "1", intro, nightIndex, playerCount, parts[11], pendingRoom);
            session.NightStarted = parts[3] == "1";
            session.Wallet = sessionWallet;
            session.Stars = stars;
            session.TeaStock = teaStock;
            session.DndSigns = dndSigns;
            session.NightIndex = nightIndex;
            session.PlayerCount = playerCount;
            session.SoftShoes = parts[20] == "1";
            session.Espresso = parts[21] == "1";
            session.MasterKey = parts[22] == "1";
            session.Belt = parts[23] == "1";
            session.PaddedDoors = parts[24] == "1";
            session.Cards.Clear();
            if (!string.IsNullOrEmpty(parts[25]))
            {
                var cards = parts[25].Split(',');
                for (var i = 0; i < cards.Length; i++)
                {
                    if (!string.IsNullOrEmpty(cards[i])) session.Cards.Add(cards[i]);
                }
            }

            if (Instance != null)
            {
                Instance.PublishRun(parts[16], parts[17], parts[18], phaseTimer);
            }

            var localId = GameNetwork.Manager != null ? GameNetwork.Manager.LocalClientId : 0;
            var seenItems = new HashSet<string>();
            var seenPlayers = new HashSet<ulong>();
            for (var i = 26; i < parts.Length; i++)
            {
                if (parts[i].StartsWith("G,")) ApplyGuest(night, parts[i]);
                else if (parts[i].StartsWith("I,"))
                {
                    var itemBits = parts[i].Split(',');
                    if (itemBits.Length > 1)
                    {
                        seenItems.Add(itemBits[1]);
                    }

                    ApplyItem(parts[i]);
                }
                else if (parts[i].StartsWith("P,"))
                {
                    var playerBits = parts[i].Split(',');
                    ulong playerId;
                    if (playerBits.Length > 1 && NetRules.TryParseUlong(playerBits[1], out playerId))
                    {
                        seenPlayers.Add(playerId);
                    }

                    ApplyPlayer(parts[i], localId);
                }
            }

            if (Instance != null)
            {
                Instance.PruneMissing(seenItems, seenPlayers, localId);
            }
        }

        static void ApplyGuest(NightDirector night, string token)
        {
            var bits = token.Split(',');
            if (bits.Length < 12 || bits[0] != "G")
            {
                return;
            }

            float gx;
            float gy;
            float gz;
            int anger;
            float remaining;
            int room;
            int phase;
            if (!NetRules.TryParseFloat(bits[3], out gx) || !NetRules.TryParseFloat(bits[4], out gy) || !NetRules.TryParseFloat(bits[5], out gz)
                || !NetRules.TryParseInt(bits[6], out anger) || !NetRules.TryParseFloat(bits[8], out remaining)
                || !NetRules.TryParseInt(bits[9], out room) || !NetRules.TryParseInt(bits[10], out phase))
            {
                return;
            }

            var guest = night.FindGuest(bits[1]);
            if (guest == null)
            {
                guest = night.SpawnReplica(bits[2], bits[1]);
            }

            if (guest == null)
            {
                return;
            }

            guest.ApplyReplica(new Vector3(gx, gy, gz), anger, bits[7], remaining, room, phase, bits[11] == "1");
        }

        static void ApplyItem(string token)
        {
            var bits = token.Split(',');
            if (bits.Length < 7)
            {
                return;
            }

            if (Instance != null && Instance.goneItems.Contains(bits[1]))
            {
                return;
            }

            float ix;
            float iy;
            float iz;
            if (!NetRules.TryParseFloat(bits[3], out ix) || !NetRules.TryParseFloat(bits[4], out iy) || !NetRules.TryParseFloat(bits[5], out iz))
            {
                return;
            }

            var item = FindItem(bits[1]);
            if (item == null)
            {
                item = ItemFactory.Spawn(bits[2], Vector3.zero);
                item.name = bits[1];
            }

            item.transform.position = new Vector3(ix, iy, iz);
            item.held = bits[6] == "1";
            if (!item.held)
            {
                item.gameObject.SetActive(true);
                item.SetHeld(false, null);
            }
        }

        static void ApplyPlayer(string token, ulong localId)
        {
            var bits = token.Split(',');
            if (bits.Length < 12)
            {
                return;
            }

            ulong id;
            float px;
            float py;
            float pz;
            if (!NetRules.TryParseUlong(bits[1], out id)
                || !NetRules.TryParseFloat(bits[2], out px)
                || !NetRules.TryParseFloat(bits[3], out py)
                || !NetRules.TryParseFloat(bits[4], out pz))
            {
                return;
            }

            if (RemoteCrew.IsGone(id))
            {
                return;
            }

            var down = bits[10] == "1";
            PlayerAvatar player;
            if (id == localId)
            {
                player = PlayerAvatar.Local;
                if (player != null)
                {
                    var wasDown = player.Downed;
                    player.ApplyNetworkDown(down);
                    if (wasDown && !down)
                    {
                        player.SnapTo(new Vector3(px, py, pz));
                    }

                    ApplyCarry(player, bits);
                }

                return;
            }

            player = RemoteCrew.PlayerFor(id);
            RemoteCrew.ApplyPose(player, bits);
            ApplyCarry(player, bits);
        }

        static void ApplyCarry(PlayerAvatar player, string[] bits)
        {
            if (player == null || player.Inventory == null)
            {
                return;
            }

            var hand = bits.Length > 11 ? FindItem(bits[11]) : null;
            var pockets = new WorldItem[player.Inventory.Pockets != null ? player.Inventory.Pockets.Length : 0];
            for (var i = 0; i < pockets.Length; i++)
            {
                var index = 12 + i;
                pockets[i] = index < bits.Length ? FindItem(bits[index]) : null;
            }

            player.Inventory.ShowReplica(hand, pockets);
        }

        public static WorldItem FindItem(string itemName)
        {
            if (string.IsNullOrEmpty(itemName))
            {
                return null;
            }

            for (var i = 0; i < WorldItem.All.Count; i++)
            {
                var item = WorldItem.All[i];
                if (item != null && item.name == itemName)
                {
                    return item;
                }
            }

            return null;
        }

        void SendLocalState(NetworkManager manager, PlayerAvatar player)
        {
            var p = player.transform.position;
            var payload = p.x.ToString("0.00", CultureInfo.InvariantCulture) + "|" + p.y.ToString("0.00", CultureInfo.InvariantCulture) + "|" + p.z.ToString("0.00", CultureInfo.InvariantCulture) + "|" + (player.flashlight != null && player.flashlight.enabled ? 1 : 0) + "|" + (player.Motor != null && player.Motor.Sprinting ? 1 : 0) + "|" + player.VoiceBand + "|" + (player.Downed ? 1 : 0) + "|" + player.transform.eulerAngles.y.ToString("0.0", CultureInfo.InvariantCulture) + "|" + player.LookPitch.ToString("0.0", CultureInfo.InvariantCulture);
            using (var writer = MakeWriter(payload))
            {
                writer.WriteValueSafe(payload);
                manager.CustomMessagingManager.SendNamedMessage("cad-state", NetworkManager.ServerClientId, writer, NetworkDelivery.Unreliable);
            }
        }

        void OnClientState(ulong sender, FastBufferReader reader)
        {
            if (!AcceptClientMessage(sender))
            {
                return;
            }

            string payload;
            reader.ReadValueSafe(out payload);
            RemoteCrew.Apply(sender, payload);
        }

        void OnClientAct(ulong sender, FastBufferReader reader)
        {
            if (!AcceptClientMessage(sender))
            {
                return;
            }

            string target;
            reader.ReadValueSafe(out target);
            var night = NightDirector.Instance;
            var player = RemoteCrew.Existing(sender);
            if (night == null || player == null || string.IsNullOrEmpty(target))
            {
                return;
            }

            float last;
            if (!lastAct.TryGetValue(sender, out last))
            {
                last = -1f;
            }

            if (!NetRules.RateAllowed(Time.time, last, NetRules.ActMinInterval))
            {
                return;
            }

            lastAct[sender] = Time.time;

            if (target.StartsWith("revive:"))
            {
                ApplyRemoteRevive(player, target.Substring(7));
                return;
            }

            night.ApplyRemoteAct(player, target);
        }

        static void ApplyRemoteRevive(PlayerAvatar reviver, string idText)
        {
            ulong targetId;
            if (reviver == null || reviver.Downed || !ulong.TryParse(idText, out targetId))
            {
                return;
            }

            PlayerAvatar revived = null;
            if (targetId == NetworkManager.ServerClientId)
            {
                revived = PlayerAvatar.Local;
            }
            else
            {
                revived = RemoteCrew.Existing(targetId);
            }

            if (revived == null || revived == reviver || !revived.Downed)
            {
                return;
            }

            var reach = GameConfig.Current.player.interactRange + 0.75f;
            if (Vector3.Distance(reviver.transform.position, revived.transform.position) > reach)
            {
                return;
            }

            revived.Revive();
        }

        void OnRunCommand(ulong sender, FastBufferReader reader)
        {
            if (!AcceptClientMessage(sender))
            {
                return;
            }

            string command;
            reader.ReadValueSafe(out command);
            if (string.IsNullOrEmpty(command))
            {
                return;
            }

            if (command.StartsWith("vote:") || command.StartsWith("buy:") || command == "ready")
            {
                ApplyRunCommand(sender, command);
            }
            else if (command == "lobby:1" || command == "lobby:0")
            {
                HasPendingLobby = true;
                PendingLobbySender = sender;
                PendingLobbyReady = command == "lobby:1";
            }
            else if (command == "continue" || command == "again")
            {
                PendingContinue = true;
                if (command == "again") PendingAgain = true;
            }
            else if (command == "menu")
            {
                PendingMenu = true;
            }
        }

        void OnScene(ulong sender, FastBufferReader reader)
        {
            if (!NetRules.ServerMessageAllowed(sender, NetworkManager.ServerClientId))
            {
                return;
            }

            var session = RunSession.Instance;
            if (session == null || session.Mode != SessionMode.Client)
            {
                return;
            }

            string sceneName;
            reader.ReadValueSafe(out sceneName);
            if (!string.IsNullOrEmpty(sceneName))
            {
                if (sceneName == "Menu")
                {
                    GameNetwork.LeaveSession = true;
                }

                SceneManager.LoadScene(sceneName);
            }
        }

        static bool AcceptClientMessage(ulong sender)
        {
            var manager = GameNetwork.Manager;
            if (manager == null)
            {
                return false;
            }

            var connected = false;
            foreach (var id in manager.ConnectedClientsIds)
            {
                if (id == sender)
                {
                    connected = true;
                    break;
                }
            }

            return NetRules.ClientMessageAllowed(manager.IsServer, sender, NetworkManager.ServerClientId, connected);
        }

        void PruneMissing(HashSet<string> seenItems, HashSet<ulong> seenPlayers, ulong localId)
        {
            var staleItems = new List<WorldItem>();
            for (var i = 0; i < WorldItem.All.Count; i++)
            {
                var item = WorldItem.All[i];
                if (item != null && !seenItems.Contains(item.name))
                {
                    staleItems.Add(item);
                }
            }

            for (var i = 0; i < staleItems.Count; i++)
            {
                goneItems.Add(staleItems[i].name);
                Object.Destroy(staleItems[i].gameObject);
            }

            var stalePlayers = new List<ulong>();
            foreach (var pair in RemoteCrew.All)
            {
                if (pair.Key != localId && !seenPlayers.Contains(pair.Key))
                {
                    stalePlayers.Add(pair.Key);
                }
            }

            for (var i = 0; i < stalePlayers.Count; i++)
            {
                RemoteCrew.Drop(stalePlayers[i]);
            }
        }
    }
}
