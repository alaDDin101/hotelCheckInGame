using CheckoutAtDawn.Core.Rules;

namespace CheckoutAtDawn.Core
{
    public static class RunModifiers
    {
        public static float TipMult
        {
            get { return Has("generous") ? GameConfig.Current.cards.generousTipMult : 1f; }
        }

        public static float AngerMult
        {
            get { return Has("generous") ? GameConfig.Current.cards.generousAngerMult : 1f; }
        }

        public static float PatienceAdd
        {
            get { return Has("nightOwls") ? GameConfig.Current.cards.nightOwlsPatienceAdd : 0f; }
        }

        public static int RoomFee
        {
            get
            {
                var fee = GameConfig.Current.money.roomFee;
                if (Has("nightOwls")) fee += GameConfig.Current.cards.nightOwlsRoomFeeAdd;
                if (Has("fullHouse")) fee += GameConfig.Current.cards.fullHouseRoomFeeAdd;
                return fee;
            }
        }

        public static float WalkSpeed
        {
            get { return Has("carpets") ? GameConfig.Current.cards.carpetsWalk : GameConfig.Current.speeds.walk; }
        }

        public static float SprintSpeed
        {
            get { return Has("energy") ? GameConfig.Current.cards.energySprint : GameConfig.Current.speeds.sprint; }
        }

        public static float StaminaDrain
        {
            get { return Has("energy") ? GameConfig.Current.cards.energyDrain : GameConfig.Current.player.staminaDrain; }
        }

        public static float StaminaRegen
        {
            get
            {
                var session = RunSession.Instance;
                return session != null && session.Espresso ? GameConfig.Current.shop.espressoRegen : GameConfig.Current.player.staminaRegen;
            }
        }

        public static float NoiseMult
        {
            get { return Has("carpets") ? GameConfig.Current.cards.carpetsStepDropMult : 1f; }
        }

        public static float SprintNoise
        {
            get
            {
                var session = RunSession.Instance;
                if (session != null && session.SoftShoes)
                {
                    return GameConfig.Current.shop.softShoeSprint;
                }

                return GameConfig.Current.noise.sprint * NoiseMult;
            }
        }

        public static int DeskTip
        {
            get { return Has("express") ? GameConfig.Current.cards.expressDeskTip : GameConfig.Current.desk.tip; }
        }

        public static float DeskPatience
        {
            get { return Has("express") ? GameConfig.Current.cards.expressDeskPatience : GameConfig.Current.desk.patience; }
        }

        public static int RequestTip
        {
            get { return Has("calm") ? GameConfig.Current.cards.calmTip : GameConfig.Current.requests.tip; }
        }

        public static int FastTip
        {
            get { return Has("calm") ? GameConfig.Current.cards.calmFastTip : GameConfig.Current.requests.fastTip; }
        }

        public static float AngerDecay
        {
            get { return Has("calm") ? GameConfig.Current.cards.calmDecay : GameConfig.Current.anger.decay; }
        }

        public static int Damage
        {
            get { return Has("insurance") ? GameConfig.Current.cards.insuranceDamage : GameConfig.Current.money.damage; }
        }

        public static float RampageSeconds
        {
            get { return Has("insurance") ? GameConfig.Current.cards.insuranceRampageSeconds : GameConfig.Current.anger.rampageSeconds; }
        }

        public static int GuestCount(int baseCount)
        {
            if (!Has("fullHouse"))
            {
                return baseCount;
            }

            var next = baseCount + GameConfig.Current.cards.fullHouseGuestAdd;
            var max = GameConfig.Current.cards.fullHouseGuestMax;
            return next > max ? max : next;
        }

        public static int PocketSlots
        {
            get
            {
                var session = RunSession.Instance;
                return session != null && session.Belt ? 4 : GameConfig.Current.player.pocketSlots;
            }
        }

        public static bool MasterKey
        {
            get
            {
                var session = RunSession.Instance;
                return session != null && session.MasterKey;
            }
        }

        public static bool PaddedDoors
        {
            get
            {
                var session = RunSession.Instance;
                return session != null && session.PaddedDoors;
            }
        }

        static bool Has(string id)
        {
            var session = RunSession.Instance;
            return session != null && session.HasCard(id);
        }
    }
}
