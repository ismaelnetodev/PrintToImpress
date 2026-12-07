using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary.Input;

namespace PrintToImpress.Entities;

public class Player
{
    private const float Speed = 80f; // World pixels per second.
    private bool _preferHorizontal;

    public Vector2 Position { get; private set; }

    public Player(Vector2 spawn)
    {
        Position = spawn;
    }

    public void Update(KeyboardInfo keyboard, float elapsedSeconds, int tileSize, Point mapSize, IReadOnlySet<Point> walls, IReadOnlyList<Box> boxes, Point stickDirection = default)
    {
        int x = (keyboard.IsKeyDown(Keys.D) ? 1 : 0) - (keyboard.IsKeyDown(Keys.A) ? 1 : 0);
        int y = (keyboard.IsKeyDown(Keys.S) ? 1 : 0) - (keyboard.IsKeyDown(Keys.W) ? 1 : 0);
        if (x == 0 && y == 0)
        {
            x = stickDirection.X;
            y = stickDirection.Y;
            if (x == 0 && y == 0)
                return;
        }

        if (keyboard.WasKeyJustPressed(Keys.A) || keyboard.WasKeyJustPressed(Keys.D))
            _preferHorizontal = true;
        else if (keyboard.WasKeyJustPressed(Keys.W) || keyboard.WasKeyJustPressed(Keys.S))
            _preferHorizontal = false;

        bool horizontal = x != 0 && (y == 0 || _preferHorizontal);
        int direction = horizontal ? x : y;
        float start = horizontal ? Position.X : Position.Y;
        float across = horizontal ? Position.Y : Position.X;
        int limit = (horizontal ? mapSize.X : mapSize.Y) - tileSize;
        float target = Math.Clamp(start + direction * Speed * elapsedSeconds, 0, limit);

        // Return the distance to contact along the moving axis.
        float GapTo(Point obstacle)
        {
            int side = horizontal ? obstacle.Y : obstacle.X;
            if (across >= side + tileSize || across + tileSize <= side)
                return float.PositiveInfinity;

            int edge = horizontal ? obstacle.X : obstacle.Y;
            float gap = direction > 0 ? edge - tileSize - start : start - (edge + tileSize);
            return gap >= 0 ? gap : float.PositiveInfinity;
        }

        float distance = Math.Abs(target - start);
        foreach (Point wall in walls)
            distance = Math.Min(distance, GapTo(wall));

        Box firstBox = null;
        float firstGap = distance;
        float secondGap = distance;
        foreach (var box in boxes)
        {
            float gap = GapTo(box.Position);
            if (gap < firstGap)
            {
                secondGap = firstGap;
                firstGap = gap;
                firstBox = box;
            }
            else
            {
                secondGap = Math.Min(secondGap, gap);
            }
        }

        if (firstBox != null)
        {
            var offset = horizontal ? new Point(direction * tileSize, 0) : new Point(0, direction * tileSize);
            if (secondGap > firstGap && CanPush(firstBox, offset, tileSize, mapSize, walls, boxes))
            {
                firstBox.MoveTo(firstBox.Position + offset);
                distance = Math.Min(firstGap + tileSize, secondGap);
            }
            else
            {
                distance = firstGap;
            }
        }

        target = start + direction * distance;
        Position = horizontal ? new Vector2(target, across) : new Vector2(across, target);
    }

    private static bool CanPush(Box moving, Point offset, int size, Point mapSize,
        IReadOnlySet<Point> walls, IReadOnlyList<Box> boxes)
    {
        var destination = new Rectangle(moving.Position + offset, new Point(size, size));
        if (!new Rectangle(Point.Zero, mapSize).Contains(destination))
            return false;

        foreach (var wall in walls)
            if (destination.Intersects(new Rectangle(wall, destination.Size)))
                return false;

        foreach (var box in boxes)
            if (box != moving && destination.Intersects(new Rectangle(box.Position, destination.Size)))
                return false;

        return true;
    }
}
