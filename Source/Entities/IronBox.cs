using Microsoft.Xna.Framework;
using MonoGameLibrary.Graphics;

namespace PrintToImpress.Entities;

internal sealed class IronBox(Vector2 position, Sprite sprite)
    : CopyableObject(position, Color.LightSlateGray, sprite), IMagneticObject
{
    internal bool IsBridge { get; set; }

    public void MoveTo(Vector2 destination) => Position = destination;

    public override ScannedObject<CopyableObject> Scan()
    {
        var sprite = Sprite;
        return new ScannedObject<CopyableObject>(sprite, position => new IronBox(position.ToVector2(), sprite))
        {
            CanPrintOnSwitch = true
        };
    }
}
