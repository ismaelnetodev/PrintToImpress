using System;
using Gum;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary;
using MonoGameLibrary.Input;
using Microsoft.Xna.Framework.Content;
using RenderingLibrary.Graphics;

namespace PrintToImpress.UI;

internal sealed class MenuPanel : IDisposable
{
    private readonly ContainerRuntime _root = new();
    private readonly NineSliceRuntime[] _buttons;
    private readonly TextRuntime[] _labels;
    private TextRuntime _title;
    private NineSliceRuntime _panel;
    private int _selected;
    private Point _size;

    private readonly (string Label, Action Activate)[] _options;

    public MenuPanel(ContentManager content, string title, params (string Label, Action Activate)[] options)
    {
        _options = options;
        _buttons = new NineSliceRuntime[options.Length];
        _labels = new TextRuntime[options.Length];
        var font = UiStyle.LoadFont(content);
        var panelTexture = content.Load<Texture2D>("UI/control-panel");
        var buttonTexture = content.Load<Texture2D>("UI/device-label");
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
        _title = Label(title);
        for (int i = 0; i < _buttons.Length; i++)
        {
            _buttons[i] = Frame(buttonTexture);
            _labels[i] = Label(options[i].Label);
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

    public void Update()
    {
        var keyboard = Core.Input.Keyboard;
        var pad = Core.Input.ActiveGamePad;
        int y = GamePadInfo.CardinalDirection(pad.LeftThumbStick).Y;
        int previousY = GamePadInfo.CardinalDirection(pad.PreviousState.ThumbSticks.Left).Y;
        if (keyboard.WasKeyJustPressed(Keys.Up) || keyboard.WasKeyJustPressed(Keys.W) ||
            pad.WasButtonJustPressed(Buttons.DPadUp) || (y == -1 && previousY != y))
            Select(Math.Max(0, _selected - 1));
        else if (keyboard.WasKeyJustPressed(Keys.Down) || keyboard.WasKeyJustPressed(Keys.S) ||
                 pad.WasButtonJustPressed(Buttons.DPadDown) || (y == 1 && previousY != y))
            Select(Math.Min(_options.Length - 1, _selected + 1));

        if (keyboard.WasKeyJustPressed(Keys.Enter) || pad.WasButtonJustPressed(Buttons.A))
            _options[_selected].Activate();
    }

    public void Draw()
    {
        Core.GraphicsDevice.Clear(new Color(17, 22, 33));
        var view = Core.GraphicsDevice.Viewport;
        var size = new Point(view.Width, view.Height);
        if (_size != size)
        {
            _size = size;
            float panelHeight = 76 + 41 * _options.Length;
            float scale = Math.Min(3f, Math.Min(size.X / 276f, size.Y / (panelHeight + 36)));
            float width = 252 * scale;
            float height = panelHeight * scale;
            UiStyle.Place(_root, (size.X - width) / 2, (size.Y - height) / 2, width, height);
            UiStyle.Place(_panel, 0, 0, width, height);
            _panel.BorderScale = scale;
            _title.FontScale = scale * 1.4f;
            UiStyle.Place(_title, 0, 12 * scale, width, 45 * scale);
            for (int i = 0; i < _buttons.Length; i++)
            {
                float top = (63 + 41 * i) * scale;
                UiStyle.Place(_buttons[i], 18 * scale, top, 216 * scale, 32 * scale);
                UiStyle.Place(_labels[i], 18 * scale, top, 216 * scale, 30 * scale);
                _buttons[i].BorderScale = _labels[i].FontScale = scale;
            }
        }
        GumService.Default.Draw();
    }

    public void Dispose() => _root.Parent = null;
}
