namespace Game.AI
{
    // Provisional values in world cells and scaled seconds. Stage 2 has its own immutable reference.
    internal static class CityBossTuning
    {
        internal const float Health=600, Second=400, Third=200, TransitionGap=1.6f;
        internal const float BodyRadius=.83f, PoliceRoll=6.5f, PoliceSpeed=10, PoliceReload=2;
        internal const int GuardHealth=40, GuardShield=30, Pairs=8, MaxSummons=6;
        internal const float Frost=.8f, FrostRadius=5.5f, FishRadius=1.5f;
        internal const float AcidInterval=1.4f, FloodRadius=2.4f, AcidLifetime=8, AcidDamage=4, TickPeriod=.5f;
        internal const int PoolLimit=32;
    }
}
