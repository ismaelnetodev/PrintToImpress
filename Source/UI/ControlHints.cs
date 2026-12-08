using System;
using static PrintToImpress.UI.UiStyle;
using Gum;
using Gum.GueDeriving;
using Gum.Managers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary.Input;
using RenderingLibrary.Graphics;

namespace PrintToImpress.UI;

internal sealed class ControlHints : IDisposable
{
    private static readonly string[] Actions = ["Mover", "Mirar", "Escanear", "Imprimir", "Pausar", "Zoom"];
    private static readonly string[] Devices = ["Teclado", "Xbox", "PlayStation", "Switch"];
    private readonly ContainerRuntime _root = new();
    private readonly NineSliceRuntime _panel;
    private readonly NineSliceRuntime _badge;
    private readonly TextRuntime _heading;
    private readonly TextRuntime _device;
    private readonly TextRuntime[] _labels = new TextRuntime[Actions.Length];
    private readonly SpriteRuntime[] _icons = new SpriteRuntime[Actions.Length];
    private readonly BitmapFont _font;
    private int _row;
    private int _layoutRow = -1;
    private Point _layoutSize;
    private GamePadInfo _displayedPad;

    public ControlHints(ContentManager content)
    {
        _font = UiStyle.LoadFont(content);
        _panel = Frame(content.Load<Texture2D>("UI/control-panel"), new Color(59, 75, 100));
        _badge = Frame(content.Load<Texture2D>("UI/device-label"), Color.White);
        _heading = Label("Controles", Color.White);
        _device = Label("", new Color(38, 44, 57));
        var atlas = content.Load<Texture2D>("UI/controls");
        for (int i = 0; i < Actions.Length; i++)
        {
            _icons[i] = new SpriteRuntime
            {
                Parent = _root, Texture = atlas, TextureAddress = TextureAddress.Custom,
                TextureLeft = i * 96 + 16, TextureWidth = 64, TextureHeight = 16
            };
            _labels[i] = Label(Actions[i], new Color(230, 237, 245));
        }
        _root.Parent = GumService.Default.Root;
    }

    private NineSliceRuntime Frame(Texture2D texture, Color tint) => new()
    {
        Parent = _root, Texture = texture, CustomFrameTextureCoordinateWidth = 4, Color = tint
    };

    private TextRuntime Label(string text, Color color) => new()
    {
        Parent = _root, Typeface = _font, Text = text, Color = color,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };

    public void Update(InputManager input)
    {
        if (!input.UsingGamePad)
        {
            _displayedPad = null;
            _row = 0;
        }
        else if (_displayedPad != input.ActiveGamePad)
        {
            _displayedPad = input.ActiveGamePad;
            var capabilities = GamePad.GetCapabilities(_displayedPad.PlayerIndex);
            _row = ControllerRow(capabilities.DisplayName, capabilities.Identifier);
        }
    }

    private static int ControllerRow(string name, string identifier)
    {
        string model = (name ?? "").ToLowerInvariant();
        string id = (identifier ?? "").ToLowerInvariant();
        if (model.Contains("playstation") || model.Contains("dualsense") || model.Contains("dualshock") ||
            model.Contains("ps4") || model.Contains("ps5") || model.Contains("sony") || id.StartsWith("4c05") ||
            id.StartsWith("054c") || id.Contains("4c050000"))
            return 2;
        if (model.Contains("nintendo") || model.Contains("switch") || model.Contains("joy-con") ||
            model.Contains("pro controller") || id.StartsWith("7e05") || id.StartsWith("057e") || id.Contains("7e050000"))
            return 3;
        return 1;
    }

    private static int Columns(Viewport view) => view.Width < 590 ? 3 : 6;

    private static float Scale(Viewport view) => Math.Min(2f,
        Math.Min(view.Width / (Columns(view) * 72f + 20), view.Height / (Columns(view) == 3 ? 320f : 210f)));

    public static int Height(Viewport view) =>
        (int)Math.Ceiling((Columns(view) == 3 ? 106 : 68) * Scale(view));

    public void Draw(Viewport view)
    {
        var size = new Point(view.Width, view.Height);
        if (_layoutSize != size || _layoutRow != _row)
        {
            _layoutSize = size;
            _layoutRow = _row;
            Layout(view);
        }
        GumService.Default.Draw();
    }

    private void Layout(Viewport view)
    {
        int columns = Columns(view);
        int count = _row == 0 ? 6 : 5;
        float scale = Scale(view);
        float width = Math.Min(view.Width - 12 * scale, 540 * scale);
        float height = Height(view) - 8 * scale;
        Place(_root, (view.Width - width) / 2, view.Height - height - 4 * scale, width, height);
        Place(_panel, 0, 0, width, height);
        _panel.BorderScale = _badge.BorderScale = scale;
        _heading.FontScale = _device.FontScale = scale;
        _heading.HorizontalAlignment = HorizontalAlignment.Left;
        Place(_heading, 10 * scale, 3 * scale, 110 * scale, 18 * scale);
        _device.Text = Devices[_row];
        float badgeWidth = 88 * scale;
        Place(_badge, width - badgeWidth - 8 * scale, 4 * scale, badgeWidth, 16 * scale);
        Place(_device, _badge.X, _badge.Y, badgeWidth, 16 * scale);
        for (int i = 0; i < Actions.Length; i++)
        {
            var icon = _icons[i];
            var label = _labels[i];
            icon.Visible = label.Visible = i < count;
            if (!icon.Visible) continue;
            int line = i / columns;
            int items = Math.Min(columns, count - line * columns);
            float cell = (width - 12 * scale) / items;
            float center = 6 * scale + (i % columns + 0.5f) * cell;
            float y = (23 + line * 38) * scale;
            icon.TextureTop = _row * 42 + 4;
            Place(icon, center - 32 * scale, y, 64 * scale, 16 * scale);
            label.FontScale = scale;
            Place(label, center - cell / 2, y + 17 * scale, cell, 17 * scale);
        }
    }

    public bool Visible { set => _root.Visible = value; }

    public void Dispose() => _root.Parent = null;
}
