using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static PrintToImpress.Effects.FabricationLight;

namespace PrintToImpress.Effects;

internal sealed class PrintEffect
{
    private const int LayerCount = 8;
    private const float BuildDuration = 0.34f;
    private const float FinishDuration = 0.15f;
    private static readonly Color LayerShade = new(23, 30, 45);
    private float _elapsed;

    public bool IsFinished => _elapsed >= BuildDuration + FinishDuration;

    public void Update(float elapsedSeconds) => _elapsed += elapsedSeconds;

    public void Draw(SpriteBatch batch, Texture2D pixel, Rectangle bounds, Color tint)
    {
        if (_elapsed < BuildDuration)
            DrawLayers(batch, pixel, bounds, tint, _elapsed / BuildDuration);
        else
            DrawFinish(batch, pixel, bounds, tint, (_elapsed - BuildDuration) / FinishDuration);
    }

    private static void DrawLayers(SpriteBatch batch, Texture2D pixel, Rectangle bounds, Color tint, float progress)
    {
        int layer = (int)(progress * LayerCount);
        int builtHeight = bounds.Height * layer / LayerCount;
        int builtTop = bounds.Bottom - builtHeight;
        int beamY = bounds.Bottom - bounds.Height * (layer + 1) / LayerCount;

        batch.Draw(pixel, bounds, Cyan * 0.13f);
        batch.Draw(pixel, new Rectangle(bounds.Left, bounds.Top, bounds.Width, 1), Cyan * 0.34f);
        batch.Draw(pixel, new Rectangle(bounds.Left, bounds.Bottom - 1, bounds.Width, 1), Cyan * 0.64f);

        Color stripe = Color.Lerp(tint, LayerShade, 0.25f);
        for (int i = 0; i < LayerCount; i++)
        {
            int top = bounds.Bottom - bounds.Height * (i + 1) / LayerCount;
            Color guide = Cyan * (i <= layer ? 0.62f : 0.29f);
            batch.Draw(pixel, new Rectangle(bounds.Left - 2, top, 1, 1), guide);
            batch.Draw(pixel, new Rectangle(bounds.Right + 1, top, 1, 1), guide);
            if (i < layer)
            {
                int bottom = bounds.Bottom - bounds.Height * i / LayerCount;
                batch.Draw(pixel, new Rectangle(bounds.Left, top, bounds.Width, bottom - top), tint);
                batch.Draw(pixel, new Rectangle(bounds.Left, top, bounds.Width, 1), stripe);
            }
        }

        batch.Draw(pixel, new Rectangle(bounds.Left, beamY, bounds.Width, builtTop - beamY),
            Color.Lerp(tint, Cyan, 0.65f));
        DrawBeam(batch, pixel, bounds, beamY);
    }

    private static void DrawFinish(SpriteBatch batch, Texture2D pixel, Rectangle bounds, Color tint, float progress)
    {
        float fade = 1f - progress;
        batch.Draw(pixel, bounds, tint);
        batch.Draw(pixel, bounds, BrightCyan * (0.70f * fade * fade));

        int spread = 1 + (int)MathF.Round((1f - fade * fade) * 5f);
        int length = bounds.Width + spread * 2;
        var color = Cyan * fade;
        batch.Draw(pixel, new Rectangle(bounds.Left - spread, bounds.Top - spread, length, 1), color);
        batch.Draw(pixel, new Rectangle(bounds.Left - spread, bounds.Bottom - 1 + spread, length, 1), color);
    }
}
