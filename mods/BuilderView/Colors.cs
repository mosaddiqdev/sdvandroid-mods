namespace BuilderView;

internal enum TimeLook { Auto, Day, Night }

internal enum SeasonLook { Auto, Spring, Summer, Fall, Winter }

internal enum WeatherLook { Auto, Sun, Rain, Snow }

/// <summary>What the player has asked to see. None of it changes the game's real time, season, weather or animals.</summary>
internal static class Look
{
    public static TimeLook Time = TimeLook.Auto;
    public static SeasonLook Season = SeasonLook.Auto;
    public static WeatherLook Weather = WeatherLook.Auto;
    public static bool KeepAnimalsInside;
    public static bool Grid;
    public static bool Camera;
    public static bool Clean;
    public static float? MinZoom;
}
