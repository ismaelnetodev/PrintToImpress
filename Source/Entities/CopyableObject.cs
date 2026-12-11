using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGameLibrary.Graphics;

namespace PrintToImpress.Entities;

public abstract class CopyableObject(Vector2 position, Color tint, Sprite sprite) : ICopyable<CopyableObject>
{
    public Vector2 Position { get; protected set; } = position;
    public Color Tint { get; } = tint;
    public Sprite Sprite { get; } = sprite;

    public RectangleF GetBounds(int size) => new RectangleF(Position.X, Position.Y, size, size);

    public abstract ScannedObject<CopyableObject> Scan();
}
