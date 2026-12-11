using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGameLibrary.Graphics;

namespace PrintToImpress.Entities;

internal sealed class MagnetSprites : IDisposable
{
    private const int Size = 16;
    private static readonly Point[] Directions = [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];
    private readonly Dictionary<Point, Sprite> _sprites = new();
    private readonly Texture2D _texture;

    public MagnetSprites(Texture2D source)
    {
        if (source.Width != Size || source.Height != Size)
            throw new ArgumentException("The magnet sprite must be 16 × 16 pixels.", nameof(source));

        var sourcePixels = new Color[Size * Size];
        source.GetData(sourcePixels);
        int inactiveOffset = Size * Directions.Length;
        int atlasWidth = inactiveOffset + Size;
        var pixels = new Color[atlasWidth * Size];
        _texture = new Texture2D(source.GraphicsDevice, atlasWidth, Size);

        // The source faces up. Each next frame rotates its pixels a quarter turn clockwise.
        for (int turns = 0; turns < Directions.Length; turns++)
        {
            int offset = turns * Size;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var destination = Rotate(x, y, turns);
                    pixels[destination.Y * atlasWidth + offset + destination.X] = sourcePixels[y * Size + x];
                }
            }

            _sprites.Add(Directions[turns], new Sprite(new TextureRegion(_texture, offset, 0, Size, Size)));
        }

        // Closing the opening gives map magnets without a valid direction a neutral silhouette.
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                var upper = sourcePixels[y * Size + x];
                var lower = sourcePixels[(Size - 1 - y) * Size + x];
                var color = upper.A == 0 ? lower : upper;
                int gray = (color.R + color.G + color.B) / 3;
                pixels[y * atlasWidth + inactiveOffset + x] = new Color(gray, gray, gray, color.A);
            }
        }
        _sprites.Add(Point.Zero, new Sprite(new TextureRegion(_texture, inactiveOffset, 0, Size, Size)));

        _texture.SetData(pixels);
    }

    private static Point Rotate(int x, int y, int turns) => turns switch
    {
        0 => new Point(x, y),
        1 => new Point(Size - 1 - y, x),
        2 => new Point(Size - 1 - x, Size - 1 - y),
        _ => new Point(y, Size - 1 - x)
    };

    public Sprite Get(Point direction) => _sprites[direction];

    public void Dispose() => _texture.Dispose();
}
