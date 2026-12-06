using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using StardewValley;

namespace FarmBlueprints;

/// <summary>The UI screen size. The game stores it as an xTile type, which isn't needed otherwise, so read it by reflection.</summary>
internal static class UiView
{
    private static readonly FieldInfo? Field = typeof(Game1).GetField("uiViewport", BindingFlags.Public | BindingFlags.Static);
    private static readonly PropertyInfo? Property = typeof(Game1).GetProperty("uiViewport", BindingFlags.Public | BindingFlags.Static);

    public static Rectangle Rect
    {
        get
        {
            object view = (Field != null ? Field.GetValue(null) : Property?.GetValue(null))
                ?? throw new InvalidOperationException("Can't read the game's UI screen size.");
            return new Rectangle(0, 0, Read(view, "Width"), Read(view, "Height"));
        }
    }

    private static int Read(object view, string name)
    {
        Type type = view.GetType();
        return Convert.ToInt32(type.GetProperty(name)?.GetValue(view) ?? type.GetField(name)!.GetValue(view));
    }
}
