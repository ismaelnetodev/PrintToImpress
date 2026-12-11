using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary;
using MonoGameLibrary.Scenes;
using PrintToImpress.Audio;
using PrintToImpress.UI;

namespace PrintToImpress.Scenes;

internal sealed class LevelSelectScene(int levelCount, Action<int> selectLevel, Action back) : Scene
{
    private MenuPanel _menu;

    public override void LoadContent()
    {
        MenuOption[] options = levelCount == 0
            ? [new("Sem fases disponíveis", null)]
            : Enumerable.Range(0, levelCount)
                .Select(index => new MenuOption($"Fase {index + 1}", () => selectLevel(index)))
                .ToArray();
        _menu = new MenuPanel(Content, "Selecionar fase", 3, new MenuOption("Voltar", back, Closes: true), options);
    }

    public override void Update(GameTime gameTime)
    {
        if (Core.Input.Keyboard.WasKeyJustPressed(Keys.Escape) ||
            Core.Input.ActiveGamePad.WasButtonJustPressed(Buttons.B))
        {
            GameSounds.Play("close1", 0.42f);
            back();
        }
        else
            _menu.Update();
    }

    public override void Draw(GameTime gameTime) => _menu.Draw(gameTime);

    public override void UnloadContent()
    {
        _menu?.Dispose();
        base.UnloadContent();
    }
}
