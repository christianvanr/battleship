using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Battleship.Game.Scenes;

public sealed class HighScoresScene(BattleshipGame app) : Scene(app)
{
    private const int W = BattleshipGame.Width;
    private readonly Button _back = new(new Rectangle(W / 2 - 100, 570, 200, 50), "Back");

    public override void Update(float dt)
    {
        if (_back.Clicked(Input) || Input.KeyPressed(Keys.Escape) || Input.KeyPressed(Keys.Enter))
            App.SwitchTo(new MenuScene(App));
    }

    public override void Draw()
    {
        G.Begin();
        G.Text(G.Large, "HIGH SCORES", new Vector2(W / 2f, 40), Theme.Accent, Align.Center);
        G.Text(G.Small, "Fewest shots to sink the whole enemy fleet", new Vector2(W / 2f, 128), Theme.TextDim, Align.Center);
        HighScoreView.Draw(G, App.HighScores, new Rectangle(W / 2 - 300, 170, 600, HighScoreView.PanelHeight), -1, Time);
        _back.Draw(G, Input);
        G.End();
    }
}
