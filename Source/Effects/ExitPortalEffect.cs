using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Particles;
using MonoGame.Extended.Particles.Data;
using MonoGame.Extended.Particles.Modifiers;
using MonoGame.Extended.Particles.Profiles;

namespace PrintToImpress.Effects;

internal sealed class ExitPortalEffect : IDisposable
{
    private const float RevealDuration = 0.35f;
    private const float TurnDuration = 4f;
    private const float EmberInterval = 0.10f;
    private const int FrameCount = 48;

    private readonly Texture2D _frames;
    private readonly Point _frameSize;
    private readonly Vector2[] _exitCenters;
    private readonly ParticleEmitter _openingBurst;
    private readonly ParticleEmitter _embers;
    private float _elapsed;
    private float _timeUntilEmbers;

    public ExitPortalEffect(Texture2D sprite, Texture2D pixel, Vector2[] exitCenters)
    {
        _frameSize = new Point(sprite.Width, sprite.Height);
        _frames = BuildRotationFrames(sprite);
        _exitCenters = exitCenters;

        var particleTexture = new Texture2DRegion(pixel);
        int capacity = 16 * Math.Max(1, exitCenters.Length);
        _openingBurst = new ParticleEmitter(capacity)
        {
            TextureRegion = particleTexture,
            Profile = Profile.Ring(4f, CircleRadiation.Out),
            LifeSpan = 0.36f,
            Parameters = new ParticleReleaseParameters
            {
                Quantity = new ParticleInt32Parameter(12, 16),
                Speed = new ParticleFloatParameter(20f, 34f),
                Color = new ParticleColorParameter(new Vector3(22f, 1f, 0.62f), new Vector3(53f, 1f, 0.86f)),
                Opacity = new ParticleFloatParameter(1f),
                Scale = new ParticleVector2Parameter(new Vector2(1f), new Vector2(1.75f)) { Uniform = true },
                Rotation = new ParticleFloatParameter(0f)
            },
            Modifiers = { new OpacityFastFadeModifier() }
        };

        _embers = new ParticleEmitter(capacity)
        {
            TextureRegion = particleTexture,
            Profile = Profile.Ring(8.5f, CircleRadiation.In),
            LifeSpan = 0.54f,
            Parameters = new ParticleReleaseParameters
            {
                Quantity = new ParticleInt32Parameter(2),
                Speed = new ParticleFloatParameter(15f, 17f),
                Color = new ParticleColorParameter(new Vector3(30f, 1f, 0.60f), new Vector3(52f, 1f, 0.77f)),
                Opacity = new ParticleFloatParameter(1f),
                Scale = new ParticleVector2Parameter(new Vector2(1.25f)),
                Rotation = new ParticleFloatParameter(0f)
            },
            Modifiers = { new OpacityFastFadeModifier() }
        };
    }

    public void Update(bool open, float elapsedSeconds)
    {
        _openingBurst.Update(elapsedSeconds);
        _embers.Update(elapsedSeconds);

        if (!open)
        {
            _elapsed = 0f;
            _timeUntilEmbers = 0f;
            return;
        }

        float previousElapsed = _elapsed;
        _elapsed += elapsedSeconds;
        if (_elapsed < RevealDuration)
            return;

        if (previousElapsed < RevealDuration)
            EmitAtExits(_openingBurst);

        _timeUntilEmbers -= _elapsed - Math.Max(previousElapsed, RevealDuration);
        if (_timeUntilEmbers <= 0f)
        {
            EmitAtExits(_embers);
            _timeUntilEmbers = EmberInterval + _timeUntilEmbers % EmberInterval;
        }

        if (_elapsed >= RevealDuration + TurnDuration)
            _elapsed = RevealDuration + (_elapsed - RevealDuration) % TurnDuration;
    }

    private void EmitAtExits(ParticleEmitter emitter)
    {
        foreach (var center in _exitCenters)
            emitter.Trigger(center);
    }

    public void Draw(SpriteBatch batch, Rectangle bounds)
    {
        if (_elapsed <= 0f)
            return;

        float reveal = Math.Min(1f, _elapsed / RevealDuration);
        float scale = MathHelper.SmoothStep(0f, 1f, reveal);
        int halfTile = bounds.Width / 2;
        int halfSize = Math.Max(1, (int)MathF.Round(scale * halfTile));
        int inset = halfTile - halfSize;
        bounds.Inflate(-inset, -inset);

        float turn = Math.Max(0f, _elapsed - RevealDuration) / TurnDuration;
        int frameIndex = (int)(turn * FrameCount) % FrameCount;
        var frame = new Rectangle(0, frameIndex * _frameSize.Y, _frameSize.X, _frameSize.Y);
        batch.Draw(_frames, bounds, frame, Color.White * reveal);
    }

    public void DrawParticles(SpriteBatch batch)
    {
        batch.Draw(_embers);
        batch.Draw(_openingBurst);
    }

    private static Texture2D BuildRotationFrames(Texture2D sprite)
    {
        int width = sprite.Width;
        int height = sprite.Height;
        var original = new Color[width * height];
        sprite.GetData(original);

        var pixels = new Color[original.Length * FrameCount];
        original.CopyTo(pixels, 0);
        var center = new Vector2((width - 1) / 2f, (height - 1) / 2f);
        float coreRadius = Math.Min(width, height) * 0.28f;
        float outerRadius = Math.Min(width, height) * 0.43f;

        for (int frame = 1; frame < FrameCount; frame++)
        {
            int frameStart = frame * original.Length;
            original.CopyTo(pixels, frameStart);
            var inverseRotation = Matrix.CreateRotationZ(-frame * MathHelper.TwoPi / FrameCount);
            for (int pixel = 0; pixel < original.Length; pixel++)
            {
                var offset = new Vector2(pixel % width, pixel / width) - center;
                // Taper the motion toward the rim and retain the sprite's original transparency.
                float blend = Math.Clamp((outerRadius - offset.Length()) / (outerRadius - coreRadius), 0f, 1f);
                if (blend == 0f || original[pixel].A == 0)
                    continue;

                var sample = Vector2.Transform(offset, inverseRotation) + center;
                int sampleX = Math.Clamp((int)MathF.Round(sample.X), 0, width - 1);
                int sampleY = Math.Clamp((int)MathF.Round(sample.Y), 0, height - 1);
                Color rotated = original[sampleY * width + sampleX];
                if (rotated.A == original[pixel].A)
                    pixels[frameStart + pixel] = Color.Lerp(original[pixel], rotated, blend);
            }
        }

        var frames = new Texture2D(sprite.GraphicsDevice, width, height * FrameCount);
        frames.SetData(pixels);
        return frames;
    }

    public void Dispose()
    {
        _openingBurst.Dispose();
        _embers.Dispose();
        _frames.Dispose();
    }
}
