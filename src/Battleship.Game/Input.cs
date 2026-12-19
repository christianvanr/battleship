using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Battleship.Game;

/// <summary>Edge-detected mouse/keyboard input (pressed this frame, not held) plus typed text.</summary>
public sealed class Input
{
    private MouseState _mouse, _prevMouse;
    private KeyboardState _keys, _prevKeys;
    private bool _active, _clickConsumed;
    private List<char> _pendingText = [];

    /// <summary>Window scale; mouse positions are mapped back to virtual coordinates.</summary>
    public float Scale { get; set; } = 1f;

    /// <summary>Printable characters typed since the previous frame.</summary>
    public IReadOnlyList<char> TypedText { get; private set; } = [];

    /// <summary>Called from Window.TextInput, which fires between frames.</summary>
    public void OnTextInput(char c)
    {
        // The fonts contain ASCII and Latin-1 letters only.
        if ((c >= 32 && c <= 126) || (c >= 160 && c <= 255))
            _pendingText.Add(c);
    }

    public void Update(bool windowActive)
    {
        _prevMouse = _mouse;
        _prevKeys = _keys;
        _mouse = Mouse.GetState();
        _keys = Keyboard.GetState();
        _active = windowActive;
        _clickConsumed = false;
        TypedText = _pendingText;
        _pendingText = [];
    }

    /// <summary>Mouse position in virtual (unscaled) coordinates.</summary>
    public Point MousePos => new((int)(_mouse.X / Scale), (int)(_mouse.Y / Scale));

    public bool LeftClicked => _active && !_clickConsumed
        && _mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;

    public bool RightClicked => _active && _mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released;

    public bool KeyPressed(Keys key) => _active && _keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key);

    /// <summary>Marks this frame's click as handled so the scene underneath doesn't react to it too.</summary>
    public void ConsumeClick() => _clickConsumed = true;
}
