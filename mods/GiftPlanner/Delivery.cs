using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using SObject = StardewValley.Object;

namespace GiftPlanner;

/// <summary>Villagers you can give gifts to, who loves what, and the morning delivery.</summary>
internal static class Delivery
{
    /// <summary>Villagers you have met and who take gifts.</summary>
    public static List<NPC> Villagers() =>
        Game1.player.friendshipData.Keys
            .Select(name => Game1.getCharacterFromName(name, mustBeVillager: true))
            .Where(npc => npc != null && npc.CanReceiveGifts())
            .OrderBy(npc => npc.displayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList()!;

    /// <summary>Whether the villager loves this item (the game's own rule, which includes everyone's universal loves).</summary>
    public static bool Loves(NPC npc, SObject item) => npc.getGiftTasteForThisItem(item) == NPC.gift_taste_love;

    /// <summary>
    /// Give one planned gift to each villager who is due one. The game allows one gift a day and two a week, and so
    /// does this. Returns what was given and what could not be.
    /// </summary>
    public static (int Given, List<string> Problems) Run(Plan plan)
    {
        int given = 0;
        var problems = new List<string>();

        foreach (var (name, picks) in plan.Picks.ToList())
        {
            Pick? next = picks.FirstOrDefault(p => !p.Sent);
            NPC? npc = Game1.getCharacterFromName(name, mustBeVillager: true);
            if (next == null || npc == null)
                continue;
            if (!Game1.player.friendshipData.TryGetValue(name, out Friendship? friendship))
                continue;
            if (friendship.GiftsToday >= 1 || friendship.GiftsThisWeek >= 2)
                continue;   // not allowed today; it waits for another morning

            SObject? gift = Storage.TakeOne(next.ItemId, next.Quality);
            if (gift == null)
            {
                problems.Add($"{npc.displayName}: {ItemRegistry.GetDataOrErrorItem(next.ItemId).DisplayName} is gone");
                continue;
            }
            if (!Loves(npc, gift))
            {
                // never give something which is not loved; put it back into the backpack
                Game1.player.addItemToInventory(gift);
                problems.Add($"{npc.displayName} does not love {gift.DisplayName}");
                continue;
            }

            npc.receiveGift(gift, Game1.player, true, 1f, false);
            next.Sent = true;
            given++;
        }
        return (given, problems);
    }
}
