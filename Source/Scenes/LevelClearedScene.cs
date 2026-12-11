using System;
using Microsoft.Xna.Framework;
using MonoGameLibrary.Scenes;
using PrintToImpress.UI;

namespace PrintToImpress.Scenes;

internal sealed class LevelClearedScene(Action mainMenu, Action nextLevel) : Scene
{
    private MenuPanel _menu;

    public override void LoadContent() =>
        _menu = new MenuPanel(Content, "Fase concluída",
            new MenuOption("Próxima fase", nextLevel),
            new MenuOption("Menu principal", mainMenu, Closes: true));

    public override void Update(GameTime gameTime) => _menu.Update();

    public override void Draw(GameTime gameTime) => _menu.Draw(gameTime);

    public override void UnloadContent()
    {
        _menu?.Dispose();
        base.UnloadContent();
    }
}
