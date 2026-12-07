using System;
using Microsoft.Xna.Framework;

namespace PrintToImpress.Entities;

public interface ICopyable<T>
{
    Func<Point, T> Scan();
}
