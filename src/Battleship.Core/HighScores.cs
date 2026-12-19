using System.Text.Json;
using System.Text.Json.Serialization;

namespace Battleship.Core;

public sealed record HighScore(string Name, int Shots, Difficulty Difficulty, DateTime Date);

/// <summary>Top-N list of wins. Names are stored in upper case. Fewer shots ranks higher; ties go to the harder difficulty, then the earlier date.</summary>
public sealed class HighScoreTable
{
    public const int MaxEntries = 10;
    public const int MaxNameLength = 14;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly List<HighScore> _entries = [];

    public IReadOnlyList<HighScore> Entries => _entries;

    private static int Compare(HighScore a, HighScore b)
    {
        int c = a.Shots.CompareTo(b.Shots);
        if (c == 0) c = b.Difficulty.CompareTo(a.Difficulty);
        if (c == 0) c = a.Date.CompareTo(b.Date);
        return c;
    }

    public bool Qualifies(int shots, Difficulty difficulty) =>
        _entries.Count < MaxEntries || Compare(new HighScore("", shots, difficulty, DateTime.Now), _entries[^1]) < 0;

    /// <summary>Adds the score and returns its 0-based rank, or -1 if it didn't make the list.</summary>
    public int Add(HighScore score)
    {
        score = score with { Name = CleanName(score.Name) };
        _entries.Add(score);
        _entries.Sort(Compare);
        if (_entries.Count > MaxEntries) _entries.RemoveRange(MaxEntries, _entries.Count - MaxEntries);
        return _entries.IndexOf(score);
    }

    public static string CleanName(string name)
    {
        name = new string(name.Trim().Select(ToUpper).ToArray());
        if (name.Length > MaxNameLength) name = name[..MaxNameLength];
        return name.Length == 0 ? "ANONYMOUS" : name;
    }

    /// <summary>Upper-cases a character, unless its capital lies outside Latin-1 (the game fonts only cover that).</summary>
    public static char ToUpper(char c)
    {
        char upper = char.ToUpperInvariant(c);
        return upper <= 255 ? upper : c;
    }

    /// <summary>Loads the table; a missing or corrupt file gives an empty table.</summary>
    public static HighScoreTable Load(string path)
    {
        var table = new HighScoreTable();
        try
        {
            if (File.Exists(path))
            {
                var list = JsonSerializer.Deserialize<List<HighScore>>(File.ReadAllText(path), JsonOptions);
                if (list != null)
                    foreach (var s in list) table.Add(s);
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            // Start with an empty list rather than crash the game.
        }
        return table;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(_entries, JsonOptions));
    }
}

public static class Storage
{
    /// <summary>%LOCALAPPDATA%\Battleship — high scores and settings live here.</summary>
    public static string DataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Battleship");

    public static string HighScoresPath => Path.Combine(DataDirectory, "highscores.json");
    public static string SettingsPath => Path.Combine(DataDirectory, "settings.json");
}
