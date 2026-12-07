using System;
using Microsoft.Xna.Framework;

namespace PrintToImpress.Entities;

public sealed class Box(Point position, Color tint) : ICopyable<Box>
{
    public Point Position { get; private set; } = position;
    public Color Tint { get; } = tint;

    public void MoveTo(Point destination) => Position = destination;

    public Func<Point, Box> Scan()
    {
        Color tint = Tint;
        return position => new Box(position, tint);
    }
}
