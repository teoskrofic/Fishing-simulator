using System;

namespace FishingGame
{
    /// <summary>
    /// One fish the player has caught: which species, how heavy, and what it is worth.
    /// [Serializable] so it shows in the Inspector and can be saved later.
    /// </summary>
    [Serializable]
    public class CaughtFish
    {
        public FishData fish;
        public float weight;
        public int value;

        public CaughtFish(FishData fish, float weight, int value)
        {
            this.fish = fish;
            this.weight = weight;
            this.value = value;
        }
    }
}
