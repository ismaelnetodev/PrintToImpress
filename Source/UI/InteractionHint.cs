using System;
using Gum;
using Gum.DataTypes;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using RenderingLibrary.Graphics;
using static PrintToImpress.UI.UiStyle;

namespace PrintToImpress.UI;

internal enum HintAction { Aim, Copy, Print }

internal readonly record struct InteractionPrompt(HintAction Action, RectangleF Target, Point Direction = default);

internal sealed class InteractionHint : IDisposable
{
    private const float IconSize = 26f;
    private readonly ContainerRuntime _root = new() { Visible = false };
    private readonly NineSliceRuntime _panel;
    private readonly RectangleRuntime _accent;
    private readonly SpriteRuntime _icon;
    private readonly SpriteRuntime _arrow;
    private readonly TextRuntime _label;
    private readonly ControlIcons _bindings;
    private readonly BitmapFont _font;

    public InteractionHint(ContentManager content, ControlIcons bindings, BitmapFont font)
    {
        _bindings = bindings;
        _font = font;
        _panel = new NineSliceRuntime
        {
            Parent = _root, Texture = content.Load<Texture2D>("UI/control-panel"),
            CustomFrameTextureCoordinateWidth = 4, Color = new Color(28, 40, 53)
        };
        _accent = new RectangleRuntime
        {
            Parent = _root, IsFilled = true, StrokeWidth = 0, FillColor = new Color(87, 217, 238)
        };
        _icon = bindings.CreateSprite(_root);
        _arrow = bindings.CreateSprite(_root);
        _label = new TextRuntime
        {
            Parent = _root, Typeface = font, Color = Color.White,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
            WidthUnits = DimensionUnitType.RelativeToChildren, Width = 0,
            HeightUnits = DimensionUnitType.Absolute
        };
        _root.Parent = GumService.Default.Root;
    }

    public void Layout(InteractionPrompt? prompt, RectangleF player, Matrix camera, Viewport view)
    {
        _root.Visible = false;
        if (prompt is not InteractionPrompt hint)
            return;

        var target = hint.Target;
        var topLeft = Vector2.Transform(target.TopLeft, camera);
        var bottomRight = Vector2.Transform(target.BottomRight, camera);
        if (bottomRight.X <= 0 || topLeft.X >= view.Width || bottomRight.Y <= 0 || topLeft.Y >= view.Height)
            return;

        bool aim = hint.Action == HintAction.Aim;
        bool showStick = aim && _bindings.UsingGamePad;
        _label.Text = hint.Action switch
        {
            HintAction.Aim => "Mirar",
            HintAction.Copy => "Copiar",
            _ => "Imprimir"
        };
        var icon = hint.Action switch
        {
            HintAction.Aim => showStick ? _bindings.Button(1) : ControlIcons.Arrow(hint.Direction),
            HintAction.Copy => _bindings.Button(2),
            _ => _bindings.Button(3)
        };
        ControlIcons.SetSource(_icon, icon);
        _arrow.Visible = showStick;
        if (showStick)
            ControlIcons.SetSource(_arrow, ControlIcons.Arrow(hint.Direction));

        const float margin = 6f;
        const float bindingLeft = 9f;
        const float iconGap = 2f;
        float bindingWidth = showStick ? 2f * IconSize + iconGap : IconSize;
        float labelLeft = bindingLeft + bindingWidth + 6f;
        float labelWidth = _font.MeasureString(_label.Text, HorizontalMeasurementStyle.Full);
        float naturalWidth = labelLeft + labelWidth + 10f;
        float scale = Math.Min(Math.Clamp(view.Height / 560f, 1.2f, 1.45f),
            Math.Max(1f, view.Width - 2f * margin) / naturalWidth);
        float width = naturalWidth * scale;
        float height = (IconSize + 6f) * scale;
        float centerX = (topLeft.X + bottomRight.X) / 2f;
        float x = Math.Clamp(centerX - width / 2f, margin, Math.Max(margin, view.Width - width - margin));
        float y = topLeft.Y - height - 6f * scale;
        var playerTop = Vector2.Transform(player.TopLeft, camera);
        var playerBottom = Vector2.Transform(player.BottomRight, camera);
        bool coversPlayer = x < playerBottom.X && x + width > playerTop.X &&
                            y < playerBottom.Y && y + height > playerTop.Y;
        float below = bottomRight.Y + 6f * scale;
        if (y < margin || (coversPlayer && below + height <= view.Height - margin))
            y = below;
        y = Math.Clamp(y, margin, Math.Max(margin, view.Height - height - margin));

        Place(_root, x, y, width, height);
        Place(_panel, 0, 0, width, height);
        Place(_accent, 4f * scale, (height - 15f * scale) / 2f, 1f, 15f * scale);
        Place(_icon, bindingLeft * scale, 3f * scale, IconSize * scale, IconSize * scale);
        Place(_arrow, (bindingLeft + IconSize + iconGap) * scale, 3f * scale, IconSize * scale, IconSize * scale);
        _label.X = MathF.Round(labelLeft * scale);
        _label.Height = MathF.Round(height);
        _label.FontScale = scale;
        _panel.BorderScale = scale;
        _root.Visible = true;
    }

    public void Hide() => _root.Visible = false;

    public void Dispose() => _root.Parent = null;
}
