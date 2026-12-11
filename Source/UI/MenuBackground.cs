using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PrintToImpress.UI;

internal sealed class MenuBackground : IDisposable
{
    private const int TileWidth = 128;
    private const int TileHeight = 176;
    private const int PulseWidth = 15;
    private const int PulseHeight = 116;
    private const double LoopSeconds = 12;
    private static readonly Color BackgroundColor = new(14, 24, 39);

    private readonly Texture2D _circuit;
    private readonly Texture2D _pulse;

    public MenuBackground(GraphicsDevice graphics)
    {
        _circuit = CreateTexture(graphics, TileWidth, TileHeight, CreateCircuitPixels());
        _pulse = CreateTexture(graphics, PulseWidth, PulseHeight, CreatePulsePixels());
    }

    public void Draw(SpriteBatch batch, TimeSpan gameTime)
    {
        var graphics = batch.GraphicsDevice;
        var view = graphics.Viewport;
        if (view.Width <= 0 || view.Height <= 0)
            return;

        graphics.Clear(BackgroundColor);
        float phase = (float)(gameTime.TotalSeconds % LoopSeconds / LoopSeconds);
        float scale = Math.Clamp(view.Height / 720f, 0.65f, 1.6f);
        int tileWidth = (int)MathF.Round(TileWidth * scale);
        int tileHeight = (int)MathF.Round(TileHeight * scale);
        int pulseWidth = (int)MathF.Round(PulseWidth * scale);
        int pulseHeight = (int)MathF.Round(PulseHeight * scale);
        int pulseSpacing = Math.Max(view.Height / 2 + pulseHeight / 2, 320);
        int center = view.Width / 2;
        int columnsPerSide = center / tileWidth + 1;

        batch.Begin(samplerState: SamplerState.PointClamp);
        for (int column = -columnsPerSide; column <= columnsPerSide; column++)
        {
            int x = center + column * tileWidth - tileWidth / 2;
            float distance = MathF.Abs(column * tileWidth) / Math.Max(1, center);
            float sideStrength = MathHelper.SmoothStep(0.28f, 1f, Math.Clamp(distance, 0f, 1f));
            bool alternate = (column & 1) != 0;

            int circuitOffset = ((int)(phase * tileHeight) + (alternate ? tileHeight / 2 : 0)) % tileHeight;
            var circuitTint = Color.White * sideStrength;
            for (int y = circuitOffset - tileHeight; y < view.Height; y += tileHeight)
                batch.Draw(_circuit, new Rectangle(x, y, tileWidth, tileHeight), circuitTint);

            int laneX = x + (alternate ? 94 : 24) * tileWidth / TileWidth;
            float lanePhase = phase * (alternate ? 3 : 2) + column * 0.381966f;
            int pulseOffset = (int)((lanePhase - MathF.Floor(lanePhase)) * pulseSpacing);
            var pulseTint = Color.White * (sideStrength * (alternate ? 0.78f : 1f));
            for (int y = pulseOffset - pulseSpacing; y < view.Height; y += pulseSpacing)
                batch.Draw(_pulse, new Rectangle(laneX - pulseWidth / 2, y, pulseWidth, pulseHeight), pulseTint);
        }
        batch.End();
    }

    private static Color[] CreateCircuitPixels()
    {
        var pixels = new Color[TileWidth * TileHeight];
        var rail = Color.FromNonPremultiplied(61, 108, 160, 63);
        var trace = Color.FromNonPremultiplied(74, 128, 183, 83);
        var node = Color.FromNonPremultiplied(77, 160, 195, 112);

        Path(rail, (24, 0), (24, 53), (34, 63), (34, 108), (24, 118), (24, 175));
        Path(rail, (94, 0), (94, 24), (85, 33), (85, 75), (94, 84), (94, 175));
        Path(trace, (16, 15), (16, 43));
        Path(trace, (16, 131), (16, 157));
        Path(trace, (102, 91), (102, 124));
        Path(trace, (102, 132), (102, 138));
        Path(rail, (34, 98), (48, 98), (56, 106), (68, 106));
        Path(rail, (94, 152), (79, 152), (71, 144), (61, 144));
        Path(trace, (46, 24), (54, 16), (63, 16), (71, 24), (71, 33), (63, 41), (54, 41), (46, 33), (46, 24));
        Path(trace, (54, 16), (54, 11));
        Path(trace, (67, 120), (73, 114), (79, 120), (73, 126), (67, 120));
        Path(node, (54, 28), (63, 28));
        Path(node, (68, 106), (71, 106));
        Path(node, (59, 144), (61, 144));
        Path(node, (94, 60), (94, 64));
        Path(rail, (108, 44), (112, 44));
        Path(rail, (110, 42), (110, 46));
        return pixels;

        void Path(Color color, params (int X, int Y)[] points)
        {
            // The circuit uses horizontal, vertical and 45-degree segments on a pixel grid.
            for (int i = 1; i < points.Length; i++)
            {
                var (x, y) = points[i - 1];
                var (endX, endY) = points[i];
                int stepX = Math.Sign(endX - x);
                int stepY = Math.Sign(endY - y);
                int length = Math.Max(Math.Abs(endX - x), Math.Abs(endY - y));
                for (int pixel = 0; pixel <= length; pixel++)
                    pixels[(y + pixel * stepY) * TileWidth + x + pixel * stepX] = color;
            }
        }
    }

    private static Color[] CreatePulsePixels()
    {
        var pixels = new Color[PulseWidth * PulseHeight];
        const int headY = 104;
        int center = PulseWidth / 2;
        for (int y = 0; y < PulseHeight; y++)
        {
            float trail = y <= headY
                ? MathF.Pow(y / (float)headY, 2.1f)
                : (PulseHeight - 1 - y) / (float)(PulseHeight - 1 - headY);
            for (int x = 0; x < PulseWidth; x++)
            {
                int distance = Math.Abs(x - center);
                float halo = (1f - distance / (float)center) * trail * 0.16f;
                float filament = Math.Max(0f, 1f - distance * 0.58f) * trail * 0.64f;
                int diamond = distance + Math.Abs(y - headY);
                float head = diamond <= 3 ? (4 - diamond) * 0.14f : 0f;
                int alpha = (int)(255f * Math.Max(halo + filament, head));
                pixels[y * PulseWidth + x] = Color.FromNonPremultiplied(115, 202, 233, alpha);
            }
        }

        return pixels;
    }

    private static Texture2D CreateTexture(GraphicsDevice graphics, int width, int height, Color[] pixels)
    {
        var texture = new Texture2D(graphics, width, height);
        texture.SetData(pixels);
        return texture;
    }

    public void Dispose()
    {
        _circuit.Dispose();
        _pulse.Dispose();
    }
}
