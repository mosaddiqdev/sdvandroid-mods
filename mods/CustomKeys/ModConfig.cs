using System.Collections.Generic;

namespace CustomKeys;

/// <summary>A key's proportions. Its size is its height; the shape sets the width.</summary>
public enum KeyShape { Square, Wide, Long }

/// <summary>Which of the game's frames a button is drawn with.</summary>
public enum KeyStyle { Parchment, Wood }

public class KeyDef
{
    public string Key { get; set; } = "F5";   // any SButton name
    public string Name { get; set; } = "F5";  // label shown on screen
    public float X { get; set; } = 0.45f;     // 0-1, fraction of screen width
    public float Y { get; set; } = 0.45f;     // 0-1, fraction of screen height
    public int Width { get; set; } = 96;
    public int Height { get; set; } = 96;
    public float Opacity { get; set; } = 0.7f;
    public bool Hidden { get; set; }          // this key only; set in the editor
    public KeyShape Shape { get; set; } = KeyShape.Square;
    public KeyStyle Style { get; set; } = KeyStyle.Parchment;
}

public class ModConfig
{
    public bool ShowEditButton { get; set; } = true;

    public KeyDef EditButton { get; set; } = new() { Key = "None", Name = "Edit", X = 0.5f, Y = 0.02f, Width = 96, Height = 64 };

    public bool ShowHideButton { get; set; } = true;
    public bool SnapToGrid { get; set; } = false;
    public bool ShowKeysInMenus { get; set; } = false;

    public KeyDef HideButton { get; set; } = new() { Key = "None", Name = "Hide", X = 0.6f, Y = 0.02f, Width = 80, Height = 64 };

    public List<KeyDef> Keys { get; set; } = new();
}
