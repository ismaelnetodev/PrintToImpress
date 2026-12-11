using Microsoft.Xna.Framework;
using MonoGameLibrary.Graphics;

namespace PrintToImpress.Entities;

public sealed class Box(Vector2 position, Color tint, Sprite sprite) : CopyableObject(position, tint, sprite)
{
    internal bool IsPrintingBridge { get; set; }

    public void MoveTo(Vector2 destination) => Position = destination;

    public override ScannedObject<CopyableObject> Scan()
    {
        Color tint = Tint;
        var sprite = Sprite;
        return new ScannedObject<CopyableObject>(sprite, position => new Box(position.ToVector2(), tint, sprite))
        {
            CanPrintInGap = true,
            CanPrintOnSwitch = true
        };
    }
}
