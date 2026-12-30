using System.Collections.Generic;
using CheckoutAtDawn.Core.Rules;
using UnityEngine;

namespace CheckoutAtDawn.Core
{
    public enum SessionMode
    {
        Solo,
        Host,
        Client
    }

    public sealed class RunSession : MonoBehaviour
    {
        public static RunSession Instance { get; private set; }

        public SessionMode Mode = SessionMode.Solo;
        public bool Demo;
        public int PlayerCount = 1;
        public int NightIndex = 1;
        public int Wallet;
        public int Stars;
        public int TeaStock;
        public int DndSigns;
        public bool SoftShoes;
        public bool Espresso;
        public bool MasterKey;
        public bool Belt;
        public bool PaddedDoors;
        public bool NightStarted;
        public bool LocalReady;
        public string LobbyCode = string.Empty;
        public string JoinCode = string.Empty;
        public readonly List<string> Cards = new List<string>();
        public string PendingCard;
        public string[] CardOffer = new string[0];
        public int RunSeed;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (RunSeed == 0)
            {
                RunSeed = RunSeedRules.NewHostSeed();
            }
        }

        public static RunSession Ensure()
        {
            if (Instance != null)
            {
                return Instance;
            }

            var go = new GameObject("RunSession");
            return go.AddComponent<RunSession>();
        }

        public void BeginSolo(bool demo)
        {
            Mode = SessionMode.Solo;
            Demo = demo;
            PlayerCount = 1;
            ResetRun();
        }

        public void BeginHost(bool demo)
        {
            Mode = SessionMode.Host;
            Demo = demo;
            PlayerCount = 1;
            ResetRun();
            LobbyCode = LobbyRules.MakeCode(System.Environment.TickCount);
        }

        public void PlayAgain()
        {
            var mode = Mode;
            var demo = Demo;
            var code = LobbyCode;
            var join = JoinCode;
            var players = PlayerCount;
            ResetRun();
            Mode = mode;
            Demo = demo;
            LobbyCode = code;
            JoinCode = join;
            PlayerCount = players < 1 ? 1 : players;
        }

        public void ResetRun()
        {
            NightIndex = 1;
            Wallet = 0;
            Stars = 0;
            TeaStock = 0;
            DndSigns = 0;
            SoftShoes = false;
            Espresso = false;
            MasterKey = false;
            Belt = false;
            PaddedDoors = false;
            NightStarted = false;
            LocalReady = false;
            Cards.Clear();
            PendingCard = null;
            CardOffer = new string[0];
            RunSeed = RunSeedRules.NewHostSeed();
        }

        public bool HasCard(string id)
        {
            return Cards.Contains(id);
        }

        public int LastNight
        {
            get { return RunRules.LastNight(Demo); }
        }
    }
}
