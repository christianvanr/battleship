namespace Battleship.Game.Scenes;

public abstract class Scene(BattleshipGame app)
{
    protected BattleshipGame App { get; } = app;
    protected Gfx G => App.Gfx;
    protected Input Input => App.Input;
    protected float Time => App.Time;

    public abstract void Update(float dt);
    public abstract void Draw();
}
