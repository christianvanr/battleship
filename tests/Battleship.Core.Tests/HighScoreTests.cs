using Battleship.Core;

namespace Battleship.Core.Tests;

public class HighScoreTests
{
    private static HighScore Score(string name, int shots, Difficulty d = Difficulty.Normal, int day = 1) =>
        new(name, shots, d, new DateTime(2026, 1, day));

    [Fact]
    public void Add_SortsByShotsThenHarderDifficultyThenEarlierDate()
    {
        var table = new HighScoreTable();
        table.Add(Score("c", 50));
        table.Add(Score("a", 40));
        table.Add(Score("easy", 45, Difficulty.Easy));
        table.Add(Score("hard", 45, Difficulty.Hard));
        table.Add(Score("late", 50, day: 5));

        Assert.Equal(["A", "HARD", "EASY", "C", "LATE"], table.Entries.Select(e => e.Name));
    }

    [Fact]
    public void Table_KeepsOnlyTopTen()
    {
        var table = new HighScoreTable();
        for (int i = 0; i < 12; i++) table.Add(Score($"p{i}", 30 + i));

        Assert.Equal(HighScoreTable.MaxEntries, table.Entries.Count);
        Assert.False(table.Qualifies(60, Difficulty.Hard));
        Assert.True(table.Qualifies(35, Difficulty.Easy));
        Assert.Equal(-1, table.Add(Score("slow", 99)));
        Assert.Equal(0, table.Add(Score("fast", 17)));
    }

    [Fact]
    public void EmptyTable_AlwaysQualifies() => Assert.True(new HighScoreTable().Qualifies(100, Difficulty.Easy));

    [Theory]
    [InlineData("  Ann  ", "ANN")]
    [InlineData("", "ANONYMOUS")]
    [InlineData("AVeryLongPlayerName123", "AVERYLONGPLAYE")]
    [InlineData("zoë", "ZOË")]
    public void CleanName_TrimsLimitsAndUpperCases(string input, string expected) =>
        Assert.Equal(expected, HighScoreTable.CleanName(input));

    [Fact]
    public void SaveAndLoad_RoundTrips()
    {
        var path = Path.Combine(Path.GetTempPath(), $"battleship-test-{Guid.NewGuid()}", "highscores.json");
        try
        {
            var table = new HighScoreTable();
            table.Add(Score("Zoë", 42, Difficulty.Hard));
            table.Save(path);

            var loaded = HighScoreTable.Load(path);
            Assert.Equal(table.Entries, loaded.Entries);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    [Fact]
    public void Load_MissingOrCorruptFile_GivesEmptyTable()
    {
        var path = Path.Combine(Path.GetTempPath(), $"battleship-test-{Guid.NewGuid()}.json");
        Assert.Empty(HighScoreTable.Load(path).Entries);
        File.WriteAllText(path, "{ not json");
        try { Assert.Empty(HighScoreTable.Load(path).Entries); }
        finally { File.Delete(path); }
    }
}
