using System.Collections.Generic;

namespace MorningMeal;

/// <summary>One food to fetch each morning.</summary>
public class MealSlot
{
    /// <summary>The game's qualified item ID, like (O)206. Empty means the slot is not used.</summary>
    public string ItemId { get; set; } = "";
    public string Quality { get; set; } = Qualities.AnyLowest;
    public int Amount { get; set; } = 1;
}

public class ModConfig
{
    public const int SlotCount = 3;

    public bool Enabled { get; set; } = true;
    public bool UseMiniFridges { get; set; } = true;
    public bool ShowMessages { get; set; } = true;
    public List<MealSlot> Meals { get; set; } = new();

    /// <summary>Always exactly <see cref="SlotCount"/> slots, with sensible values, whatever the file said.</summary>
    public void Tidy()
    {
        Meals ??= new List<MealSlot>();
        while (Meals.Count < SlotCount)
            Meals.Add(new MealSlot());
        if (Meals.Count > SlotCount)
            Meals.RemoveRange(SlotCount, Meals.Count - SlotCount);
        foreach (MealSlot slot in Meals)
        {
            slot.ItemId ??= "";
            slot.Amount = System.Math.Clamp(slot.Amount, 1, 99);
            if (System.Array.IndexOf(Qualities.All, slot.Quality) < 0)
                slot.Quality = Qualities.AnyLowest;
        }
    }
}

/// <summary>The quality choices for a slot.</summary>
public static class Qualities
{
    public const string AnyLowest = "Any, lowest first";
    public const string AnyBest = "Any, best first";
    public const string Normal = "Normal";
    public const string Silver = "Silver";
    public const string Gold = "Gold";
    public const string Iridium = "Iridium";

    public static readonly string[] All = { AnyLowest, AnyBest, Normal, Silver, Gold, Iridium };

    /// <summary>The game's quality number for a named quality, or -1 for "any".</summary>
    public static int Number(string rule) => rule switch
    {
        Normal => 0,
        Silver => 1,
        Gold => 2,
        Iridium => 4,
        _ => -1
    };

    public static bool Accepts(string rule, int quality)
    {
        int wanted = Number(rule);
        return wanted < 0 || wanted == quality;
    }

    public static string Describe(string rule) => rule switch
    {
        AnyLowest => "any quality, lowest first",
        AnyBest => "any quality, best first",
        _ => rule.ToLowerInvariant() + " quality"
    };
}
