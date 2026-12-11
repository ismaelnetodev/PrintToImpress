using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using static PrintToImpress.Effects.FabricationLight;

namespace PrintToImpress.Effects;

internal sealed class PowerTransferEffect(Vector2 source, float travelDuration = 0.36f)
{
    private const float ArrivalDuration = 0.34f;
    private float _elapsed;

    public bool HasArrived => _elapsed >= travelDuration;
    public bool IsFinished => _elapsed >= travelDuration + ArrivalDuration;

    public void Update(float elapsedSeconds) => _elapsed += elapsedSeconds;

    public void Draw(SpriteBatch batch, Texture2D pixel, RectangleF receiver)
    {
        float arrivalTime = Math.Max(0f, _elapsed - travelDuration);
        float trailFade = 1f - Math.Min(1f, arrivalTime / 0.14f);
        if (trailFade > 0f && source != receiver.Center)
        {
            var offset = receiver.Center - source;
            float distance = offset.Length();
            var direction = offset / distance;
            float inset = Math.Min(receiver.Width / 2f - 1f, distance / 4f);
            var start = source + direction * inset;
            var end = receiver.Center - direction * inset;
            var head = Vector2.Lerp(start, end, Math.Min(1f, _elapsed / travelDuration));
            var tail = head - direction * Math.Min(9f, Vector2.Distance(start, head));

            DrawSegment(batch, pixel, start, head, 4f, Cyan * (trailFade * 0.23f));
            DrawSegment(batch, pixel, start, head, 1f, Cyan * (trailFade * 0.55f));
            DrawSegment(batch, pixel, tail, head, 2f, BrightCyan * (trailFade * 0.85f));
            DrawRectangle(batch, pixel, new RectangleF(head.X - 1.5f, head.Y - 1.5f, 3f, 3f), BrightCyan * trailFade);
        }

        if (HasArrived && arrivalTime < ArrivalDuration)
            DrawArrival(batch, pixel, receiver, arrivalTime / ArrivalDuration);
    }

    public static void DrawPoweredReceiver(SpriteBatch batch, Texture2D pixel, RectangleF receiver)
    {
        float y = receiver.Center.Y - 2f;
        DrawRectangle(batch, pixel, new RectangleF(receiver.Left - 2f, y, 2f, 4f), Cyan * 0.85f);
        DrawRectangle(batch, pixel, new RectangleF(receiver.Right, y, 2f, 4f), Cyan * 0.85f);
    }

    private static void DrawArrival(SpriteBatch batch, Texture2D pixel, RectangleF receiver, float progress)
    {
        float spread = 1f + MathF.Round(progress * 5f);
        float left = receiver.Left - spread;
        float top = receiver.Top - spread;
        float width = receiver.Width + spread * 2f;
        float height = receiver.Height + spread * 2f;
        var tint = BrightCyan * (1f - progress);
        DrawRectangle(batch, pixel, new RectangleF(left, top, width, 1f), tint);
        DrawRectangle(batch, pixel, new RectangleF(left, top + height - 1f, width, 1f), tint);
        DrawRectangle(batch, pixel, new RectangleF(left, top + 1f, 1f, height - 2f), tint);
        DrawRectangle(batch, pixel, new RectangleF(left + width - 1f, top + 1f, 1f, height - 2f), tint);
    }

    private static void DrawSegment(SpriteBatch batch, Texture2D pixel, Vector2 start, Vector2 end, float width, Color tint)
    {
        var delta = end - start;
        batch.Draw(pixel, start, null, tint, MathF.Atan2(delta.Y, delta.X), new Vector2(0f, 0.5f),
            new Vector2(delta.Length(), width), SpriteEffects.None, 0f);
    }
}
