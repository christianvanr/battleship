using Microsoft.Xna.Framework;
using Battleship.Core;

namespace Battleship.Game;

/// <summary>Draws the high score table inside a panel.</summary>
public static class HighScoreView
{
    private const int HeaderHeight = 40, RowHeight = 28;

    /// <summary>Panel height needed for a full table.</summary>
    public const int PanelHeight = HeaderHeight + HighScoreTable.MaxEntries * RowHeight + 16;

    public static void Draw(Gfx g, HighScoreTable table, Rectangle area, int highlight, float time)
    {
        g.FillRoundedRect(area, 14, Theme.Panel);
        int x = area.X + 24;
        int y = area.Y + 12;

        void Row(int top, Color color, string rank, string name, string shots, string level, string date)
        {
            g.Text(g.Small, rank, new Vector2(x + 24, top), color, Align.Right, shadow: false);
            g.Text(g.Small, name, new Vector2(x + 50, top), color, shadow: false);
            g.Text(g.Small, shots, new Vector2(x + 310, top), color, Align.Right, shadow: false);
            g.Text(g.Small, level, new Vector2(x + 350, top), color, shadow: false);
            g.Text(g.Small, date, new Vector2(area.Right - 24, top), color, Align.Right, shadow: false);
        }

        Row(y, Theme.TextDim, "#", "Name", "Shots", "Level", "Date");
        g.FillRect(new Rectangle(area.X + 16, y + 30, area.Width - 32, 1), Theme.Grid);

        if (table.Entries.Count == 0)
        {
            g.Text(g.Small, "No high scores yet. Win a game to get on the board!",
                new Vector2(area.Center.X, y + HeaderHeight + 20), Theme.TextDim, Align.Center, shadow: false);
            return;
        }

        for (int i = 0; i < table.Entries.Count; i++)
        {
            var e = table.Entries[i];
            int top = y + HeaderHeight + i * RowHeight;
            if (i == highlight)
            {
                float pulse = 0.25f + 0.15f * MathF.Sin(time * 5);
                g.FillRect(new Rectangle(area.X + 12, top - 4, area.Width - 24, RowHeight), Theme.Accent * pulse);
            }
            var color = i == highlight ? Theme.Accent : i == 0 ? Theme.Text : Theme.Text * 0.9f;
            Row(top, color, $"{i + 1}.", e.Name, e.Shots.ToString(), e.Difficulty.ToString(), e.Date.ToString("dd-MM-yyyy"));
        }
    }
}
