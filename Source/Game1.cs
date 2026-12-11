using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gum;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using MonoGameLibrary;
using PrintToImpress.Audio;
using PrintToImpress.Scenes;

namespace PrintToImpress;

public class Game1 : Core
{
    private const float MenuMusicVolume = 0.65f;
    private const float LevelMusicVolume = 0.60f;
    private const float QuietLevelMusicVolume = 0.17f;
    private const float MusicFadeSeconds = 0.24f;
    private static readonly Point ArrowHotspot = new(3, 0);
    private static readonly Point HandHotspot = new(12, 0);
    private Texture2D _arrowCursorTexture;
    private Texture2D _handCursorTexture;
    private MouseCursor _nativeArrowCursor;
    private MouseCursor _nativeHandCursor;
    private MouseCursor _displayedNativeCursor;
    private bool _handCursorRequested;
    private string[] _levelMaps;
    private int _levelIndex;
    private bool _hasPrinted;
    private float? _musicFadeTarget;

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
        _levelMaps = LoadLevelMaps();
        IsMouseVisible = false;
        ChangeScene(new SplashScene(FinishOpening));
    }

    private void FinishOpening()
    {
        ConfigureCursor();
        EnterMenus();
    }

    private void ConfigureCursor()
    {
        _arrowCursorTexture = Content.Load<Texture2D>("UI/cursor-arrow");
        _handCursorTexture = Content.Load<Texture2D>("UI/cursor-hand");
        try
        {
            _nativeArrowCursor = MouseCursor.FromTexture2D(_arrowCursorTexture, ArrowHotspot.X, ArrowHotspot.Y);
            _nativeHandCursor = MouseCursor.FromTexture2D(_handCursorTexture, HandHotspot.X, HandHotspot.Y);
        }
        catch (InvalidOperationException)
        {
            // Draw the cursors in the game when the window backend has no color cursors.
            _nativeArrowCursor?.Dispose();
            _nativeArrowCursor = null;
            IsMouseVisible = false;
            return;
        }

        Mouse.SetCursor(_nativeArrowCursor);
        _displayedNativeCursor = _nativeArrowCursor;
        IsMouseVisible = true;
    }

    internal void RequestHandCursor() => _handCursorRequested = true;

    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (_musicFadeTarget is not float target || Audio.IsMuted || MediaPlayer.State != MediaState.Playing)
            return;

        float volume = Audio.SongVolume;
        float step = (LevelMusicVolume - QuietLevelMusicVolume) *
                     (float)gameTime.ElapsedGameTime.TotalSeconds / MusicFadeSeconds;
        float nextVolume = MathHelper.Clamp(target, volume - step, volume + step);
        Audio.SongVolume = nextVolume;
        if (nextVolume == target)
            _musicFadeTarget = null;
    }

    protected override void Draw(GameTime gameTime)
    {
        _handCursorRequested = false;
        base.Draw(gameTime);
        if (_arrowCursorTexture == null)
            return;

        if (_nativeArrowCursor != null)
        {
            var cursor = _handCursorRequested ? _nativeHandCursor : _nativeArrowCursor;
            if (_displayedNativeCursor != cursor)
            {
                Mouse.SetCursor(cursor);
                _displayedNativeCursor = cursor;
            }
            return;
        }

        if (!IsActive)
            return;

        Point position = Input.Mouse.Position;
        if (!GraphicsDevice.Viewport.Bounds.Contains(position))
            return;

        var texture = _handCursorRequested ? _handCursorTexture : _arrowCursorTexture;
        Point hotspot = _handCursorRequested ? HandHotspot : ArrowHotspot;
        SpriteBatch.Begin(samplerState: SamplerState.PointClamp);
        SpriteBatch.Draw(texture, (position - hotspot).ToVector2(), Color.White);
        SpriteBatch.End();
    }

    protected override void UnloadContent()
    {
        if (_nativeArrowCursor != null)
        {
            Mouse.SetCursor(MouseCursor.Arrow);
            _nativeArrowCursor.Dispose();
            _nativeHandCursor.Dispose();
        }

        base.UnloadContent();
    }

    private static string[] LoadLevelMaps()
    {
        using var stream = TitleContainer.OpenStream(Path.Combine(Content.RootDirectory, "Levels/maps.txt"));
        using var reader = new StreamReader(stream);
        var maps = new List<string>();
        while (reader.ReadLine() is { } path)
        {
            if (!string.IsNullOrWhiteSpace(path))
                maps.Add(path);
        }

        return maps.OrderBy(MapNumber).ThenBy(path => path, StringComparer.Ordinal).ToArray();
    }

    private static int MapNumber(string path)
    {
        var suffix = Regex.Match(Path.GetFileNameWithoutExtension(path), @"[0-9]+$");
        return int.TryParse(suffix.Value, out int number) ? number : int.MaxValue;
    }

    private void EnterMenus()
    {
        PlayMusic("dystopian", MenuMusicVolume);
        ShowMainMenu();
    }

    private void PlayMusic(string asset, float volume)
    {
        _musicFadeTarget = null;
        try
        {
            var music = Content.Load<Song>($"Audio/{asset}");
            Audio.StopSong();
            Audio.SongVolume = volume;
            Audio.PlaySong(music);
        }
        catch (NoAudioHardwareException exception)
        {
            Debug.WriteLine(exception.Message);
        }
    }

    private void ShowMainMenu() => ChangeScene(new MainMenuScene(ShowLevelSelect, Exit));

    private void ShowLevelSelect() => ChangeScene(new LevelSelectScene(_levelMaps.Length, SelectLevel, ShowMainMenu));

    private void SelectLevel(int index)
    {
        PlayMusic("the-nightclub", LevelMusicVolume);
        LoadLevel(index);
    }

    private void LoadLevel(int index)
    {
        _levelIndex = index;
        LoadCurrentLevel();
    }

    private void LoadCurrentLevel()
    {
        _musicFadeTarget = LevelMusicVolume;
        var level = new LevelScene(_levelMaps[_levelIndex], zoomPercent: 100, showPrintHint: !_hasPrinted);
        level.FirstPrintCompleted += () => _hasPrinted = true;
        level.MainMenuRequested += EnterMenus;
        level.Completed += ShowLevelCleared;
        level.RestartRequested += LoadCurrentLevel;
        level.PauseChanged += paused => _musicFadeTarget = paused ? QuietLevelMusicVolume : LevelMusicVolume;
        ChangeScene(level);
    }

    private void ShowLevelCleared()
    {
        _musicFadeTarget = QuietLevelMusicVolume;
        GameSounds.Play("level-up", 0.48f);
        int nextIndex = _levelIndex + 1;
        Action nextLevel = nextIndex < _levelMaps.Length ? () => LoadLevel(nextIndex) : null;
        ChangeScene(new LevelClearedScene(EnterMenus, nextLevel));
    }
}
