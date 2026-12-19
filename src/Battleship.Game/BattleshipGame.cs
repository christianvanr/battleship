using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Battleship.Core;
using Battleship.Game.Scenes;

namespace Battleship.Game;

// Base class is fully qualified: inside namespace Battleship.Game, "Game" resolves to the namespace.
public sealed class BattleshipGame : Microsoft.Xna.Framework.Game
{
    /// <summary>Virtual resolution that all scenes draw in.</summary>
    public const int Width = 1100;
    public const int Height = 650;

    /// <summary>Preferred window scale. The sprite fonts are built for exactly this scale (see Content/Fonts).</summary>
    public const float FontScale = 1.8f;

    private readonly GraphicsDeviceManager _graphics;
    private Scene _scene = null!;
    private Button _soundButton = null!, _musicButton = null!;

    public BattleshipGame()
    {
        Scale = FitScale();
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = (int)(Width * Scale),
            PreferredBackBufferHeight = (int)(Height * Scale),
            PreferMultiSampling = true,
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "Battleship";
        Window.TextInput += (_, e) => Input.OnTextInput(e.Character);
        Input.Scale = Scale;
    }

    /// <summary>Actual window scale: <see cref="FontScale"/>, or smaller when the screen can't fit it.</summary>
    public float Scale { get; }
    public Gfx Gfx { get; private set; } = null!;
    public Sfx Sfx { get; private set; } = null!;
    public Music Music { get; private set; } = null!;
    public Settings Settings { get; } = Settings.Load();
    public HighScoreTable HighScores { get; } = HighScoreTable.Load(Storage.HighScoresPath);
    public Input Input { get; } = new();
    public Random Rng { get; } = new();

    /// <summary>Seconds since start; drives water and flicker animations.</summary>
    public float Time { get; private set; }

    public void SwitchTo(Scene scene) => _scene = scene;

    private static float FitScale()
    {
        try
        {
            var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            // Leave room for the title bar and taskbar.
            float fit = MathF.Min((mode.Width - 40f) / Width, (mode.Height - 120f) / Height);
            return Math.Clamp(fit, 0.75f, FontScale);
        }
        catch (Exception)
        {
            return 1f;
        }
    }

    protected override void LoadContent()
    {
        Gfx = new Gfx(GraphicsDevice, Content, Scale, FontScale);
        Sfx = new Sfx { Enabled = Settings.Sound };
        Music = new Music { Enabled = Settings.Music };

        var small = Gfx.Small;
        _soundButton = new Button(new Rectangle(Width - 262, 8, 124, 32), "", font: small);
        _musicButton = new Button(new Rectangle(Width - 132, 8, 124, 32), "", font: small);
        _scene = new MenuScene(this);
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Input.Update(IsActive);
        Time += dt;

        if (_soundButton.Clicked(Input))
        {
            Settings.Sound = Sfx.Enabled = !Settings.Sound;
            Settings.Save();
            Input.ConsumeClick();
        }
        if (_musicButton.Clicked(Input))
        {
            Settings.Music = Music.Enabled = !Settings.Music;
            Settings.Save();
            Input.ConsumeClick();
        }

        _scene.Update(dt);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Theme.Background);
        _scene.Draw();

        _soundButton.Text = Settings.Sound ? "Sound: On" : "Sound: Off";
        _musicButton.Text = Settings.Music ? "Music: On" : "Music: Off";
        Gfx.Begin();
        _soundButton.Draw(Gfx, Input, dimmed: !Settings.Sound);
        _musicButton.Draw(Gfx, Input, dimmed: !Settings.Music);
        Gfx.End();

        base.Draw(gameTime);
    }
}
