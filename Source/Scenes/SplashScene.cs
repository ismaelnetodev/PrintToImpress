using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameLibrary;
using MonoGameLibrary.Input;
using MonoGameLibrary.Scenes;

namespace PrintToImpress.Scenes;

internal sealed class SplashScene(Action finished) : Scene
{
    private const int FramesPerSecond = 60;
    private const int KeyframeInterval = 60;
    private const int CanvasWidth = 1280;
    private const int CanvasHeight = 720;
    private static readonly Rectangle FrameCrop = new(136, 180, 1008, 368);
    private static readonly Color Background = new(249, 245, 236);

    private readonly byte[] _pixels = new byte[FrameCrop.Width * FrameCrop.Height * 4];
    private readonly byte[] _delta = new byte[FrameCrop.Width * FrameCrop.Height * 4];
    private ZipArchive _frames;
    private Texture2D _texture;
    private TimeSpan? _startedAt;
    private int _loadedFrame = -1;

    public override void LoadContent()
    {
        _frames = new ZipArchive(TitleContainer.OpenStream(Path.Combine(Content.RootDirectory, "Splash/horizonte-studio.zip")));
        _texture = new Texture2D(Core.GraphicsDevice, FrameCrop.Width, FrameCrop.Height);
    }

    public override void Update(GameTime gameTime)
    {
        _startedAt ??= gameTime.TotalGameTime;
        double elapsed = (gameTime.TotalGameTime - _startedAt.Value).TotalSeconds;
        if (elapsed >= _frames.Entries.Count / (double)FramesPerSecond ||
            (Core.Instance.IsActive && WasSkipPressed()))
            finished();
    }

    private static bool WasSkipPressed()
    {
        var keyboard = Core.Input.Keyboard;
        foreach (var key in keyboard.CurrentState.GetPressedKeys())
        {
            if (keyboard.WasKeyJustPressed(key))
                return true;
        }

        var mouse = Core.Input.Mouse;
        return Core.GraphicsDevice.Viewport.Bounds.Contains(mouse.Position) &&
            (mouse.WasButtonJustPressed(MouseButton.Left) || mouse.WasButtonJustPressed(MouseButton.Middle) ||
             mouse.WasButtonJustPressed(MouseButton.Right) || mouse.WasButtonJustPressed(MouseButton.XButton1) ||
             mouse.WasButtonJustPressed(MouseButton.XButton2));
    }

    public override void Draw(GameTime gameTime)
    {
        double elapsed = (gameTime.TotalGameTime - _startedAt.GetValueOrDefault(gameTime.TotalGameTime)).TotalSeconds;
        int frame = Math.Min((int)(elapsed * FramesPerSecond), _frames.Entries.Count - 1);
        if (frame != _loadedFrame)
            LoadFrame(frame);

        var viewport = Core.GraphicsDevice.Viewport;
        float scale = Math.Min(viewport.Width / (float)CanvasWidth, viewport.Height / (float)CanvasHeight);
        float left = (viewport.Width - CanvasWidth * scale) / 2f;
        float top = (viewport.Height - CanvasHeight * scale) / 2f;
        Rectangle destination = new((int)MathF.Round(left + FrameCrop.X * scale),
            (int)MathF.Round(top + FrameCrop.Y * scale), (int)MathF.Round(FrameCrop.Width * scale),
            (int)MathF.Round(FrameCrop.Height * scale));

        Core.GraphicsDevice.Clear(Background);
        Core.SpriteBatch.Begin(blendState: BlendState.Opaque);
        Core.SpriteBatch.Draw(_texture, destination, Color.White);
        Core.SpriteBatch.End();
    }

    private void LoadFrame(int frame)
    {
        // Each second starts with a complete RGBA frame. The intervening entries store XOR differences.
        int keyframe = frame - frame % KeyframeInterval;
        for (int index = Math.Max(_loadedFrame + 1, keyframe); index <= frame; index++)
        {
            using var stream = _frames.Entries[index].Open();
            if (index == keyframe)
            {
                stream.ReadExactly(_pixels);
                continue;
            }

            stream.ReadExactly(_delta);
            var pixels = MemoryMarshal.Cast<byte, uint>(_pixels.AsSpan());
            var delta = MemoryMarshal.Cast<byte, uint>(_delta.AsSpan());
            for (int pixel = 0; pixel < pixels.Length; pixel++)
                pixels[pixel] ^= delta[pixel];
        }

        _texture.SetData(_pixels);
        _loadedFrame = frame;
    }

    public override void UnloadContent()
    {
        _texture?.Dispose();
        _frames?.Dispose();
        base.UnloadContent();
    }
}
