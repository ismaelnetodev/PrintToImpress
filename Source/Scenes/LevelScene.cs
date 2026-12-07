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
using PrintToImpress.Entities;

namespace PrintToImpress.Scenes;

public class LevelScene : Scene
{
    private const int TileSize = 16;
    private readonly string _mapPath;
    private Point _mapSize;
    private int _zoomPercent;
    private ILookup<string, Tilemap.MapElement> _elements;
    private Player _player;
    private HashSet<Point> _wallPositions;
    private HashSet<Point> _wallsWithClosedExits;
    private HashSet<Point> _switchPositions;
    private bool _exitOpen;
    private bool _completed;
    public event Action Completed;
    private List<Box> _boxes;
    private HashSet<Point> _printableFloor;
    private Func<Point, Box> _printBox;
    private Rectangle? _preview;
    private bool _canPrint;
    private Texture2D _floor;
    private Texture2D _walls;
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

        _floor = Content.Load<Texture2D>("Tiles/floor");
        _walls = Content.Load<Texture2D>("Tiles/wall2");
        _pixel = new Texture2D(Core.GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    public override void Update(GameTime gameTime)
    {
        if (_completed)
            return;

        var keyboard = Core.Input.Keyboard;
        var obstacles = _exitOpen ? _wallPositions : _wallsWithClosedExits;
        _player.Update(keyboard, (float)gameTime.ElapsedGameTime.TotalSeconds, TileSize, _mapSize, obstacles, _boxes);
        if (keyboard.WasKeyJustPressed(Keys.OemPlus) || keyboard.WasKeyJustPressed(Keys.Add))
            _zoomPercent = Math.Min(300, _zoomPercent + 10);
        if (keyboard.WasKeyJustPressed(Keys.OemMinus) || keyboard.WasKeyJustPressed(Keys.Subtract))
            _zoomPercent = Math.Max(10, _zoomPercent - 10);

        UpdateExitState();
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

        UpdateScanner();
    }

    private void UpdateExitState()
    {
        _exitOpen = _boxes.Exists(box => _switchPositions.Contains(box.Position));
    }

    private static Rectangle TileBounds(Point position) => new Rectangle(position.X, position.Y, TileSize, TileSize);

    private void UpdateScanner()
    {
        var mouse = Core.Input.Mouse;
        var viewport = Core.GraphicsDevice.Viewport;
        _preview = null;
        if (!viewport.Bounds.Contains(mouse.Position))
            return;

        var world = Vector2.Transform(mouse.Position.ToVector2(), Matrix.Invert(GetCameraTransform(viewport)));
        if (world.X < 0 || world.Y < 0 || world.X >= _mapSize.X || world.Y >= _mapSize.Y)
            return;

        if (Core.Input.Keyboard.WasKeyJustPressed(Keys.E))
        {
            var source = _boxes.Find(box => TileBounds(box.Position).Contains(world.ToPoint()));
            if (source != null)
                _printBox = source.Scan();
        }

        if (_printBox == null)
            return;

        var tile = TileBounds(new Point((int)world.X / TileSize * TileSize, (int)world.Y / TileSize * TileSize));
        _preview = tile;
        var player = _player.Position;
        bool overlapsPlayer = player.X < tile.Right && player.X + TileSize > tile.Left &&
                              player.Y < tile.Bottom && player.Y + TileSize > tile.Top;
        _canPrint = _printableFloor.Contains(tile.Location) && !overlapsPlayer &&
                    !_boxes.Exists(box => tile.Intersects(TileBounds(box.Position)));
        if (_canPrint && mouse.WasButtonJustPressed(MouseButton.Left))
        {
            _boxes.Add(_printBox(tile.Location));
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
        Core.GraphicsDevice.Clear(Color.Black);
        var batch = Core.SpriteBatch;
        batch.Begin(samplerState: SamplerState.PointClamp,
            transformMatrix: GetCameraTransform(Core.GraphicsDevice.Viewport));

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
        DrawMarkers("Exit", _exitOpen ? Color.LimeGreen : Color.Firebrick);
        foreach (var box in _boxes)
            batch.Draw(_pixel, TileBounds(box.Position), box.Tint);
        batch.Draw(_pixel, _player.Position, null, Color.DeepSkyBlue, 0f, Vector2.Zero, TileSize, SpriteEffects.None, 0f);
        if (_preview is Rectangle preview)
            batch.Draw(_pixel, preview, (_canPrint ? Color.Orange : Color.Red) * 0.55f);
        batch.End();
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
        _pixel?.Dispose();
        base.UnloadContent();
    }
}
