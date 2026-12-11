using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameLibrary.Graphics;

namespace PrintToImpress.Effects;

internal static class HologramEffect
{
    private const double SweepPeriod = 1.05;

    public static void Draw(SpriteBatch batch, Sprite sprite, Point position, TimeSpan time)
    {
        var anchor = position.ToVector2();
        int height = sprite.Region.Height;
        int sweepRow = (int)(time.TotalSeconds % SweepPeriod / SweepPeriod * height);

        for (int row = 0; row < height; row++)
        {
            float opacity = row == sweepRow ? 0.78f : row % 3 == 2 ? 0.34f : 0.56f;
            sprite.DrawRows(batch, anchor, row, 1, FabricationLight.BrightCyan * opacity);
        }
    }
}
