using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FarmDiary;

/// <summary>Dates, file names and "is a photo due?". Knows nothing about the game, so it can be tested on its own.</summary>
internal static class Diary
{
    private const int DaysPerSeason = 28, DaysPerYear = DaysPerSeason * 4;
    private static readonly string[] Seasons = { "Spring", "Summer", "Fall", "Winter" };

    public static readonly string[] Frequencies = { "Daily", "Weekly", "Every 2 weeks", "Every season" };

    private static int Length(string frequency) => frequency switch
    {
        "Weekly" => 7,
        "Every 2 weeks" => 14,
        "Every season" => DaysPerSeason,
        _ => 1
    };

    /// <summary>Days since the first day of year 1, which is 0.</summary>
    public static int Day(int year, int season, int dayOfMonth) => (year - 1) * DaysPerYear + season * DaysPerSeason + dayOfMonth - 1;

    /// <summary>A name which sorts by date, like "Y01-1-Spring-05".</summary>
    public static string FileName(int year, int season, int dayOfMonth) => $"Y{year:00}-{season + 1}-{Seasons[season]}-{dayOfMonth:00}";

    /// <summary>The day a photo was taken, from its file name, or null if it isn't one of ours.</summary>
    public static int? DayOf(string fileName)
    {
        Match match = Regex.Match(fileName, @"^Y(\d{2,4})-([1-4])-[A-Za-z]+-(\d{2})\.png$");
        return match.Success
            ? Day(int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value) - 1, int.Parse(match.Groups[3].Value))
            : null;
    }

    /// <summary>One photo per day, week etc. It's due if none exists yet for the one containing today.</summary>
    /// <param name="taken">The days photos are known to have been taken.</param>
    public static bool Due(string frequency, int today, IEnumerable<int> taken)
    {
        int length = Length(frequency);
        return !taken.Any(day => day / length == today / length);
    }

    /// <summary>A farm name which is safe in a folder name on Android.</summary>
    public static string SafeName(string name)
    {
        string clean = new string(name.Select(c => char.IsControl(c) || "\\/:*?\"<>|".IndexOf(c) >= 0 ? '_' : c).ToArray()).Trim(' ', '.');
        return clean.Length == 0 ? "Farm" : clean;
    }
}
