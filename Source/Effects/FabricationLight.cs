using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PrintToImpress.Effects;

internal static class FabricationLight
{
    public static readonly Color Cyan = new(58, 231, 255);
    public static readonly Color BrightCyan = new(223, 255, 255);

    public static void DrawBeam(SpriteBatch batch, Texture2D pixel, Rectangle bounds, int y)
    {
        int top = Math.Max(bounds.Top, y - 1);
        int bottom = Math.Min(bounds.Bottom, y + 2);
        batch.Draw(pixel, new Rectangle(bounds.Left - 1, top, bounds.Width + 2, bottom - top), Cyan * 0.64f);
        batch.Draw(pixel, new Rectangle(bounds.Left - 2, y, bounds.Width + 4, 1), BrightCyan);
    }
}
