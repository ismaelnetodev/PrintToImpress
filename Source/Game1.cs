using MonoGameLibrary;
using PrintToImpress.Scenes;

namespace PrintToImpress;

public class Game1 : Core
{
    private static readonly string[] LevelMaps = ["Levels/maps/teste.tmx", "Levels/maps/level02.tmx"];
    private int _levelIndex;

    public Game1() : base("Print to Impress", 1280, 720, fullScreen: false)
    {
        Window.AllowUserResizing = true;
    }

    protected override void Initialize()
    {
        base.Initialize();
        LoadCurrentLevel();
    }

    private void LoadCurrentLevel()
    {
        var level = new LevelScene(LevelMaps[_levelIndex], zoomPercent: 100);
        level.Completed += AdvanceLevel;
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
