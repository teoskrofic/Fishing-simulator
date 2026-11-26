using System.Globalization;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Small helpers so money and weight always look the same in the UI.
    /// InvariantCulture = always "1,250" and "3.42" no matter the PC's language settings.
    /// </summary>
    public static class Format
    {
        public static string Money(int amount) => "$" + amount.ToString("N0", CultureInfo.InvariantCulture);
        public static string Weight(float kg) => kg.ToString("0.00", CultureInfo.InvariantCulture) + " kg";
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
