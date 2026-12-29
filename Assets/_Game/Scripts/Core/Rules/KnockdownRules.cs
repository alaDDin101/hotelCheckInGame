namespace CheckoutAtDawn.Core.Rules
{
    public static class KnockdownRules
    {
        public static float RespawnSeconds(int playerCount, float soloRespawn, float teamRespawn)
        {
            return playerCount <= 1 ? soloRespawn : teamRespawn;
        }

        public static bool EndsNight(int playerCount, int knockdownsThisNight, int soloLimit)
        {
            return playerCount <= 1 && knockdownsThisNight >= soloLimit;
        }
    }
}
