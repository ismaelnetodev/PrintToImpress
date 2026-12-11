using System;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameLibrary.Audio;
using RenderingLibrary.Graphics;

namespace PrintToImpress.UI;

internal sealed class VolumeSlider
{
    public const float Height = 42f;
    private const int KeyboardStep = 5;
    private const int FrameCornerSize = 6;
    private static readonly Color AccentColor = new(88, 154, 249);
    private static readonly Color TextColor = new(222, 236, 250);
    private static readonly Color BorderColor = new(43, 66, 99);

    private readonly ContainerRuntime _parent;
    private readonly ContainerRuntime _root;
    private readonly AudioController _audio;
    private readonly NineSliceRuntime _frame;
    private readonly NineSliceRuntime _surface;
    private readonly RectangleRuntime _track;
    private readonly RectangleRuntime _fill;
    private readonly RectangleRuntime _thumb;
    private readonly TextRuntime _label;
    private readonly TextRuntime _percentage;
    private float _scale;

    private int Percent => (int)MathF.Round(_audio.MasterVolume * 100);

    public VolumeSlider(ContainerRuntime parent, BitmapFont font, AudioController audio, Texture2D frameTexture)
    {
        _parent = parent;
        _root = new ContainerRuntime { Parent = parent };
        _audio = audio;

        NineSliceRuntime RoundedRectangle(Color color) => new()
        {
            Parent = _root, Texture = frameTexture, CustomFrameTextureCoordinateWidth = FrameCornerSize, Color = color
        };
        RectangleRuntime Rectangle(Color color) => new()
        {
            Parent = _root, IsFilled = true, FillColor = color, StrokeWidth = 0
        };
        TextRuntime Label(string text, HorizontalAlignment alignment) => new()
        {
            Parent = _root, Typeface = font, Text = text, Color = TextColor,
            HorizontalAlignment = alignment, VerticalAlignment = VerticalAlignment.Center
        };

        _frame = RoundedRectangle(BorderColor);
        _surface = RoundedRectangle(new Color(18, 31, 50));
        _track = Rectangle(new Color(41, 62, 93));
        _fill = Rectangle(AccentColor);
        _thumb = Rectangle(TextColor);
        _label = Label("Volume", HorizontalAlignment.Left);
        _percentage = Label("", HorizontalAlignment.Right);
    }

    public void Layout(float x, float y, float width, float scale)
    {
        _scale = scale;
        UiStyle.Place(_root, x, y, width, Height * scale);
        UiStyle.Place(_frame, 0, 0, width, Height * scale);
        UiStyle.Place(_surface, scale, scale, width - 2 * scale, (Height - 2) * scale);
        _frame.BorderScale = scale;
        _surface.BorderScale = scale * (FrameCornerSize - 1f) / FrameCornerSize;
        _label.FontScale = _percentage.FontScale = scale;
        UiStyle.Place(_label, 10 * scale, 3 * scale, width - 20 * scale, 17 * scale);
        UiStyle.Place(_percentage, 10 * scale, 3 * scale, width - 20 * scale, 17 * scale);
        UiStyle.Place(_track, 12 * scale, 28 * scale, width - 24 * scale, 5 * scale);
        RefreshValue();
    }

    public void SetFocused(bool focused) => _frame.Color = focused ? AccentColor : BorderColor;

    public bool Contains(Point position)
    {
        float left = _parent.X + _root.X;
        float top = _parent.Y + _root.Y;
        return position.X >= left && position.X < left + _root.Width &&
               position.Y >= top + 19 * _scale && position.Y < top + _root.Height;
    }

    public void Adjust(int direction) => SetPercent(Percent + direction * KeyboardStep);

    public void SetFromPointer(int x)
    {
        if (_track.Width <= 0)
            return;

        float left = _parent.X + _root.X + _track.X;
        float fraction = Math.Clamp((x - left) / _track.Width, 0, 1);
        SetPercent((int)MathF.Round(fraction * 100));
    }

    private void SetPercent(int percent)
    {
        int value = Math.Clamp(percent, 0, 100);
        if (value == Percent)
            return;

        _audio.MasterVolume = value / 100f;
        RefreshValue();
    }

    private void RefreshValue()
    {
        _percentage.Text = $"{Percent}%";
        float fillWidth = _track.Width * _audio.MasterVolume;
        _fill.Visible = fillWidth > 0;
        UiStyle.Place(_fill, _track.X, _track.Y, fillWidth, _track.Height);
        UiStyle.Place(_thumb, _track.X + fillWidth - 4 * _scale, 23 * _scale, 8 * _scale, 15 * _scale);
    }
}
