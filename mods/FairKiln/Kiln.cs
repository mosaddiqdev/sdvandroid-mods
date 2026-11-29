using System;
using System.Collections.Generic;
using StardewValley.GameData.Machines;

namespace FairKiln;

/// <summary>Changes the amounts in the game's machine data for the charcoal kiln.</summary>
internal static class Kiln
{
    public const string Id = "(BC)114";

    /// <returns>Whether a wood-to-coal rule was found and changed.</returns>
    public static bool Apply(IDictionary<string, MachineData> machines, int wood, int coal)
    {
        if (!machines.TryGetValue(Id, out MachineData? kiln) || kiln.OutputRules == null)
            return false;

        wood = Math.Max(1, wood);
        coal = Math.Max(1, coal);
        string message = $"Requires {wood} wood.";
        bool changed = false;

        foreach (MachineOutputRule rule in kiln.OutputRules)
        {
            // only the rule which takes wood and gives coal, so rules added by other mods are left alone
            MachineOutputTriggerRule? trigger = rule.Triggers?.Find(p => p.RequiredItemId is "(O)388" or "388");
            MachineItemOutput? output = rule.OutputItem?.Find(p => p.ItemId is "(O)382" or "382");
            if (trigger == null || output == null)
                continue;

            trigger.RequiredCount = wood;
            output.MinStack = coal;
            output.MaxStack = -1;
            if (rule.InvalidCountMessage != null)
                rule.InvalidCountMessage = message;
            changed = true;
        }

        if (changed && kiln.InvalidCountMessage != null)
            kiln.InvalidCountMessage = message;
        return changed;
    }
}
