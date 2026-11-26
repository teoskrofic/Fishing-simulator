namespace FishingGame
{
    /// <summary>
    /// The five rarity tiers. The order matters: higher number = rarer.
    /// All the numbers that go with each tier (price multiplier, colour, spawn weight)
    /// live in the RarityTable ScriptableObject so you can balance them in the Inspector.
    /// </summary>
    public enum Rarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3,
        Legendary = 4
    }
}
