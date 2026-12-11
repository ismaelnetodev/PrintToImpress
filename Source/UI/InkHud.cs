using System;
using System.Globalization;
using Gum;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using RenderingLibrary.Graphics;
using static PrintToImpress.UI.UiStyle;

namespace PrintToImpress.UI;

internal sealed class InkHud : IDisposable
{
    private readonly ContainerRuntime _root = new() { Visible = false };
    private readonly NineSliceRuntime _panel;
    private readonly SpriteRuntime _icon;
    private readonly TextRuntime _count;
    private readonly float _countWidth;
    private Point _size;

    public InkHud(ContentManager content, BitmapFont font, int amount)
    {
        _panel = new NineSliceRuntime
        {
            Parent = _root, Texture = content.Load<Texture2D>("UI/control-panel"),
            CustomFrameTextureCoordinateWidth = 4, Color = new Color(28, 40, 53)
        };
        _icon = new SpriteRuntime { Parent = _root, Texture = content.Load<Texture2D>("UI/ink-drop") };
        _count = new TextRuntime
        {
            Parent = _root, Typeface = font, Color = Color.White,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center
        };
        SetAmount(amount);
        _countWidth = Math.Max(20f, font.MeasureString(_count.Text, HorizontalMeasurementStyle.Full) + 2f);
        _root.Parent = GumService.Default.Root;
    }

    public void SetAmount(int amount) => _count.Text = amount.ToString(CultureInfo.InvariantCulture);

    public void Layout(Viewport view)
    {
        var size = new Point(view.Width, view.Height);
        if (_size != size)
        {
            _size = size;
            int scale = size.X >= 360 && size.Y >= 560 ? 2 : 1;
            float width = (28f + _countWidth) * scale;
            int height = 24 * scale;
            int margin = 8 * scale;
            Place(_root, Math.Max(0, size.X - width - margin), margin, width, height);
            Place(_panel, 0, 0, width, height);
            Place(_icon, 5 * scale, 4 * scale, 16 * scale, 16 * scale);
            Place(_count, 25 * scale, 0, _countWidth * scale, height);
            _panel.BorderScale = scale;
            _count.FontScale = scale;
        }
        _root.Visible = true;
    }

    public void Hide() => _root.Visible = false;

    public void Dispose() => _root.Parent = null;
}
