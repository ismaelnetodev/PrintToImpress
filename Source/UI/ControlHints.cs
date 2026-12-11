using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using RenderingLibrary.Graphics;
using static PrintToImpress.UI.UiStyle;

namespace PrintToImpress.UI;

internal sealed class ControlHints
{
    private const int RowHeight = 22;
    private static readonly (string Label, int Column)[] Commands =
    [
        ("Mover", 0), ("Mirar", 1), ("Copiar", 2), ("Imprimir", 3), ("Pausar", 4),
        ("Zoom", 5), ("Reiniciar fase", 4)
    ];

    private readonly ContainerRuntime _root;
    private readonly TextRuntime _heading;
    private readonly TextRuntime _device;
    private readonly TextRuntime _pauseKey;
    private readonly TextRuntime _directionalBinding;
    private readonly TextRuntime[] _labels = new TextRuntime[Commands.Length];
    private readonly SpriteRuntime[] _icons = new SpriteRuntime[Commands.Length];
    private readonly ControlIcons _bindings;
    public float Height => 26 + (_bindings.UsingGamePad ? 5 : Commands.Length) * RowHeight;

    public ControlHints(ContainerRuntime parent, BitmapFont font, ControlIcons bindings)
    {
        _bindings = bindings;
        _root = new ContainerRuntime { Parent = parent };
        TextRuntime Label(string text, Color color, HorizontalAlignment alignment) => new()
        {
            Parent = _root, Text = text, Color = color, Typeface = font,
            HorizontalAlignment = alignment, VerticalAlignment = VerticalAlignment.Center
        };

        _heading = Label("Controles", Color.White, HorizontalAlignment.Left);
        _device = Label("", new Color(188, 217, 233), HorizontalAlignment.Right);
        _pauseKey = Label("Esc", Color.White, HorizontalAlignment.Center);
        _directionalBinding = Label("Direcional", Color.White, HorizontalAlignment.Right);
        for (int i = 0; i < Commands.Length; i++)
        {
            _labels[i] = Label(Commands[i].Label, new Color(230, 237, 245), HorizontalAlignment.Left);
            _icons[i] = bindings.CreateSprite(_root);
        }
    }

    public void Layout(float x, float y, float width, float scale)
    {
        Place(_root, x, y, width, Height * scale);
        _heading.FontScale = 1.13f * scale;
        _device.FontScale = 0.78f * scale;
        _pauseKey.FontScale = scale;
        _directionalBinding.FontScale = 0.86f * scale;
        Place(_heading, 0, 0, width, 23 * scale);
        Place(_device, 0, 0, width, 23 * scale);
        for (int i = 0; i < Commands.Length; i++)
        {
            float top = (26 + i * RowHeight) * scale;
            _labels[i].FontScale = scale;
            Place(_labels[i], 0, top, width - 68 * scale, 18 * scale);
            if (i == 0 && _bindings.UsingGamePad)
                Place(_icons[i], width - 95 * scale, top, 16 * scale, 16 * scale);
            else if (i == 1 && !_bindings.UsingGamePad)
            {
                float arrowWidth = 4 * RowHeight * scale;
                Place(_icons[i], width - arrowWidth - 2 * scale, top, arrowWidth, RowHeight * scale);
            }
            else if (i is 2 or 3)
                Place(_icons[i], width - 45 * scale, top, RowHeight * scale, RowHeight * scale);
            else
                Place(_icons[i], width - 66 * scale, top, 64 * scale, 16 * scale);
        }
        Place(_pauseKey, width - 66 * scale, (26 + 4 * RowHeight) * scale, 64 * scale, 18 * scale);
        Place(_directionalBinding, width - 76 * scale, 26 * scale, 75 * scale, 18 * scale);
    }

    public void Update()
    {
        if (_device.Text == _bindings.Device)
            return;

        _device.Text = _bindings.Device;
        _pauseKey.Visible = !_bindings.UsingGamePad;
        _directionalBinding.Visible = _bindings.UsingGamePad;
        for (int i = 0; i < Commands.Length; i++)
        {
            bool visible = i < 5 || !_bindings.UsingGamePad;
            _labels[i].Visible = visible;
            _icons[i].Visible = visible && (i != 4 || _bindings.UsingGamePad);
            int column = Commands[i].Column;
            bool singleIcon = i is 2 or 3 || (i == 0 && _bindings.UsingGamePad);
            var glyph = singleIcon ? _bindings.Button(column) : _bindings.Group(column);
            ControlIcons.SetSource(_icons[i], glyph);
        }
    }
}
