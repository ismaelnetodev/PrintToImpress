using System;
using Microsoft.Xna.Framework;
using MonoGameLibrary.Graphics;

namespace PrintToImpress.Entities;

public interface ICopyable<T>
{
    ScannedObject<T> Scan();
}

public sealed record ScannedObject<T>(Func<Point, Sprite> Preview, Func<Point, Point, T> Create, bool CanPrintOnPowerSource = false)
{
    public ScannedObject(Sprite preview, Func<Point, T> create, bool CanPrintOnPowerSource = false)
        : this(_ => preview, (position, _) => create(position), CanPrintOnPowerSource)
    {
    }

    public bool CanPrintInGap { get; init; }
    public bool CanPrintOnSwitch { get; init; }
}
