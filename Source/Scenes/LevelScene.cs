using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary;
using MonoGameLibrary.Graphics;
using MonoGameLibrary.Input;
using MonoGameLibrary.Scenes;
using PrintToImpress.Effects;
using PrintToImpress.Entities;
using PrintToImpress.UI;

namespace PrintToImpress.Scenes;

public class LevelScene : Scene
{
    private const int TileSize = 16;
    private const float ExitRevealDuration = 0.35f;
    private readonly string _mapPath;
    private Point _mapSize;
    private int _zoomPercent;
    private ILookup<string, Tilemap.MapElement> _elements;
    private Player _player;
    private HashSet<Point> _wallPositions;
    private HashSet<Point> _wallsWithClosedExits;
    private HashSet<Point> _switchPositions;
    private bool _exitOpen;
    private float _exitRevealProgress;
    private bool _completed;
    public event Action Completed;
    public event Action RestartRequested;
    public event Action MainMenuRequested;
    private MenuPanel _pauseMenu;
    private List<Box> _boxes;
    private HashSet<Point> _printableFloor;
    private Func<Point, Box> _printBox;
    private readonly ScannerEffect _scannerEffect = new();
    private readonly Dictionary<Box, PrintEffect> _printEffects = new();
    private Point _aimDirection;
    private Rectangle? _aimTile;
    private bool _canPrint;
    private ControlHints _controlHints;
    private Texture2D _floor;
    private Texture2D _walls;
    private Texture2D _exitPortal;
    private Texture2D _pixel;

    public LevelScene(string mapPath, int zoomPercent = 80)
    {
        _mapPath = mapPath;
        _zoomPercent = Math.Clamp(zoomPercent, 10, 300);
    }

