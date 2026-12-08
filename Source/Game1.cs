using Gum;
using MonoGameLibrary;
using PrintToImpress.Scenes;

namespace PrintToImpress;

public class Game1 : Core
{
    private static readonly string[] LevelMaps = ["Levels/maps/teste.tmx", "Levels/maps/level02.tmx"];
    private int _levelIndex;

    public Game1() : base("Print to Impress", 1280, 720, fullScreen: false)
    {
        ExitOnEscape = false;
        Window.AllowUserResizing = true;
    }

    protected override void Initialize()
    {
        base.Initialize();
        GumService.Default.Initialize(this, Gum.Forms.DefaultVisualsVersion.V3);
        GumService.Default.EnableExpandToWindow();
        ShowMainMenu();
    }

    private void ShowMainMenu()
    {
        _levelIndex = 0;
        ChangeScene(new MainMenuScene(LoadCurrentLevel, Exit));
    }

    private void LoadCurrentLevel()
    {
        var level = new LevelScene(LevelMaps[_levelIndex], zoomPercent: 100);
        level.MainMenuRequested += ShowMainMenu;
        level.Completed += AdvanceLevel;
        level.RestartRequested += LoadCurrentLevel;
        ChangeScene(level);
    }

    private void AdvanceLevel()
    {
        _levelIndex++;
        if (_levelIndex < LevelMaps.Length)
            LoadCurrentLevel();
        else
            Exit();
    }
}
