using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace BuilderView;

/// <summary>
/// How far out the screen can go. The game draws the world into one picture as big as the screen divided by the zoom (see
/// Game1.SetWindowSize), and the graphics chip has a largest picture it can make. The game itself stops at 4096 pixels to be
/// safe. This asks the chip (OpenGL: MaxTextureSize) and also honours a size set in the config, so the limit is not just
/// guessed. If the chip can't be asked, the config value is used as it is.
/// </summary>
internal static class ZoomLimit
{
    private const int Margin = 128;   // the lighting layer adds 64 pixels around the picture
    private static int wanted = 8192;
    private static int? cap;

    public static string Note = "";

    public static void Configure(int pixels) => wanted = Math.Clamp(pixels, 4096, 16384);

    private static int? AskChip()
    {
        try
        {
            Assembly asm = typeof(GraphicsDevice).Assembly;
            Type? gl = asm.GetTypes().FirstOrDefault(t => t.Name == "GL" && t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Any(m => m.Name == "GetInteger"));
            Type? names = asm.GetTypes().FirstOrDefault(t => t.Name == "GetPName" && t.IsEnum);
            if (gl == null || names == null)
                return null;

            object name = Enum.Parse(names, "MaxTextureSize");
            foreach (MethodInfo method in gl.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(m => m.Name == "GetInteger"))
            {
                ParameterInfo[] p = method.GetParameters();
                if (p.Length != 2 || p[0].ParameterType != names)
                    continue;
                object?[] args = p[1].ParameterType == typeof(int[]) ? new object?[] { name, new int[1] } : new object?[] { name, 0 };
                method.Invoke(null, args);
                int value = args[1] is int[] list ? list[0] : (int)args[1]!;
                if (value > 0)
                    return value;
            }
        }
        catch (Exception ex)
        {
            Note = "could not ask the graphics chip: " + ex.GetType().Name + ". ";
        }
        return null;
    }

    private static int Cap()
    {
        if (cap is int known)
            return known;
        int? chip = AskChip();
        int size = chip is int c ? Math.Min(c, wanted) : wanted;
        Note += chip is int ? $"graphics chip largest picture {chip}, config {wanted}" : $"chip size unknown, using the config value {wanted}";
        cap = Math.Max(4096, size) - Margin;
        return cap.Value;
    }

    /// <summary>The smallest zoom allowed (0.3 = 30%).</summary>
    public static float Floor
    {
        get
        {
            var screen = Game1.clientBounds;
            float widest = Math.Max(screen.Width, screen.Height);
            return Math.Max(widest / Cap(), Look.MinZoom ?? 0f);
        }
    }
}