    public override void LoadContent()
    {
        _elements = Tilemap.LoadElements(Content, _mapPath, out _mapSize).ToLookup(element => element.Class);
        _player = new Player(_elements["PlayerSpawn"].Single().Position);
        _wallPositions = _elements["Wall"].Select(tile => tile.Position.ToPoint()).ToHashSet();
        _boxes = _elements["Box"].Select(tile => new Box(tile.Position.ToPoint(), Color.Orange)).ToList();
        _switchPositions = _elements["Switch"].Select(tile => tile.Position.ToPoint()).ToHashSet();
        _wallsWithClosedExits = new HashSet<Point>(_wallPositions);
        _wallsWithClosedExits.UnionWith(_elements["Exit"].Select(tile => tile.Position.ToPoint()));
        UpdateExitState();
        _printableFloor = _elements["Floor"].Select(tile => tile.Position.ToPoint()).ToHashSet();
        _printableFloor.ExceptWith(_wallPositions);
        foreach (var marker in _elements["Switch"].Concat(_elements["Exit"]))
            _printableFloor.RemoveWhere(point => TileBounds(point).Intersects(TileBounds(marker.Position.ToPoint())));

        _controlHints = new ControlHints(Content);
        _floor = Content.Load<Texture2D>("Tiles/floor");
        _walls = Content.Load<Texture2D>("Tiles/wall2");
        _exitPortal = Content.Load<Texture2D>("Tiles/exit-portal");
        _pixel = new Texture2D(Core.GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    public override void Update(GameTime gameTime)
    {
        if (_completed)
            return;

        var keyboard = Core.Input.Keyboard;
        _controlHints.Update(Core.Input);
        var gamePad = Core.Input.ActiveGamePad;
        if (keyboard.WasKeyJustPressed(Keys.Escape) || gamePad.WasButtonJustPressed(Buttons.Start))
        {
            if (_pauseMenu == null)
            {
                _controlHints.Visible = false;
                _pauseMenu = new MenuPanel(Content, "Pausa",
                    ("Continuar", Resume),
                    ("Reiniciar fase", () => RestartRequested?.Invoke()),
                    ("Voltar ao menu inicial", () => MainMenuRequested?.Invoke()));
            }
            else
                Resume();
            return;
        }
        if (_pauseMenu != null)
        {
            _pauseMenu.Update();
            return;
        }
        if (keyboard.WasKeyJustPressed(Keys.R))
        {
            RestartRequested?.Invoke();
            return;
        }

        float elapsedSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var obstacles = _exitOpen ? _wallPositions : _wallsWithClosedExits;
        _player.Update(keyboard, elapsedSeconds, TileSize, _mapSize, obstacles, _boxes,
            GamePadInfo.CardinalDirection(gamePad.LeftThumbStick));
        if (keyboard.WasKeyJustPressed(Keys.OemPlus) || keyboard.WasKeyJustPressed(Keys.Add))
            _zoomPercent = Math.Min(300, _zoomPercent + 10);
        if (keyboard.WasKeyJustPressed(Keys.OemMinus) || keyboard.WasKeyJustPressed(Keys.Subtract))
            _zoomPercent = Math.Max(10, _zoomPercent - 10);

        UpdateExitState();
        _exitRevealProgress = _exitOpen
            ? Math.Min(1f, _exitRevealProgress + elapsedSeconds / ExitRevealDuration)
            : 0f;
        if (_exitOpen)
        {
            var center = (_player.Position + new Vector2(TileSize / 2f)).ToPoint();
            foreach (var exit in _elements["Exit"])
            {
                if (TileBounds(exit.Position.ToPoint()).Contains(center))
                {
                    _completed = true;
                    Completed?.Invoke();
                    return;
                }
            }
        }

        _scannerEffect.Update(elapsedSeconds);
        foreach (var (box, effect) in _printEffects)
        {
            effect.Update(elapsedSeconds);
            if (effect.IsFinished)
                _printEffects.Remove(box);
        }

        UpdateScanner(keyboard, gamePad);
    }

    private void Resume()
    {
        _pauseMenu.Dispose();
        _pauseMenu = null;
        _controlHints.Visible = true;
    }

    private void UpdateExitState()
    {
        _exitOpen = _boxes.Exists(box => _switchPositions.Contains(box.Position));
    }

    private static Rectangle TileBounds(Point position) => new Rectangle(position.X, position.Y, TileSize, TileSize);

    private void UpdateScanner(KeyboardInfo keyboard, GamePadInfo gamePad)
    {
        bool right = keyboard.IsKeyDown(Keys.Right) || gamePad.IsButtonDown(Buttons.DPadRight);
        bool left = keyboard.IsKeyDown(Keys.Left) || gamePad.IsButtonDown(Buttons.DPadLeft);
        bool down = keyboard.IsKeyDown(Keys.Down) || gamePad.IsButtonDown(Buttons.DPadDown);
        bool up = keyboard.IsKeyDown(Keys.Up) || gamePad.IsButtonDown(Buttons.DPadUp);
        int x = (right ? 1 : 0) - (left ? 1 : 0);
        int y = (down ? 1 : 0) - (up ? 1 : 0);
        var direction = x != 0 ? new Point(x, 0) : new Point(0, y);
        if (direction == Point.Zero)
            direction = GamePadInfo.CardinalDirection(gamePad.RightThumbStick);
        if (direction != Point.Zero)
            _aimDirection = direction;

        _aimTile = null;
        _canPrint = false;
        if (_aimDirection == Point.Zero)
            return;

        var player = _player.Position;
        var center = (player + new Vector2(TileSize / 2f)).ToPoint();
        var target = new Point(
            (center.X / TileSize + _aimDirection.X) * TileSize,
            (center.Y / TileSize + _aimDirection.Y) * TileSize);
        var tile = TileBounds(target);
        if (!new Rectangle(Point.Zero, _mapSize).Contains(tile))
            return;

        _aimTile = tile;
        if (keyboard.WasKeyJustPressed(Keys.E) || gamePad.WasButtonJustPressed(Buttons.A))
        {
            var source = _boxes.Find(box => TileBounds(box.Position).Contains(tile.Center));
            if (source != null)
            {
                _printBox = source.Scan();
                _scannerEffect.Start(source);
            }
        }

        if (_printBox == null)
            return;

        bool overlapsPlayer = player.X < tile.Right && player.X + TileSize > tile.Left &&
                              player.Y < tile.Bottom && player.Y + TileSize > tile.Top;
        _canPrint = _printableFloor.Contains(tile.Location) && !overlapsPlayer &&
                    !_boxes.Exists(box => tile.Intersects(TileBounds(box.Position)));
        if (_canPrint && (keyboard.WasKeyJustPressed(Keys.Enter) || gamePad.WasButtonJustPressed(Buttons.B)))
        {
            var printed = _printBox(tile.Location);
            _boxes.Add(printed);
            _printEffects.Add(printed, new PrintEffect());
            _canPrint = false;
        }
    }

    private Matrix GetCameraTransform(Viewport viewport)
    {
        float fit = Math.Min((float)viewport.Width / _mapSize.X, (float)viewport.Height / _mapSize.Y);
        float scale = fit * (_zoomPercent / 100f);
        float x = (viewport.Width - _mapSize.X * scale) / 2f;
        float y = (viewport.Height - _mapSize.Y * scale) / 2f;
        return Matrix.CreateScale(scale, scale, 1f) * Matrix.CreateTranslation(x, y, 0f);
    }

    public override void Draw(GameTime gameTime)
    {
        if (_pauseMenu != null)
        {
            _pauseMenu.Draw();
            return;
        }
        Core.GraphicsDevice.Clear(new Color(17, 22, 33));
        var batch = Core.SpriteBatch;
        var viewport = Core.GraphicsDevice.Viewport;
        var playArea = new Viewport(0, 0, viewport.Width, viewport.Height - ControlHints.Height(viewport));
        Core.GraphicsDevice.Viewport = playArea;
        batch.Begin(samplerState: SamplerState.PointClamp,
            transformMatrix: GetCameraTransform(playArea));

        foreach (var tile in _elements["Floor"])
            batch.Draw(_floor, tile.Position, Color.White);

        int columns = _walls.Width / TileSize;
        foreach (var tile in _elements["Wall"])
        {
            int id = tile.LocalId.Value;
            var source = new Rectangle(id % columns * TileSize, id / columns * TileSize, TileSize, TileSize);
            batch.Draw(_walls, tile.Position, source, Color.White);
        }

        DrawMarkers("Switch", Color.Yellow);
        DrawExitPortals();
        bool aimingAtPrint = false;
        foreach (var box in _boxes)
        {
            var bounds = TileBounds(box.Position);
            if (_printEffects.TryGetValue(box, out var effect))
            {
                effect.Draw(batch, _pixel, bounds, box.Tint);
                aimingAtPrint |= _aimTile is Rectangle aim && bounds.Contains(aim.Center);
            }
            else
                batch.Draw(_pixel, bounds, box.Tint);
        }
        batch.Draw(_pixel, _player.Position, null, Color.DeepSkyBlue, 0f, Vector2.Zero, TileSize, SpriteEffects.None, 0f);
        if (_aimTile is Rectangle cursor && !aimingAtPrint && !_scannerEffect.IsOver(cursor))
        {
            if (_printBox != null)
                batch.Draw(_pixel, cursor, (_canPrint ? Color.Orange : Color.Red) * 0.55f);
            batch.Draw(_pixel, new Rectangle(cursor.Left, cursor.Top, TileSize, 1), Color.White);
            batch.Draw(_pixel, new Rectangle(cursor.Left, cursor.Bottom - 1, TileSize, 1), Color.White);
            batch.Draw(_pixel, new Rectangle(cursor.Left, cursor.Top, 1, TileSize), Color.White);
            batch.Draw(_pixel, new Rectangle(cursor.Right - 1, cursor.Top, 1, TileSize), Color.White);
        }
        _scannerEffect.Draw(batch, _pixel, TileSize);
        batch.End();

        Core.GraphicsDevice.Viewport = viewport;
        _controlHints.Draw(viewport);
    }

    private void DrawExitPortals()
    {
        if (_exitRevealProgress <= 0f)
            return;

        float scale = MathHelper.SmoothStep(0f, 1f, _exitRevealProgress);
        int halfSize = Math.Max(1, (int)MathF.Round(scale * (TileSize / 2)));
        int inset = TileSize / 2 - halfSize;
        var tint = Color.White * _exitRevealProgress;
        foreach (var exit in _elements["Exit"])
        {
            var bounds = TileBounds(exit.Position.ToPoint());
            bounds.Inflate(-inset, -inset);
            Core.SpriteBatch.Draw(_exitPortal, bounds, tint);
        }
    }

    private void DrawMarkers(string elementClass, Color color)
    {
        foreach (var element in _elements[elementClass])
        {
            var bounds = new Rectangle((int)element.Position.X, (int)element.Position.Y, TileSize, TileSize);
            Core.SpriteBatch.Draw(_pixel, bounds, color);
        }
    }

    public override void UnloadContent()
    {
        _pauseMenu?.Dispose();
        _controlHints?.Dispose();
        _pixel?.Dispose();
        base.UnloadContent();
    }
}
