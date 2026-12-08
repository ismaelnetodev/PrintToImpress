using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary;
using MonoGameLibrary.Scenes;
using PrintToImpress.UI;

namespace PrintToImpress.Scenes;

internal sealed class MainMenuScene(Action play, Action quit) : Scene
{
    private MenuPanel _menu;

    public override void LoadContent() =>
        _menu = new MenuPanel(Content, "Print to Impress", ("Jogar", play), ("Sair", quit));

    public override void Update(GameTime gameTime)
    {
        if (Core.Input.Keyboard.WasKeyJustPressed(Keys.Escape))
            quit();
        else
            _menu.Update();
    }

    public override void Draw(GameTime gameTime) => _menu.Draw();

    public override void UnloadContent()
    {
        _menu?.Dispose();
        base.UnloadContent();
    }
}
