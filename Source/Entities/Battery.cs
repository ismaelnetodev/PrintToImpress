using Microsoft.Xna.Framework;
using MonoGameLibrary.Graphics;

namespace PrintToImpress.Entities;

internal sealed class Battery(Vector2 position, Sprite sprite)
    : CopyableObject(position, Color.Gold, sprite), IMagneticObject
{
    public void MoveTo(Vector2 destination) => Position = destination;

    public override ScannedObject<CopyableObject> Scan()
    {
        var sprite = Sprite;
        return new ScannedObject<CopyableObject>(sprite, position => new Battery(position.ToVector2(), sprite),
            CanPrintOnPowerSource: true);
    }
}
