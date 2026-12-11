using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGameLibrary.Input;

namespace PrintToImpress.Entities;

public class Player
{
    private const float Speed = 80f; // World pixels per second.
    private const float BoxPushSpeedMultiplier = 0.55f;
    private const float PlayerCollisionInset = 0.5f; // 15 × 15 within a 16 × 16 tile.
    private const float BoxCollisionInset = 1f; // 14 × 14 within a 16 × 16 tile.
    private const float ContactTolerance = 0.0001f;
    private const float GapSideInset = 2f;
    private bool _preferHorizontal;

    public Vector2 Position { get; private set; }

    public Player(Vector2 spawn)
    {
        Position = spawn;
    }

    internal RectangleF GetCollisionBounds(int tileSize)
    {
        float size = tileSize - 2f * PlayerCollisionInset;
        return new RectangleF(Position.X + PlayerCollisionInset, Position.Y + PlayerCollisionInset, size, size);
    }

    private static float ObjectCollisionInset(CopyableObject obj) => obj is Box or IronBox ? BoxCollisionInset : 0f;

    private static bool IsSolid(CopyableObject obj) => obj is not (Magnet or IronBox { IsBridge: true });

    public void Update(KeyboardInfo keyboard, float elapsedSeconds, int tileSize, Point mapSize, IReadOnlySet<Point> walls, IReadOnlyList<Box> boxes, Point stickDirection = default)
        => Update(keyboard, elapsedSeconds, tileSize, mapSize, walls, boxes, Array.Empty<Point>(), stickDirection, out _);

    internal (Box Box, Point Tile)? Update(KeyboardInfo keyboard, float elapsedSeconds, int tileSize, Point mapSize,
        IReadOnlySet<Point> walls, IReadOnlyList<CopyableObject> objects, IReadOnlyCollection<Point> openGaps,
        Point stickDirection, out bool movedBox)
    {
        movedBox = false;
        int x = (keyboard.IsKeyDown(Keys.D) ? 1 : 0) - (keyboard.IsKeyDown(Keys.A) ? 1 : 0);
        int y = (keyboard.IsKeyDown(Keys.S) ? 1 : 0) - (keyboard.IsKeyDown(Keys.W) ? 1 : 0);
        if (x == 0 && y == 0)
        {
            x = stickDirection.X;
            y = stickDirection.Y;
            if (x == 0 && y == 0)
                return null;
        }

        if (keyboard.WasKeyJustPressed(Keys.A) || keyboard.WasKeyJustPressed(Keys.D))
            _preferHorizontal = true;
        else if (keyboard.WasKeyJustPressed(Keys.W) || keyboard.WasKeyJustPressed(Keys.S))
            _preferHorizontal = false;

        bool horizontal = x != 0 && (y == 0 || _preferHorizontal);
        int direction = horizontal ? x : y;
        int limit = (horizontal ? mapSize.X : mapSize.Y) - tileSize;

        float Along(Vector2 position) => horizontal ? position.X : position.Y;
        float Across(Vector2 position) => horizontal ? position.Y : position.X;
        Vector2 WithAxis(Vector2 position, float axis) =>
            horizontal ? new Vector2(axis, position.Y) : new Vector2(position.X, axis);

        float DistanceToBoundary(Vector2 position) =>
            direction > 0 ? limit - Along(position) : Along(position);

        float ContactPosition(Vector2 obstacle, float collisionInset) =>
            Along(obstacle) - direction * (tileSize - collisionInset);

        float GapTo(Vector2 moving, Vector2 obstacle, float collisionInset, float sideClearance = 0f)
        {
            float across = Across(moving);
            float side = Across(obstacle);
            float sideInset = collisionInset + sideClearance;
            if (across + sideInset >= side + tileSize - ContactTolerance ||
                across + tileSize - sideInset <= side + ContactTolerance)
                return float.PositiveInfinity;

            float gap = (ContactPosition(obstacle, collisionInset) - Along(moving)) * direction;
            // Lateral clearance allows a small overhang but still stops a turn into the gap.
            return gap >= -sideClearance - ContactTolerance ? Math.Max(0f, gap) : float.PositiveInfinity;
        }

        float walkDistance = Speed * elapsedSeconds;
        float distance = Math.Min(walkDistance, DistanceToBoundary(Position));
        foreach (Point wall in walls)
            distance = Math.Min(distance, GapTo(Position, wall.ToVector2(), PlayerCollisionInset));
        foreach (Point gap in openGaps)
            distance = Math.Min(distance, GapTo(Position, gap.ToVector2(), PlayerCollisionInset, sideClearance: GapSideInset));

        CopyableObject firstObject = null;
        float firstGap = distance;
        float secondGap = distance;
        foreach (var obj in objects)
        {
            if (!IsSolid(obj))
                continue;

            float gap = GapTo(Position, obj.Position, PlayerCollisionInset + ObjectCollisionInset(obj));
            if (gap < firstGap)
            {
                secondGap = firstGap;
                firstGap = gap;
                firstObject = obj;
            }
            else
            {
                secondGap = Math.Min(secondGap, gap);
            }
        }

        if (firstObject is not Box { IsPrintingBridge: false } firstBox)
        {
            Position = WithAxis(Position, Along(Position) + direction * firstGap);
            return null;
        }

        var boxPosition = firstBox.Position;
        // Apply the push speed to the time left after reaching the box.
        float pushDistance = (walkDistance - firstGap) * BoxPushSpeedMultiplier;
        pushDistance = Math.Min(pushDistance, secondGap - firstGap);
        pushDistance = Math.Min(pushDistance, DistanceToBoundary(boxPosition));
        foreach (var wall in walls)
            pushDistance = Math.Min(pushDistance, GapTo(boxPosition, wall.ToVector2(), BoxCollisionInset));

        foreach (var obj in objects)
            if (obj != firstBox && IsSolid(obj))
                pushDistance = Math.Min(pushDistance,
                    GapTo(boxPosition, obj.Position, BoxCollisionInset + ObjectCollisionInset(obj)));

        Point? filledGap = null;
        if (pushDistance > 0f)
        {
            // Stop at the first open tile crossed by the crate's center.
            var boxCenter = boxPosition + new Vector2(tileSize / 2f);
            foreach (Point gap in openGaps)
            {
                var tile = gap.ToVector2();
                if (Across(boxCenter) < Across(tile) || Across(boxCenter) >= Across(tile) + tileSize)
                    continue;

                float entry = Along(tile) + (direction < 0 ? tileSize : 0);
                float gapDistance = (entry - Along(boxCenter)) * direction;
                if (gapDistance < -ContactTolerance || gapDistance > pushDistance)
                    continue;

                pushDistance = Math.Max(0f, gapDistance);
                filledGap = gap;
            }
        }

        var boxTarget = WithAxis(boxPosition, Along(boxPosition) + direction * pushDistance);
        Position = WithAxis(Position, ContactPosition(boxTarget, PlayerCollisionInset + BoxCollisionInset));
        if (filledGap is Point bridgeTile)
        {
            firstBox.MoveTo(bridgeTile.ToVector2());
            return (firstBox, bridgeTile);
        }

        firstBox.MoveTo(boxTarget);
        movedBox = boxTarget != boxPosition;
        return null;
    }
}
