using System;
using System.IO;
using Gum.DataTypes;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using RenderingLibrary.Graphics;

namespace PrintToImpress.UI;

internal static class UiStyle
{
    internal static BitmapFont LoadFont(ContentManager content)
    {
        using var stream = TitleContainer.OpenStream(Path.Combine(content.RootDirectory, "UI/BoldPixels.fnt"));
        using var reader = new StreamReader(stream);
        return new BitmapFont(content.Load<Texture2D>("UI/BoldPixels"), reader.ReadToEnd());
    }

    internal static void Place(GraphicalUiElement visual, float x, float y, float width, float height)
    {
        visual.WidthUnits = visual.HeightUnits = DimensionUnitType.Absolute;
        visual.X = MathF.Round(x);
        visual.Y = MathF.Round(y);
        visual.Width = MathF.Round(width);
        visual.Height = MathF.Round(height);
    }
}
