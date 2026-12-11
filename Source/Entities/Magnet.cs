using Microsoft.Xna.Framework;

namespace PrintToImpress.Entities;

internal sealed class Magnet(Vector2 position, Point direction, MagnetSprites sprites)
    : CopyableObject(position, Color.Gold, sprites.Get(direction))
{
    public Point Direction { get; } = direction;

    public override ScannedObject<CopyableObject> Scan() =>
        new(sprites.Get, (tile, facing) => new Magnet(tile.ToVector2(), facing, sprites));
}
