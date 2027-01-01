namespace traderJeronimo;

public class ModConfig
{
    /// <summary>
    /// Removes the Found-in-Raid (isSpawnedInSession) requirement from Hideout upgrades
    /// so items purchased from Trader Jeronimo can be used directly.
    /// </summary>
    public bool RemoveHideoutFirRequirement { get; set; } = true;

    /// <summary>
    /// Percentage deducted from Handbook value when the trader buys items from the player.
    /// SPT formula: payout = HandbookPrice * (100 - buy_price_coef) / 100.
    /// Example: 54 => pays 46% of Handbook (~5% below Therapist's 51%). Set null to keep base.json values.
    /// </summary>
    public double? TraderBuyPriceCoef { get; set; } = 54;

    /// <summary>
    /// Registers Jeronimo's 9 native quests (3 acts) and QuestAssort unlocks via SPT CustomQuestService.
    /// </summary>
    public bool EnableQuests { get; set; } = true;

    public HideoutAssortConfig HideoutItems { get; set; } = new();
    public AmmoBoxAssortConfig AmmoBoxes { get; set; } = new();
}

public class HideoutAssortConfig
{
    public bool Enabled { get; set; } = true;
    public bool UseDynamicLoyaltyLevels { get; set; } = true;
    public int DefaultLoyaltyLevel { get; set; } = 1;
    public double PriceMultiplier { get; set; } = 1.0;

    /// <summary>
    /// Handbook price cutoffs [LL2, LL3, LL4] combined with MinStage via max(MinStage, PriceTier).
    /// </summary>
    public List<double> LoyaltyPriceThresholds { get; set; } = [15000, 45000, 120000];

    /// <summary>
    /// Additional convenience price multiplier per Loyalty Level (1-4).
    /// </summary>
    public Dictionary<int, double> PriceMultipliersByLoyalty { get; set; } = new()
    {
        [1] = 1.0,
        [2] = 1.0,
        [3] = 1.15,
        [4] = 1.25
    };

    /// <summary>
    /// Per-restock purchase limit by Loyalty Level (1-4), 0 = unlimited. Falls back to BuyLimit if omitted.
    /// </summary>
    public Dictionary<int, int> BuyLimitsByLoyalty { get; set; } = new()
    {
        [1] = 15,
        [2] = 10,
        [3] = 5,
        [4] = 2
    };

    public int BuyLimit { get; set; } = 0;
    public List<string> ExcludedItemIds { get; set; } = [];
}

public class AmmoBoxAssortConfig
{
    public bool Enabled { get; set; } = true;
    public bool UseDynamicLoyaltyLevels { get; set; } = true;
    public int DefaultLoyaltyLevel { get; set; } = 1;
    public int TopPerCaliber { get; set; } = 2;
    public bool PreferLargestBox { get; set; } = true;
    public double PriceMultiplier { get; set; } = 1.0;

    /// <summary>
    /// PenetrationPower cutoffs [LL2, LL3, LL4]: &lt;30 = LL1, 30-39 = LL2, 40-52 = LL3, 53+ = LL4.
    /// </summary>
    public List<double> LoyaltyPenetrationThresholds { get; set; } = [30, 40, 53];

    /// <summary>
    /// Additional convenience price multiplier per Loyalty Level (1-4).
    /// </summary>
    public Dictionary<int, double> PriceMultipliersByLoyalty { get; set; } = new()
    {
        [1] = 1.0,
        [2] = 1.0,
        [3] = 1.15,
        [4] = 1.25
    };

    /// <summary>
    /// Per-restock purchase limit by Loyalty Level (1-4). Falls back to BuyLimit if omitted.
    /// </summary>
    public Dictionary<int, int> BuyLimitsByLoyalty { get; set; } = new()
    {
        [1] = 6,
        [2] = 4,
        [3] = 3,
        [4] = 2
    };

    public int BuyLimit { get; set; } = 4;
    public List<string> ExcludedCalibers { get; set; } = [];
    public List<string> ExcludedAmmoBoxIds { get; set; } = [];
    public List<string> ExtraAmmoBoxIds { get; set; } = [];
}
