namespace DagestanValley.Economy
{
    // Initial numerical reference from GDD sections 05–06.
    // These values will seed editable ScriptableObject assets.
    public static class BalanceDefaults
    {
        public const int StartingCoins = 150;
        public const int StartingPlots = 2;
        public const int BasicYield = 2;
        public const int UpgradedYield = 3;
        public const float WheatSeconds = 22f;
        public const float CarrotSeconds = 35f;
        public const float BerrySeconds = 50f;
        public const float ChickenSeconds = 45f;
        public const float SheepSeconds = 60f;
        public const float CowSeconds = 55f;
        public const float WorkshopSeconds = 25f;
        public const float WellTimeMultiplier = 0.85f;
        public const int WellPrice = 220;
        public const int SheepPrice = 450;
        public const int BridgePrice = 250;
        public const int BridgeWood = 5;
        public const int CowPrice = 300;
        public const int WorkshopPrice = 350;
        public const int PlotUpgradePrice = 250;
        public const int FestivalPrice = 400;
        public const int FirstOrderReward = 230;
        public const float WoodRespawnSeconds = 60f;
        public const int WoodCapacity = 5;
        public const int Match3Size = 5;
        public const int Match3Moves = 16;
        public const int Match3CarrotGoal = 8;
        public const int ReactionAttempts = 5;
        public const int ReactionHits = 3;
        public const float ReactionTargetWidth = 0.22f;

        public static ItemAmount[] FirstOrder() => new[]
        {
            new ItemAmount(ItemId.Wheat, 4),
            new ItemAmount(ItemId.Egg, 2)
        };

        public static ItemAmount[] FestivalOrder() => new[]
        {
            new ItemAmount(ItemId.Wheat, 8),
            new ItemAmount(ItemId.Carrot, 6),
            new ItemAmount(ItemId.Berry, 4),
            new ItemAmount(ItemId.Egg, 3),
            new ItemAmount(ItemId.Milk, 2),
            new ItemAmount(ItemId.Wool, 2),
            new ItemAmount(ItemId.Cheese, 1)
        };
    }
}
