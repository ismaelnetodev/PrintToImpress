using Microsoft.Xna.Framework;

namespace PrintToImpress.Entities;

internal interface IMagneticObject
{
    Vector2 Position { get; }
    void MoveTo(Vector2 destination);
}
