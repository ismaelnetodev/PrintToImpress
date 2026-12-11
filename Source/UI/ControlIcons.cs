using Gum.GueDeriving;
using Gum.Managers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary.Input;
using RenderingLibrary.Graphics;

namespace PrintToImpress.UI;

internal sealed class ControlIcons(ContentManager content)
{
    private static readonly string[] Devices = ["Teclado", "Xbox", "PlayStation", "Switch"];
    private readonly Texture2D _atlas = content.Load<Texture2D>("UI/controls");
    private GamePadInfo _displayedPad;
    private int _row;

    public string Device => Devices[_row];
    public bool UsingGamePad => _row != 0;

    public void Update(InputManager input)
    {
        if (!input.UsingGamePad)
        {
            _displayedPad = null;
            _row = 0;
        }
        else if (_displayedPad != input.ActiveGamePad)
        {
            _displayedPad = input.ActiveGamePad;
            var capabilities = GamePad.GetCapabilities(_displayedPad.PlayerIndex);
            _row = ControllerRow(capabilities.DisplayName, capabilities.Identifier);
        }
    }

    public SpriteRuntime CreateSprite(ContainerRuntime parent) => new()
    {
        Parent = parent, Texture = _atlas, TextureAddress = TextureAddress.Custom
    };

    public Rectangle Group(int column) => new(column * 96 + 16, _row * 42 + 4, 64, 16);

    public Rectangle Button(int column) => new(column * 96 + 40, _row * 42 + 4, 16, 16);

    public static Rectangle Arrow(Point direction)
    {
        int column = direction.X < 0 ? 0 : direction.X > 0 ? 3 : direction.Y < 0 ? 1 : 2;
        return new Rectangle(112 + 16 * column, 4, 16, 16);
    }

    public static void SetSource(SpriteRuntime sprite, Rectangle source)
    {
        sprite.TextureLeft = source.X;
        sprite.TextureTop = source.Y;
        sprite.TextureWidth = source.Width;
        sprite.TextureHeight = source.Height;
    }

    private static int ControllerRow(string name, string identifier)
    {
        string model = (name ?? "").ToLowerInvariant();
        string id = (identifier ?? "").ToLowerInvariant();
        if (model.Contains("playstation") || model.Contains("dualsense") || model.Contains("dualshock") ||
            model.Contains("ps4") || model.Contains("ps5") || model.Contains("sony") || id.StartsWith("4c05") ||
            id.StartsWith("054c") || id.Contains("4c050000"))
            return 2;
        if (model.Contains("nintendo") || model.Contains("switch") || model.Contains("joy-con") ||
            model.Contains("pro controller") || id.StartsWith("7e05") || id.StartsWith("057e") || id.Contains("7e050000"))
            return 3;
        return 1;
    }
}
