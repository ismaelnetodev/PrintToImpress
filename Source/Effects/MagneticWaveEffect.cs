using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PrintToImpress.Effects;

internal static class MagneticWaveEffect
{
    private const float WaveSpeed = 48f;
    private const float WaveSpacing = 8f;
    private const float SparkSpeed = 60f;
    private const float SparkSpacing = 5f;
    private static readonly Color Glow = new(136, 112, 255);
    private static readonly Color Crest = new(225, 216, 255);
    private static readonly Color Spark = new(182, 194, 255);

    public static void Draw(SpriteBatch batch, Texture2D pixel, Vector2 opening, Vector2 direction,
        Vector2 objectEdge, float elapsed)
    {
        float length = Vector2.Dot(objectEdge - opening, direction);
        if (length <= 0f)
            return;

        float travelled = elapsed * WaveSpeed;
        float intensity = MathHelper.Lerp(0.58f, 1f, MathHelper.Clamp(elapsed / 0.35f, 0f, 1f));
        var across = new Vector2(-direction.Y, direction.X);

        DrawPixel(batch, pixel, opening - across, Glow * intensity);
        DrawPixel(batch, pixel, opening + across, Glow * intensity);
        float waveEnd = Math.Min(length, travelled);
        for (float distance = travelled % WaveSpacing; distance <= waveEnd; distance += WaveSpacing)
        {
            int halfWidth = 2 + (int)MathF.Round(Math.Min(4f, distance * 0.55f));
            var crest = opening + direction * distance;
            for (int column = -halfWidth; column <= halfWidth; column++)
            {
                float proportion = (float)column / halfWidth;
                float curve = MathF.Round(3f * proportion * proportion);
                var position = crest + across * column - direction * curve;
                float brightness = intensity * (1f - 0.48f * Math.Abs(proportion));
                DrawPixel(batch, pixel, position - direction, Glow * (brightness * 0.55f));
                DrawPixel(batch, pixel, position, Crest * brightness);
            }
        }

        float sparkTravel = elapsed * SparkSpeed;
        float sparkEnd = Math.Min(length, sparkTravel);
        for (float distance = sparkTravel % SparkSpacing; distance <= sparkEnd; distance += SparkSpacing)
        {
            int index = (int)MathF.Round((sparkTravel - distance) / SparkSpacing);
            float side = index % 2 == 0 ? -1f : 1f;
            float spread = Math.Min(8f, 2f + distance * 0.62f);
            float drift = side * spread + MathF.Sin(index * 2.4f);
            var position = opening + direction * distance + across * drift;
            float opacity = intensity * (0.92f - 0.50f * distance / length);
            DrawPixel(batch, pixel, position, Spark * opacity);
        }
    }

    private static void DrawPixel(SpriteBatch batch, Texture2D pixel, Vector2 position, Color color)
    {
        var bounds = new Rectangle((int)MathF.Floor(position.X), (int)MathF.Floor(position.Y), 1, 1);
        batch.Draw(pixel, bounds, color);
    }
}
