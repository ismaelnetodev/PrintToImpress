using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Particles.Data;

namespace PrintToImpress.Effects;

internal static class FabricationLight
{
    public static readonly Color Cyan = new(58, 231, 255);
    public static readonly Color BrightCyan = new(223, 255, 255);

    public static ParticleColorParameter ToParticleColor(Color color)
    {
        var (hue, saturation, lightness) = HslColor.FromRgb(color);
        return new ParticleColorParameter(new Vector3(hue, saturation, lightness));
    }

    public static void DrawRectangle(SpriteBatch batch, Texture2D pixel, RectangleF bounds, Color color) =>
        batch.Draw(pixel, new Vector2(bounds.X, bounds.Y), null, color, 0f, Vector2.Zero,
            new Vector2(bounds.Width, bounds.Height), SpriteEffects.None, 0f);

    public static void DrawBeam(SpriteBatch batch, Texture2D pixel, RectangleF bounds, float y)
    {
        float top = Math.Max(bounds.Top, y - 1);
        float bottom = Math.Min(bounds.Bottom, y + 2);
        DrawRectangle(batch, pixel, new RectangleF(bounds.Left - 1, top, bounds.Width + 2, bottom - top), Cyan * 0.64f);
        DrawRectangle(batch, pixel, new RectangleF(bounds.Left - 2, y, bounds.Width + 4, 1), BrightCyan);
    }
}
