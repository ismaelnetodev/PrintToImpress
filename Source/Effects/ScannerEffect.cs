using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PrintToImpress.Entities;
using static PrintToImpress.Effects.FabricationLight;

namespace PrintToImpress.Effects;

internal sealed class ScannerEffect
{
    private const float SweepDuration = 0.27f;
    private const float ConfirmDuration = 0.18f;
    private static readonly Color CasingShade = new(12, 23, 36);
    private static readonly Point[] SparkDirections =
    [
        new(-1, -1), new(1, -1), new(-1, 1), new(1, 1),
        new(-1, 0), new(1, 0), new(0, -1), new(0, 1)
    ];

    private Box _source;
    private float _elapsed;

    public void Start(Box source)
    {
        _source = source;
        _elapsed = 0f;
    }

    public void Update(float elapsedSeconds)
    {
        if (_source == null)
            return;

        _elapsed += elapsedSeconds;
        if (_elapsed >= SweepDuration + ConfirmDuration)
            _source = null;
    }

    public bool IsOver(Rectangle tile) =>
        _source != null && tile.Contains(_source.Position + new Point(tile.Width / 2, tile.Height / 2));

    public void Draw(SpriteBatch batch, Texture2D pixel, int tileSize)
    {
        if (_source == null)
            return;

        var bounds = new Rectangle(_source.Position, new Point(tileSize, tileSize));
        if (_elapsed < SweepDuration)
            DrawSweep(batch, pixel, bounds, _elapsed / SweepDuration);
        else
            DrawConfirmation(batch, pixel, bounds, (_elapsed - SweepDuration) / ConfirmDuration);
    }

    private static void DrawSweep(SpriteBatch batch, Texture2D pixel, Rectangle bounds, float progress)
    {
        int beamY = bounds.Top + (int)MathF.Round(progress * (bounds.Height - 1));
        batch.Draw(pixel, bounds, CasingShade * 0.48f);
        var scanned = new Rectangle(bounds.Left, bounds.Top, bounds.Width, beamY - bounds.Top + 1);
        batch.Draw(pixel, scanned, Cyan * 0.24f);

        int trailTop = Math.Max(bounds.Top, beamY - 4);
        batch.Draw(pixel, new Rectangle(bounds.Left, trailTop, bounds.Width, beamY - trailTop + 1), Cyan * 0.26f);
        DrawBeam(batch, pixel, bounds, beamY);

        bounds.Inflate(2, 2);
        DrawBrackets(batch, pixel, bounds, Cyan * 0.85f);
    }

    private static void DrawConfirmation(SpriteBatch batch, Texture2D pixel, Rectangle bounds, float progress)
    {
        float fade = 1f - progress;
        float expansion = 1f - fade * fade;
        batch.Draw(pixel, bounds, Cyan * (0.45f * fade));
        batch.Draw(pixel, bounds, BrightCyan * (0.75f * fade * fade));

        var frame = bounds;
        int spread = 2 + (int)MathF.Round(expansion * 5f);
        frame.Inflate(spread, spread);
        DrawBrackets(batch, pixel, frame, Cyan * fade);

        foreach (Point direction in SparkDirections)
        {
            bool diagonal = direction.X != 0 && direction.Y != 0;
            int distance = bounds.Width / 2 + 2 + (int)MathF.Round(expansion * (diagonal ? 4f : 8f));
            var position = bounds.Center + new Point(direction.X * distance, direction.Y * distance);
            batch.Draw(pixel, new Rectangle(position.X, position.Y, 1, 1), BrightCyan * fade);
        }
    }

    private static void DrawBrackets(SpriteBatch batch, Texture2D pixel, Rectangle frame, Color color)
    {
        const int length = 4;
        for (int side = 0; side < 2; side++)
        {
            int x = side == 0 ? frame.Left : frame.Right - 1;
            int horizontalStart = side == 0 ? x : x - length + 1;
            batch.Draw(pixel, new Rectangle(horizontalStart, frame.Top, length, 1), color);
            batch.Draw(pixel, new Rectangle(horizontalStart, frame.Bottom - 1, length, 1), color);
            batch.Draw(pixel, new Rectangle(x, frame.Top + 1, 1, length - 1), color);
            batch.Draw(pixel, new Rectangle(x, frame.Bottom - length, 1, length - 1), color);
        }
    }
}
