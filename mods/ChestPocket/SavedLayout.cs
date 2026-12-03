using StardewModdingAPI;

namespace ChestPocket;

/// <summary>
/// A second copy of where the buttons are, kept in SMAPI's own data folder (outside the mod folder). Removing the mod
/// to update it deletes config.json, but not this, so the buttons come back where you put them.
/// </summary>
public class SavedLayout
{
    private const string Key = "button-layout";

    public int ButtonX { get; set; }
    public int ButtonY { get; set; }
    public int ButtonSize { get; set; }
    public int ButtonOpacity { get; set; }
    public int DepositButtonX { get; set; }
    public int DepositButtonY { get; set; }
    public int DepositButtonSize { get; set; }
    public int DepositButtonOpacity { get; set; }
    public int ListButtonX { get; set; }
    public int ListButtonY { get; set; }
    public int ListButtonSize { get; set; }
    public int ListButtonOpacity { get; set; }
    public int CraftButtonX { get; set; }
    public int CraftButtonY { get; set; }
    public int CraftButtonSize { get; set; }
    public int CraftButtonOpacity { get; set; }
    public bool ShowScreenButton { get; set; }
    public bool ShowDepositButton { get; set; }
    public bool ShowCraftButton { get; set; }

    /// <summary>Put the saved layout into the config. If nothing is saved yet, save the current one.</summary>
    public static void Restore(ModConfig c, IModHelper helper, IMonitor monitor)
    {
        try
        {
            SavedLayout? s = helper.Data.ReadGlobalData<SavedLayout>(Key);
            if (s == null)
            {
                Save(c, helper, monitor);
                return;
            }
            (c.ButtonX, c.ButtonY, c.ButtonSize, c.ButtonOpacity) = (s.ButtonX, s.ButtonY, s.ButtonSize, s.ButtonOpacity);
            (c.DepositButtonX, c.DepositButtonY, c.DepositButtonSize, c.DepositButtonOpacity) = (s.DepositButtonX, s.DepositButtonY, s.DepositButtonSize, s.DepositButtonOpacity);
            (c.ListButtonX, c.ListButtonY, c.ListButtonSize, c.ListButtonOpacity) = (s.ListButtonX, s.ListButtonY, s.ListButtonSize, s.ListButtonOpacity);
            (c.CraftButtonX, c.CraftButtonY, c.CraftButtonSize, c.CraftButtonOpacity) = (s.CraftButtonX, s.CraftButtonY, s.CraftButtonSize, s.CraftButtonOpacity);
            (c.ShowScreenButton, c.ShowDepositButton, c.ShowCraftButton) = (s.ShowScreenButton, s.ShowDepositButton, s.ShowCraftButton);
        }
        catch (System.Exception ex)
        {
            monitor.Log("Couldn't read the saved button layout, using config.json: " + ex.Message, LogLevel.Warn);
        }
    }

    public static void Save(ModConfig c, IModHelper helper, IMonitor monitor)
    {
        try
        {
            helper.Data.WriteGlobalData(Key, new SavedLayout
            {
                ButtonX = c.ButtonX, ButtonY = c.ButtonY, ButtonSize = c.ButtonSize, ButtonOpacity = c.ButtonOpacity,
                DepositButtonX = c.DepositButtonX, DepositButtonY = c.DepositButtonY, DepositButtonSize = c.DepositButtonSize, DepositButtonOpacity = c.DepositButtonOpacity,
                ListButtonX = c.ListButtonX, ListButtonY = c.ListButtonY, ListButtonSize = c.ListButtonSize, ListButtonOpacity = c.ListButtonOpacity,
                CraftButtonX = c.CraftButtonX, CraftButtonY = c.CraftButtonY, CraftButtonSize = c.CraftButtonSize, CraftButtonOpacity = c.CraftButtonOpacity,
                ShowScreenButton = c.ShowScreenButton, ShowDepositButton = c.ShowDepositButton, ShowCraftButton = c.ShowCraftButton
            });
        }
        catch (System.Exception ex)
        {
            monitor.Log("Couldn't save the button layout copy: " + ex.Message, LogLevel.Warn);
        }
    }
}
