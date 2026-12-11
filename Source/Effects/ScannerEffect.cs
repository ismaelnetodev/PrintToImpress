using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Particles;
using MonoGame.Extended.Particles.Data;
using MonoGame.Extended.Particles.Modifiers;
using MonoGame.Extended.Particles.Profiles;
using PrintToImpress.Entities;
using static PrintToImpress.Effects.FabricationLight;

namespace PrintToImpress.Effects;

internal sealed class ScannerEffect : IDisposable
{
    private const float SweepDuration = 0.27f;
    private const float ConfirmDuration = 0.18f;
    private static readonly Color CasingShade = new(12, 23, 36);
    private readonly int _tileSize;
    private readonly ParticleEmitter _confirmationBurst;
    private CopyableObject _source;
    private float _elapsed;

    public bool HasParticles => _confirmationBurst.ActiveParticles > 0;

    public ScannerEffect(Texture2D pixel, int tileSize)
    {
        _tileSize = tileSize;
        _confirmationBurst = new ParticleEmitter(14)
        {
            TextureRegion = new Texture2DRegion(pixel),
            Profile = Profile.Ring(tileSize * 0.62f, CircleRadiation.Out),
            LifeSpan = 0.20f,
            Parameters = new ParticleReleaseParameters
            {
                Quantity = new ParticleInt32Parameter(10, 14),
                Speed = new ParticleFloatParameter(24f, 37f),
                Color = ToParticleColor(Cyan),
                Opacity = new ParticleFloatParameter(1f),
                Scale = new ParticleVector2Parameter(new Vector2(1f), new Vector2(1.6f)) { Uniform = true },
                Rotation = new ParticleFloatParameter(0f)
            },
            Modifiers = { new OpacityFastFadeModifier() }
        };
    }

    public void Start(CopyableObject source)
    {
        _source = source;
        _elapsed = 0f;
    }

    public void Update(float elapsedSeconds)
    {
        _confirmationBurst.Update(elapsedSeconds);
        if (_source == null)
            return;

        float previousElapsed = _elapsed;
        _elapsed += elapsedSeconds;
        if (previousElapsed < SweepDuration && _elapsed >= SweepDuration)
            _confirmationBurst.Trigger(_source.GetBounds(_tileSize).Center);

        if (_elapsed >= SweepDuration + ConfirmDuration)
            _source = null;
    }

    public bool IsScanning(CopyableObject source) => _source == source;

    public void StopScanning(CopyableObject source)
    {
        if (_source == source)
            _source = null;
    }

    public void Draw(SpriteBatch batch, Texture2D pixel)
    {
        if (_source == null)
            return;

        var bounds = _source.GetBounds(_tileSize);
        if (_elapsed < SweepDuration)
            DrawSweep(batch, pixel, bounds, _elapsed / SweepDuration);
        else
            DrawConfirmation(batch, pixel, bounds, (_elapsed - SweepDuration) / ConfirmDuration);
    }

    public void DrawParticles(SpriteBatch batch) => batch.Draw(_confirmationBurst);

    private static void DrawSweep(SpriteBatch batch, Texture2D pixel, RectangleF bounds, float progress)
    {
        float beamY = bounds.Top + MathF.Round(progress * (bounds.Height - 1));
        DrawRectangle(batch, pixel, bounds, CasingShade * 0.48f);
        var scanned = new RectangleF(bounds.Left, bounds.Top, bounds.Width, beamY - bounds.Top + 1);
        DrawRectangle(batch, pixel, scanned, Cyan * 0.24f);

        float trailTop = Math.Max(bounds.Top, beamY - 4);
        DrawRectangle(batch, pixel, new RectangleF(bounds.Left, trailTop, bounds.Width, beamY - trailTop + 1), Cyan * 0.26f);
        DrawBeam(batch, pixel, bounds, beamY);

        DrawBrackets(batch, pixel, bounds, 2f, Cyan * 0.85f);
    }

    private static void DrawConfirmation(SpriteBatch batch, Texture2D pixel, RectangleF bounds, float progress)
    {
        float fade = 1f - progress;
        float expansion = 1f - fade * fade;
        DrawRectangle(batch, pixel, bounds, Cyan * (0.45f * fade));
        DrawRectangle(batch, pixel, bounds, BrightCyan * (0.75f * fade * fade));

        float spread = 2f + MathF.Round(expansion * 5f);
        DrawBrackets(batch, pixel, bounds, spread, Cyan * fade);
    }

    private static void DrawBrackets(SpriteBatch batch, Texture2D pixel, RectangleF bounds, float spread, Color color)
    {
        const int length = 4;
        float top = bounds.Top - spread;
        float bottom = bounds.Bottom + spread;
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? bounds.Left - spread : bounds.Right + spread - 1;
            float horizontalStart = side == 0 ? x : x - length + 1;
            DrawRectangle(batch, pixel, new RectangleF(horizontalStart, top, length, 1), color);
            DrawRectangle(batch, pixel, new RectangleF(horizontalStart, bottom - 1, length, 1), color);
            DrawRectangle(batch, pixel, new RectangleF(x, top + 1, 1, length - 1), color);
            DrawRectangle(batch, pixel, new RectangleF(x, bottom - length, 1, length - 1), color);
        }
    }

    public void Dispose() => _confirmationBurst.Dispose();
}
