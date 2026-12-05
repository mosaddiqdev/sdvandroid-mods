namespace PocketNotes;

/// <summary>The page. Kept in SMAPI's own data folder, so it survives updating the mod and is the same in every save.</summary>
public class Notes
{
    public string Text { get; set; } = "";
}
