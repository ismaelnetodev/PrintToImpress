using System;
using Gum;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary;
using MonoGameLibrary.Input;
using MonoGameLibrary.Scenes;
using PrintToImpress.UI;
using RenderingLibrary.Graphics;

namespace PrintToImpress.Scenes;

internal sealed class MainMenuScene(Action play, Action quit) : Scene
{
    private readonly ContainerRuntime _root = new();
    private readonly NineSliceRuntime[] _buttons = new NineSliceRuntime[2];
    private readonly TextRuntime[] _labels = new TextRuntime[2];
    private TextRuntime _title;
    private NineSliceRuntime _panel;
    private int _selected;
    private Point _size;

    public override void LoadContent()
    {
        var font = UiStyle.LoadFont(Content);
        var panelTexture = Content.Load<Texture2D>("UI/control-panel");
        var buttonTexture = Content.Load<Texture2D>("UI/device-label");
        NineSliceRuntime Frame(Texture2D texture) => new()
        {
            Parent = _root, Texture = texture, CustomFrameTextureCoordinateWidth = 4
        };
        TextRuntime Label(string text) => new()
        {
            Parent = _root, Typeface = font, Text = text, Color = Color.White,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };

        _panel = Frame(panelTexture);
        _panel.Color = new Color(59, 75, 100);
        _title = Label("Print to Impress");
        for (int i = 0; i < _buttons.Length; i++)
        {
            _buttons[i] = Frame(buttonTexture);
            _labels[i] = Label(i == 0 ? "Jogar" : "Sair");
        }
        Select(0);
        _root.Parent = GumService.Default.Root;
    }

    private void Select(int index)
    {
        _selected = index;
        for (int i = 0; i < _buttons.Length; i++)
        {
            _buttons[i].Color = i == index ? new Color(255, 195, 87) : new Color(88, 102, 124);
            _labels[i].Color = i == index ? new Color(26, 30, 42) : Color.White;
        }
    }

    public override void Update(GameTime gameTime)
    {
        var keyboard = Core.Input.Keyboard;
        var pad = Core.Input.ActiveGamePad;
        int y = GamePadInfo.CardinalDirection(pad.LeftThumbStick).Y;
        int previousY = GamePadInfo.CardinalDirection(pad.PreviousState.ThumbSticks.Left).Y;
        if (keyboard.WasKeyJustPressed(Keys.Up) || keyboard.WasKeyJustPressed(Keys.W) ||
            pad.WasButtonJustPressed(Buttons.DPadUp) || (y == -1 && previousY != y))
            Select(0);
        else if (keyboard.WasKeyJustPressed(Keys.Down) || keyboard.WasKeyJustPressed(Keys.S) ||
                 pad.WasButtonJustPressed(Buttons.DPadDown) || (y == 1 && previousY != y))
            Select(1);

        if (keyboard.WasKeyJustPressed(Keys.Enter) || pad.WasButtonJustPressed(Buttons.A))
        {
            if (_selected == 0) play();
            else quit();
        }
    }

    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(new Color(17, 22, 33));
        var view = Core.GraphicsDevice.Viewport;
        var size = new Point(view.Width, view.Height);
        if (_size != size)
        {
            _size = size;
            float scale = Math.Min(3f, Math.Min(size.X / 276f, size.Y / 194f));
            float width = 252 * scale;
            float height = 158 * scale;
            UiStyle.Place(_root, (size.X - width) / 2, (size.Y - height) / 2, width, height);
            UiStyle.Place(_panel, 0, 0, width, height);
            _panel.BorderScale = scale;
            _title.FontScale = scale * 1.4f;
            UiStyle.Place(_title, 0, 12 * scale, width, 45 * scale);
            for (int i = 0; i < _buttons.Length; i++)
            {
                float top = (63 + 41 * i) * scale;
                UiStyle.Place(_buttons[i], 44 * scale, top, 164 * scale, 32 * scale);
                UiStyle.Place(_labels[i], 44 * scale, top, 164 * scale, 30 * scale);
                _buttons[i].BorderScale = _labels[i].FontScale = scale;
            }
        }
        GumService.Default.Draw();
    }

    public override void UnloadContent()
    {
        _root.Parent = null;
        base.UnloadContent();
    }
}
