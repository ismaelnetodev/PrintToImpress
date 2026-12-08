using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace MonoGameLibrary.Input;

public class InputManager
{
    /// <summary>
    /// Gets the state information of keyboard input.
    /// </summary>
    public KeyboardInfo Keyboard { get; private set; }

    /// <summary>
    /// Gets the state information of mouse input.
    /// </summary>
    public MouseInfo Mouse { get; private set; }

    /// <summary>
    /// Gets the state information of a gamepad.
    /// </summary>
    public GamePadInfo[] GamePads { get; private set; }

    public GamePadInfo ActiveGamePad { get; private set; }
    public bool UsingGamePad { get; private set; }

    /// <summary>
    /// Creates a new InputManager.
    /// </summary>
    /// <param name="game">The game this input manager belongs to.</param>
    public InputManager()
    {
        Keyboard = new KeyboardInfo();
        Mouse = new MouseInfo();

        GamePads = new GamePadInfo[4];
        for (int i = 0; i < 4; i++)
        {
            GamePads[i] = new GamePadInfo((PlayerIndex)i);
        }
        ActiveGamePad = GamePads[0];
    }

    /// <summary>
    /// Updates the state information for the keyboard, mouse, and gamepad inputs.
    /// </summary>
    /// <param name="gameTime">A snapshot of the timing values for the current frame.</param>
    public void Update(GameTime gameTime)
    {
        Keyboard.Update();
        Mouse.Update();

        for (int i = 0; i < 4; i++)
        {
            var pad = GamePads[i];
            pad.Update(gameTime);
            if (pad.IsConnected && HasGameplayInput(pad))
            {
                ActiveGamePad = pad;
                UsingGamePad = true;
            }
        }

        if (!ActiveGamePad.IsConnected ||
            (Keyboard.CurrentState != Keyboard.PreviousState && Keyboard.CurrentState.GetPressedKeyCount() > 0))
            UsingGamePad = false;
    }

    private static bool HasGameplayInput(GamePadInfo pad)
    {
        bool StickMoved(Vector2 current, Vector2 previous)
        {
            var direction = GamePadInfo.CardinalDirection(current);
            return direction != Point.Zero && direction != GamePadInfo.CardinalDirection(previous);
        }

        return pad.WasButtonJustPressed(Buttons.A) || pad.WasButtonJustPressed(Buttons.B) ||
               pad.WasButtonJustPressed(Buttons.DPadUp) || pad.WasButtonJustPressed(Buttons.DPadDown) ||
               pad.WasButtonJustPressed(Buttons.DPadLeft) || pad.WasButtonJustPressed(Buttons.DPadRight) ||
               pad.WasButtonJustPressed(Buttons.Start) ||
               StickMoved(pad.LeftThumbStick, pad.PreviousState.ThumbSticks.Left) ||
               StickMoved(pad.RightThumbStick, pad.PreviousState.ThumbSticks.Right);
    }
}
