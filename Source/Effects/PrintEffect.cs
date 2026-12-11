using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Particles;
using MonoGame.Extended.Particles.Data;
using MonoGame.Extended.Particles.Modifiers;
using MonoGame.Extended.Particles.Profiles;
using Sprite = MonoGameLibrary.Graphics.Sprite;
using static PrintToImpress.Effects.FabricationLight;

namespace PrintToImpress.Effects;

internal sealed class PrintEffect : IDisposable
{
    private const int LayerCount = 8;
    private const float BuildDuration = 0.34f;
    private const float FinishDuration = 0.15f;
    private readonly ParticleEmitter _beamSparks;
    private readonly ParticleEmitter _completionBurst;
    private float _elapsed;

    public bool IsBuilding => _elapsed < BuildDuration;
    public bool IsAnimating => _elapsed < BuildDuration + FinishDuration;
    public bool IsFinished => !IsAnimating && _beamSparks.ActiveParticles == 0 && _completionBurst.ActiveParticles == 0;

    public PrintEffect(Texture2D pixel, RectangleF bounds, Color tint)
    {
        var particleTexture = new Texture2DRegion(pixel);
        _beamSparks = new ParticleEmitter(16)
        {
            TextureRegion = particleTexture,
            Profile = Profile.Line(Vector2.UnitX, bounds.Width, LineRadiation.PerpendicularUp),
            LifeSpan = 0.14f,
            Parameters = new ParticleReleaseParameters
            {
                Quantity = new ParticleInt32Parameter(2),
                Speed = new ParticleFloatParameter(16f, 34f),
                Color = ToParticleColor(BrightCyan),
                Opacity = new ParticleFloatParameter(1f),
                Scale = new ParticleVector2Parameter(new Vector2(1f), new Vector2(1.4f)) { Uniform = true },
                Rotation = new ParticleFloatParameter(0f)
            },
            Modifiers = { new OpacityFastFadeModifier() }
        };

        _completionBurst = new ParticleEmitter(14)
        {
            TextureRegion = particleTexture,
            Profile = Profile.Ring(bounds.Width * 0.6f, CircleRadiation.Out),
            LifeSpan = 0.24f,
            Parameters = new ParticleReleaseParameters
            {
                Quantity = new ParticleInt32Parameter(10, 14),
                Speed = new ParticleFloatParameter(20f, 35f),
                Color = ToParticleColor(tint),
                Opacity = new ParticleFloatParameter(1f),
                Scale = new ParticleVector2Parameter(new Vector2(1f), new Vector2(1.75f)) { Uniform = true },
                Rotation = new ParticleFloatParameter(0f)
            },
            Modifiers = { new OpacityFastFadeModifier() }
        };

        EmitBeamSparks(bounds, 0);
    }

    public void Update(float elapsedSeconds, RectangleF bounds)
    {
        _beamSparks.Update(elapsedSeconds);
        _completionBurst.Update(elapsedSeconds);

        float previousElapsed = _elapsed;
        _elapsed += elapsedSeconds;

        if (_elapsed < BuildDuration)
        {
            int layer = BuildLayerAt(_elapsed);
            if (layer != BuildLayerAt(previousElapsed))
                EmitBeamSparks(bounds, layer);
        }
        else if (previousElapsed < BuildDuration)
        {
            _completionBurst.Trigger(bounds.Center);
        }
    }

    private void EmitBeamSparks(RectangleF bounds, int layer) =>
        _beamSparks.Trigger(new Vector2(bounds.Center.X, BeamY(bounds, layer)));

    private static int BuildLayerAt(float elapsed) => (int)(elapsed / BuildDuration * LayerCount);

    private static float BeamY(RectangleF bounds, int layer) => bounds.Bottom - bounds.Height * (layer + 1) / LayerCount;

    public void Draw(SpriteBatch batch, Texture2D pixel, Sprite sprite, RectangleF bounds)
    {
        if (_elapsed < BuildDuration)
        {
            DrawLayers(batch, pixel, sprite, bounds, BuildLayerAt(_elapsed));
            return;
        }

        sprite.Draw(batch, new Vector2(bounds.Left, bounds.Top));
        if (IsAnimating)
            DrawFinish(batch, pixel, bounds, (_elapsed - BuildDuration) / FinishDuration);
    }

    public void DrawParticles(SpriteBatch batch)
    {
        batch.Draw(_beamSparks);
        batch.Draw(_completionBurst);
    }

    private static void DrawLayers(SpriteBatch batch, Texture2D pixel, Sprite sprite, RectangleF bounds, int layer)
    {
        float beamY = BeamY(bounds, layer);

        DrawRectangle(batch, pixel, bounds, Cyan * 0.13f);
        DrawRectangle(batch, pixel, new RectangleF(bounds.Left, bounds.Top, bounds.Width, 1), Cyan * 0.34f);
        DrawRectangle(batch, pixel, new RectangleF(bounds.Left, bounds.Bottom - 1, bounds.Width, 1), Cyan * 0.64f);

        int builtHeight = sprite.Region.Height * layer / LayerCount;
        float builtTop = bounds.Bottom - bounds.Height * layer / LayerCount;
        if (builtHeight > 0)
            sprite.DrawRows(batch, new Vector2(bounds.Left, bounds.Top), sprite.Region.Height - builtHeight, builtHeight, sprite.Color);

        for (int i = 0; i < LayerCount; i++)
        {
            float top = BeamY(bounds, i);
            Color guide = Cyan * (i <= layer ? 0.62f : 0.29f);
            DrawRectangle(batch, pixel, new RectangleF(bounds.Left - 2, top, 1, 1), guide);
            DrawRectangle(batch, pixel, new RectangleF(bounds.Right + 1, top, 1, 1), guide);
        }

        DrawRectangle(batch, pixel, new RectangleF(bounds.Left, beamY, bounds.Width, builtTop - beamY), Cyan * 0.35f);
        DrawBeam(batch, pixel, bounds, beamY);
    }

    private static void DrawFinish(SpriteBatch batch, Texture2D pixel, RectangleF bounds, float progress)
    {
        float fade = 1f - progress;
        DrawRectangle(batch, pixel, bounds, BrightCyan * (0.70f * fade * fade));

        float spread = 1f + MathF.Round((1f - fade * fade) * 5f);
        float length = bounds.Width + spread * 2f;
        var color = Cyan * fade;
        DrawRectangle(batch, pixel, new RectangleF(bounds.Left - spread, bounds.Top - spread, length, 1), color);
        DrawRectangle(batch, pixel, new RectangleF(bounds.Left - spread, bounds.Bottom - 1 + spread, length, 1), color);
    }

    public void Dispose()
    {
        _beamSparks.Dispose();
        _completionBurst.Dispose();
    }
}
