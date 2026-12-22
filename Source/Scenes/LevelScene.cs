using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGameLibrary;
using MonoGameLibrary.Graphics;
using MonoGameLibrary.Input;
using MonoGameLibrary.Scenes;
using PrintToImpress.Audio;
using PrintToImpress.Effects;
using PrintToImpress.Entities;
using PrintToImpress.UI;

namespace PrintToImpress.Scenes;

public class LevelScene : Scene
{
    private const int TileSize = 16;
    private const int DefaultStartingInk = 3;
    private const float SwitchCoverage = 0.60f;
    private const float ExitPulseDuration = 0.50f;
    private const int MagnetRangeTiles = 7;
    private const float MagnetPullDelay = 0.9f;
    private const float MagnetPullSpeed = 32f;
    private static readonly Point[] AimDirections = [new(-1, 0), new(1, 0), new(0, -1), new(0, 1)];
    private readonly string _mapPath;
    private Point _mapSize;
    private int _zoomPercent;
    private ILookup<string, Tilemap.MapElement> _elements;
    private Player _player;
    private PlayerSprite _playerSprite;
    private HashSet<Point> _wallPositions;
    private HashSet<Point> _wallsWithClosedExits;
    private HashSet<Point> _openGaps;
    private Dictionary<Point, Sprite> _bridges;
    private SoundEffectInstance _robotTrack;
    private SoundEffectInstance _crateDrag;
    private (RectangleF Bounds, bool Pressed)[] _switches;
    private (Point Position, bool Energized)[] _powerSources;
    private MagnetSprites _magnetSprites;
    private readonly Dictionary<IMagneticObject, MagneticPull> _magneticPulls = new();

    private sealed class MagneticPull(Magnet magnet, IMagneticObject item, Point destination)
    {
        private SoundEffectInstance _chargeSound;
        public Magnet Magnet { get; } = magnet;
        public IMagneticObject Item { get; } = item;
        public Vector2 Origin { get; } = item.Position;
        public Point Destination { get; } = destination;
        public float DelayRemaining { get; set; } = item.Position == destination.ToVector2() ? 0f : MagnetPullDelay;
        public float ElapsedEffect { get; set; }
        public bool ShowWave { get; set; }
        public bool IsAttached { get; set; }

        public void PlayCharge()
        {
            if (ElapsedEffect == 0f)
                _chargeSound = GameSounds.Play("magnet-charge", 0.42f);
            else if (_chargeSound is { IsDisposed: false, State: SoundState.Paused })
                _chargeSound.Resume();
        }

        public void PauseCharge()
        {
            if (_chargeSound is { IsDisposed: false, State: SoundState.Playing })
                _chargeSound.Pause();
        }

        public void StopCharge()
        {
            if (_chargeSound is { IsDisposed: false })
                _chargeSound.Stop();
            _chargeSound = null;
        }
    }
    private PowerTransferEffect _powerTransfer;
    private PowerTransferEffect _exitTransfer;
    private bool _hasPower;
    private bool _exitOpen;
    private bool _completed;
    public event Action Completed;
    public event Action RestartRequested;
    public event Action MainMenuRequested;
    internal event Action FirstPrintCompleted;
    internal event Action<bool> PauseChanged;
    private MenuPanel _pauseMenu;
    private List<CopyableObject> _objects;
    private HashSet<Point> _printableFloor;
    private ScannedObject<CopyableObject> _scannedObject;
    private ScannerEffect _scannerEffect;
    private readonly Dictionary<CopyableObject, PrintEffect> _printEffects = new();
    private Point _aimDirection;
    private Rectangle? _aimTile;
    private CopyableObject _aimedObject;
    private CopyableObject _copiedObjectHere;
    private bool _canPrint;
    private int _inkRemaining;
    private bool _showPrintHint;
    private ControlIcons _controlIcons;
    private InteractionHint _interactionHint;
    private InkHud _inkHud;
    private InteractionPrompt? _prompt;
    private Texture2D _floor;
    private Texture2D _gap;
    private Texture2D _walls;
    private Texture2D _plateIdle;
    private Texture2D _platePressed;
    private Texture2D _powerSource;
    private ExitPortalEffect _exitPortal;
    private Texture2D _pixel;

    public LevelScene(string mapPath, int zoomPercent = 80) : this(mapPath, zoomPercent, showPrintHint: true)
    {
    }

    internal LevelScene(string mapPath, int zoomPercent, bool showPrintHint)
    {
        _mapPath = mapPath;
        _zoomPercent = Math.Clamp(zoomPercent, 10, 300);
        _showPrintHint = showPrintHint;
    }

    public override void LoadContent()
    {
        _elements = Tilemap.LoadElements(Content, _mapPath, out _mapSize, out var mapProperties)
            .ToLookup(element => element.Class);
        _player = new Player(_elements["PlayerSpawn"].Single().Position);
        _wallPositions = _elements["Wall"].Select(tile => tile.Position.ToPoint()).ToHashSet();
        _openGaps = _elements["Gap"].Select(tile => tile.Position.ToPoint()).ToHashSet();
        _bridges = new Dictionary<Point, Sprite>();
        var crateSprite = LoadSprite("Tiles/cargo-crate");
        _objects = _elements["Box"].Select(tile => (CopyableObject)new Box(tile.Position, Color.Orange, crateSprite)).ToList();
        var ironBoxTiles = _elements["IronBox"];
        var ironBoxSprite = ironBoxTiles.Any() ? LoadSprite("Tiles/iron-box") : null;
        _objects.AddRange(ironBoxTiles.Select(tile => new IronBox(tile.Position, ironBoxSprite)));
        _magneticPulls.Clear();
        if (_elements["Battery"].Any())
        {
            var batterySprite = LoadSprite("Tiles/battery");
            float scale = (TileSize - 1f) / batterySprite.Region.Height;
            batterySprite.Scale = new Vector2(scale);
            batterySprite.Origin = new Vector2((batterySprite.Region.Width - TileSize / scale) / 2f, 0f);
            _objects.AddRange(_elements["Battery"].Select(tile => new Battery(tile.Position, batterySprite)));
        }
        var magnetTiles = _elements["Magnet"];
        if (magnetTiles.Any())
        {
            _magnetSprites = new MagnetSprites(Content.Load<Texture2D>("Tiles/magnet"));
            _objects.AddRange(magnetTiles.Select(tile => new Magnet(tile.Position,
                ReadMagnetDirection(tile.Properties?.GetValueOrDefault("direction")), _magnetSprites)));
        }

        _powerSources = _elements["PowerSource"].Select(tile => (tile.Position.ToPoint(), false)).ToArray();
        if (_powerSources.Length > 0)
            _powerSource = Content.Load<Texture2D>("Tiles/power-source");
        _switches = _elements["Switch"]
            .Select(tile => (Bounds: new RectangleF(tile.Position.X, tile.Position.Y, TileSize, TileSize), Pressed: false))
            .ToArray();
        _wallsWithClosedExits = new HashSet<Point>(_wallPositions);
        _wallsWithClosedExits.UnionWith(_elements["Exit"].Select(tile => tile.Position.ToPoint()));
        UpdateExitState(animatePower: false);
        _printableFloor = _elements["Floor"].Select(tile => tile.Position.ToPoint()).ToHashSet();
        _printableFloor.ExceptWith(_wallPositions);
        _printableFloor.ExceptWith(_openGaps);
        _printableFloor.ExceptWith(_powerSources.Select(source => source.Position));
        foreach (var marker in _elements["Switch"].Concat(_elements["Exit"]))
            _printableFloor.RemoveWhere(point => TileBounds(point).Intersects(TileBounds(marker.Position.ToPoint())));

        _controlIcons = new ControlIcons(Content);
        var uiFont = UiStyle.LoadFont(Content);
        _interactionHint = new InteractionHint(Content, _controlIcons, uiFont);
        _inkRemaining = mapProperties.TryGetValue("StartingInk", out var value) &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int amount) && amount >= 0
            ? amount
            : DefaultStartingInk;
        _inkHud = new InkHud(Content, uiFont, _inkRemaining);
        _floor = Content.Load<Texture2D>("Tiles/floor");
        _gap = Content.Load<Texture2D>("Tiles/gap");
        _walls = Content.Load<Texture2D>("Tiles/wall2");
        _plateIdle = Content.Load<Texture2D>("Tiles/pressure-plate-idle");
        _platePressed = Content.Load<Texture2D>("Tiles/pressure-plate-pressed");
        _playerSprite = new PlayerSprite(Content);

        _pixel = new Texture2D(Core.GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _scannerEffect = new ScannerEffect(_pixel, TileSize);
        var exitCenters = _elements["Exit"].Select(exit => TileBounds(exit.Position.ToPoint()).Center.ToVector2()).ToArray();
        _exitPortal = new ExitPortalEffect(Content.Load<Texture2D>("Tiles/exit-portal"), _pixel, exitCenters);
    }

    private Sprite LoadSprite(string assetName)
    {
        var texture = Content.Load<Texture2D>(assetName);
        return new Sprite(new TextureRegion(texture, 0, 0, texture.Width, texture.Height));
    }

    private static Point ReadMagnetDirection(string direction) => direction?.Trim().ToLowerInvariant() switch
    {
        "up" => new Point(0, -1),
        "down" => new Point(0, 1),
        "left" => new Point(-1, 0),
        "right" => new Point(1, 0),
        _ => Point.Zero
    };

    public override void Update(GameTime gameTime)
    {
        if (_completed)
            return;

        var keyboard = Core.Input.Keyboard;
        _controlIcons.Update(Core.Input);
        var gamePad = Core.Input.ActiveGamePad;
        if (keyboard.WasKeyJustPressed(Keys.Escape) || gamePad.WasButtonJustPressed(Buttons.Start))
        {
            if (_pauseMenu == null)
            {
                UpdateMovementSounds(movedRobot: false, movedBox: false);
                foreach (var pull in _magneticPulls.Values)
                    pull.PauseCharge();
                GameSounds.Play("pause", 0.44f);
                _interactionHint.Hide();
                _inkHud.Hide();
                _pauseMenu = new MenuPanel(Content, "Pausa", _controlIcons, showVolume: true,
                    new MenuOption("Continuar", Resume, Closes: true),
                    new MenuOption("Reiniciar fase", () => RestartRequested?.Invoke()),
                    new MenuOption("Voltar ao menu inicial", () => MainMenuRequested?.Invoke(), Closes: true));
                PauseChanged?.Invoke(true);
            }
            else
            {
                GameSounds.Play("close1", 0.42f);
                Resume();
            }
            return;
        }
        if (_pauseMenu != null)
        {
            _pauseMenu.Update();
            return;
        }
        if (keyboard.WasKeyJustPressed(Keys.R))
        {
            UpdateMovementSounds(movedRobot: false, movedBox: false);
            RestartRequested?.Invoke();
            return;
        }

        float elapsedSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var obstacles = _exitOpen ? _wallPositions : _wallsWithClosedExits;
        var previousPosition = _player.Position;
        var moveDirection = gamePad.DPadDirection;
        if (moveDirection == Point.Zero)
            moveDirection = GamePadInfo.CardinalDirection(gamePad.LeftThumbStick);
        var fill = _player.Update(keyboard, elapsedSeconds, TileSize, _mapSize, obstacles, _objects,
            _openGaps, moveDirection, out bool movedBox);
        Vector2 displacement = _player.Position - previousPosition;
        UpdateMovementSounds(displacement != Vector2.Zero, movedBox);
        if (fill is { } bridge)
            FillGap(bridge.Box, bridge.Tile);
        _playerSprite.Update(displacement, elapsedSeconds);

        if (keyboard.WasKeyJustPressed(Keys.OemPlus) || keyboard.WasKeyJustPressed(Keys.Add))
            _zoomPercent = Math.Min(300, _zoomPercent + 10);
        if (keyboard.WasKeyJustPressed(Keys.OemMinus) || keyboard.WasKeyJustPressed(Keys.Subtract))
            _zoomPercent = Math.Max(10, _zoomPercent - 10);

        _scannerEffect.Update(elapsedSeconds);
        foreach (var (obj, effect) in _printEffects)
        {
            effect.Update(elapsedSeconds, obj.GetBounds(TileSize));
            if (!effect.IsFinished)
                continue;

            if (obj is Box { IsPrintingBridge: true } box)
                FillGap(box, box.Position.ToPoint());
            else
            {
                effect.Dispose();
                _printEffects.Remove(obj);
            }
        }

        UpdateMagnets(elapsedSeconds, obstacles);

        _powerTransfer?.Update(elapsedSeconds);
        if (_powerTransfer?.IsFinished == true)
            _powerTransfer = null;
        _exitTransfer?.Update(elapsedSeconds);
        UpdateExitState(animatePower: true);
        if (_exitTransfer?.IsFinished == true)
            _exitTransfer = null;
        _exitPortal.Update(_exitOpen, elapsedSeconds);
        if (_exitOpen)
        {
            var center = (_player.Position + new Vector2(TileSize / 2f)).ToPoint();
            foreach (var exit in _elements["Exit"])
            {
                if (TileBounds(exit.Position.ToPoint()).Contains(center))
                {
                    UpdateMovementSounds(movedRobot: false, movedBox: false);
                    _completed = true;
                    Completed?.Invoke();
                    return;
                }
            }
        }

        var playerCenter = (_player.Position + new Vector2(TileSize / 2f)).ToPoint();
        var playerTile = new Point(playerCenter.X / TileSize * TileSize, playerCenter.Y / TileSize * TileSize);
        UpdateScanner(keyboard, gamePad, playerTile);
        if (_scannedObject != null &&
            (keyboard.WasKeyJustPressed(Keys.Enter) || gamePad.WasButtonJustPressed(Buttons.B)))
            PrintObject();
        UpdatePrompt(playerTile);
    }

    private void Resume()
    {
        _pauseMenu.Dispose();
        _pauseMenu = null;
        PauseChanged?.Invoke(false);
    }

    private void UpdateMovementSounds(bool movedRobot, bool movedBox)
    {
        UpdateSoundLoop(ref _robotTrack, movedRobot, "robot-track", 0.065f);
        UpdateSoundLoop(ref _crateDrag, movedBox, "crate-drag", 0.46f);
    }

    private static void UpdateSoundLoop(ref SoundEffectInstance sound, bool moving, string asset, float volume)
    {
        if (moving)
        {
            if (sound == null || sound.IsDisposed)
                sound = GameSounds.Play(asset, volume, loop: true);
            return;
        }

        if (sound is { IsDisposed: false })
            sound.Stop();
        sound = null;
    }

    private void FillGap(Box box, Point tile)
    {
        AddBridge(tile, box.Sprite);
        GameSounds.Play("crate-bridge", 0.52f);
        _objects.Remove(box);
        if (_printEffects.Remove(box, out var effect))
            effect.Dispose();
        _scannerEffect.StopScanning(box);
        if (_copiedObjectHere == box)
            _copiedObjectHere = null;
    }

    private void AddBridge(Point tile, Sprite sprite)
    {
        _bridges.Add(tile, sprite);
        _openGaps.Remove(tile);
    }

    private void UpdateMagnets(float elapsedSeconds, IReadOnlySet<Point> obstacles)
    {
        if (_magnetSprites == null)
            return;

        var candidates = _objects.Where(obj => obj is IMagneticObject && !_printEffects.ContainsKey(obj))
            .Cast<IMagneticObject>();
        foreach (var magnet in _objects.OfType<Magnet>())
        {
            if (magnet.Direction == Point.Zero || _printEffects.ContainsKey(magnet))
                continue;

            var tileStep = magnet.Direction * new Point(TileSize);
            var front = magnet.Position.ToPoint() + tileStep;
            if (_bridges.ContainsKey(front) || _magneticPulls.Values.Any(pull => pull.Destination == front))
                continue;

            for (int offset = 0; offset < MagnetRangeTiles; offset++)
            {
                var tile = front + tileStep * new Point(offset);
                if (obstacles.Contains(tile))
                    break;

                var origin = tile.ToVector2();
                var item = candidates.FirstOrDefault(item => item.Position == origin && !_magneticPulls.ContainsKey(item));
                if (item == null)
                    continue;

                if (!IsMagneticPathBlocked(item, front, obstacles))
                    _magneticPulls.Add(item, new MagneticPull(magnet, item, front));
                break;
            }
        }

        foreach (var pull in _magneticPulls.Values)
        {
            pull.ShowWave = false;
            if (pull.IsAttached)
                continue;

            var item = pull.Item;
            var target = pull.Destination;
            if (_bridges.ContainsKey(target) || IsMagneticPathBlocked(item, target, obstacles))
            {
                if (MagneticPullOverlapsPlayer(item, pull.Origin))
                {
                    pull.PauseCharge();
                    continue;
                }

                pull.StopCharge();
                item.MoveTo(pull.Origin);
                _magneticPulls.Remove(item);
                continue;
            }

            float delaySeconds = Math.Min(elapsedSeconds, pull.DelayRemaining);
            float movingSeconds = elapsedSeconds - delaySeconds;
            var destination = target.ToVector2();
            var current = item.Position;
            var next = AdvanceMagneticPull(current, destination, movingSeconds);
            // Probe the first step while charging to avoid signaling a pull through the robot.
            var nextAttempt = movingSeconds > 0f ? next : AdvanceMagneticPull(current, destination, elapsedSeconds);
            if (MagneticPullOverlapsPlayer(item, nextAttempt))
            {
                pull.PauseCharge();
                continue;
            }

            pull.DelayRemaining -= delaySeconds;
            item.MoveTo(next);
            if (next != destination)
            {
                pull.ShowWave = true;
                pull.PlayCharge();
                pull.ElapsedEffect += elapsedSeconds;
                continue;
            }

            pull.IsAttached = true;
            pull.StopCharge();
            GameSounds.Play("magnet-lock", 0.58f);
            if (item is not IronBox box || !_openGaps.Contains(target))
                continue;

            AddBridge(target, box.Sprite);
            box.IsBridge = true;
        }
    }

    private bool IsMagneticPathBlocked(IMagneticObject item, Point target, IReadOnlySet<Point> obstacles)
    {
        var origin = item.Position;
        var path = new RectangleF(Math.Min(origin.X, target.X), Math.Min(origin.Y, target.Y),
            TileSize + Math.Abs(origin.X - target.X), TileSize + Math.Abs(origin.Y - target.Y));
        return obstacles.Any(tile => path.Intersects(TileBounds(tile))) ||
            _objects.Exists(obj => !ReferenceEquals(obj, item) && obj is not IronBox { IsBridge: true } &&
                path.Intersects(obj.GetBounds(TileSize)));
    }

    private static Vector2 AdvanceMagneticPull(Vector2 current, Vector2 destination, float elapsedSeconds)
    {
        var offset = destination - current;
        float distance = offset.Length();
        float step = MagnetPullSpeed * elapsedSeconds;
        return distance > step ? current + offset * (step / distance) : destination;
    }

    private bool MagneticPullOverlapsPlayer(IMagneticObject item, Vector2 position) =>
        position != item.Position &&
        new RectangleF(position.X, position.Y, TileSize, TileSize).Intersects(_player.GetCollisionBounds(TileSize));

    private void UpdateExitState(bool animatePower)
    {
        bool hadPower = _hasPower;
        _hasPower = true;
        Point? newlyEnergizedSource = null;
        for (int i = 0; i < _powerSources.Length; i++)
        {
            ref var source = ref _powerSources[i];
            var position = source.Position.ToVector2();
            bool energized = _objects.Exists(obj => obj is Battery && obj.Position == position &&
                (!_printEffects.TryGetValue(obj, out var effect) || !effect.IsBuilding));
            if (energized && !source.Energized)
                newlyEnergizedSource = source.Position;
            source.Energized = energized;
            _hasPower &= energized;
        }

        if (animatePower && newlyEnergizedSource.HasValue)
        {
            GameSounds.Play("battery-lock", 0.52f);
            GameSounds.Play("power-on", 0.40f);
        }

        if (!_hasPower)
            _powerTransfer = null;
        else if (animatePower && !hadPower && newlyEnergizedSource is Point origin)
            _powerTransfer = new PowerTransferEffect(TileBounds(origin).Center.ToVector2());

        Vector2? pressedSwitch = null;
        bool activatedSwitch = false;
        for (int i = 0; i < _switches.Length; i++)
        {
            ref var plate = ref _switches[i];
            bool wasPressed = plate.Pressed;
            var bounds = plate.Bounds;
            plate.Pressed = _hasPower && _objects.Exists(obj =>
                obj is (Box { IsPrintingBridge: false } or IronBox { IsBridge: false }) &&
                CoversSwitch(bounds, obj.GetBounds(TileSize)) &&
                (!_printEffects.TryGetValue(obj, out var effect) || !effect.IsBuilding));
            activatedSwitch |= plate.Pressed && !wasPressed;
            if (plate.Pressed)
                pressedSwitch ??= bounds.Center;
        }
        if (animatePower && activatedSwitch)
            GameSounds.Play("switch-press", 0.62f);

        if (pressedSwitch is not Vector2 switchCenter)
        {
            _exitTransfer = null;
            _exitOpen = false;
            return;
        }

        if (!animatePower)
        {
            _exitOpen = true;
            return;
        }

        if (_exitOpen || _powerTransfer is { HasArrived: false })
            return;

        _exitTransfer ??= new PowerTransferEffect(switchCenter, ExitPulseDuration);
        _exitOpen = _exitTransfer.HasArrived;
        if (_exitOpen)
            GameSounds.Play("portal-open", 0.54f);
    }

    private static bool CoversSwitch(RectangleF plate, RectangleF box) =>
        OverlapArea(plate, box) >= plate.Width * plate.Height * SwitchCoverage;

    private static float OverlapArea(RectangleF first, RectangleF second)
    {
        var overlap = RectangleF.Intersect(first, second);
        return overlap.Width * overlap.Height;
    }

    private CopyableObject FindObjectAt(RectangleF tile)
    {
        CopyableObject source = null;
        float bestArea = 0f;
        foreach (var obj in _objects)
        {
            float area = OverlapArea(tile, obj.GetBounds(TileSize));
            if (area > bestArea)
            {
                bestArea = area;
                source = obj;
            }
        }
        return source;
    }

    private static Rectangle TileBounds(Point position) => new Rectangle(position.X, position.Y, TileSize, TileSize);

    private Rectangle? GetAimTile(Point playerTile, Point direction)
    {
        if (direction == Point.Zero)
            return null;

        var tile = TileBounds(playerTile + new Point(direction.X * TileSize, direction.Y * TileSize));
        return new Rectangle(Point.Zero, _mapSize).Contains(tile) ? tile : null;
    }

    private void UpdateScanner(KeyboardInfo keyboard, GamePadInfo gamePad, Point playerTile)
    {
        bool right = keyboard.IsKeyDown(Keys.Right);
        bool left = keyboard.IsKeyDown(Keys.Left);
        bool down = keyboard.IsKeyDown(Keys.Down);
        bool up = keyboard.IsKeyDown(Keys.Up);
        int x = (right ? 1 : 0) - (left ? 1 : 0);
        int y = (down ? 1 : 0) - (up ? 1 : 0);
        var direction = x != 0 ? new Point(x, 0) : new Point(0, y);
        if (direction == Point.Zero)
            direction = GamePadInfo.CardinalDirection(gamePad.RightThumbStick);
        if (direction != Point.Zero)
            _aimDirection = direction;

        _aimTile = GetAimTile(playerTile, _aimDirection);
        _aimedObject = null;
        _canPrint = false;
        if (_aimTile is not Rectangle tile)
            return;

        _aimedObject = FindObjectAt(tile);
        if (_aimedObject != null && CanScanObject(_aimedObject) &&
            (keyboard.WasKeyJustPressed(Keys.E) || gamePad.WasButtonJustPressed(Buttons.A)))
        {
            _scannedObject = _aimedObject.Scan();
            _copiedObjectHere = _aimedObject;
            _scannerEffect.Start(_aimedObject);
            GameSounds.Play("scanner", 0.44f);
        }

        if (_scannedObject == null || _inkRemaining == 0)
            return;

        var targetBounds = (RectangleF)tile;
        bool overlapsPlayer = targetBounds.Intersects(_player.GetCollisionBounds(TileSize));
        bool canPrintOnSwitch = _scannedObject.CanPrintOnSwitch &&
            !_wallsWithClosedExits.Contains(tile.Location) && !_openGaps.Contains(tile.Location) &&
            Array.Exists(_switches, plate => CoversSwitch(plate.Bounds, targetBounds));
        bool matchesSurface = _printableFloor.Contains(tile.Location) ||
            canPrintOnSwitch ||
            (_scannedObject.CanPrintInGap && _openGaps.Contains(tile.Location)) ||
            (_scannedObject.CanPrintOnPowerSource && Array.Exists(_powerSources, source => source.Position == tile.Location));
        _canPrint = _aimedObject == null && matchesSurface && !overlapsPlayer;
    }

    private void PrintObject()
    {
        if (!_canPrint || _aimTile is not Rectangle tile)
        {
            GameSounds.Play("error", 0.38f);
            return;
        }

        var printed = _scannedObject.Create(tile.Location, _playerSprite.FacingDirection);
        if (printed is Box box && _openGaps.Contains(tile.Location))
            box.IsPrintingBridge = true;
        var effect = new PrintEffect(_pixel, tile, printed.Tint);
        _objects.Add(printed);
        _printEffects.Add(printed, effect);
        _inkRemaining--;
        _inkHud.SetAmount(_inkRemaining);
        _aimedObject = printed;
        _canPrint = false;
        GameSounds.Play("printer", 0.48f);
        if (_showPrintHint)
        {
            _showPrintHint = false;
            FirstPrintCompleted?.Invoke();
        }
    }

    private void UpdatePrompt(Point playerTile)
    {
        _prompt = null;
        if (_copiedObjectHere != null)
        {
            var bounds = _copiedObjectHere.GetBounds(TileSize);
            if (!AimDirections.Any(direction => GetAimTile(playerTile, direction) is Rectangle tile && bounds.Intersects(tile)))
                _copiedObjectHere = null;
        }

        if (_aimedObject != null)
        {
            if (CanPromptForObject(_aimedObject))
                _prompt = new InteractionPrompt(HintAction.Copy, _aimedObject.GetBounds(TileSize));
            return;
        }

        if (_canPrint)
        {
            if (_showPrintHint)
                _prompt = new InteractionPrompt(HintAction.Print, _aimTile.Value);
            return;
        }

        var playerCenter = _player.Position + new Vector2(TileSize / 2f);
        float nearestDistance = float.PositiveInfinity;
        foreach (var direction in AimDirections)
        {
            if (GetAimTile(playerTile, direction) is not Rectangle tile)
                continue;
            var obj = FindObjectAt(tile);
            if (obj == null || !CanPromptForObject(obj))
                continue;
            var bounds = obj.GetBounds(TileSize);
            float distance = Vector2.DistanceSquared(playerCenter, bounds.Center);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                _prompt = new InteractionPrompt(HintAction.Aim, bounds, direction);
            }
        }
    }

    private bool CanScanObject(CopyableObject obj) =>
        obj is not Box { IsPrintingBridge: true } &&
        (obj is not (Magnet or IronBox) || !_printEffects.ContainsKey(obj));

    private bool CanPromptForObject(CopyableObject obj) =>
        CanScanObject(obj) && obj != _copiedObjectHere && !_scannerEffect.IsScanning(obj) &&
        (!_printEffects.TryGetValue(obj, out var effect) || !effect.IsAnimating);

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
            _pauseMenu.Draw(gameTime);
            return;
        }
        Core.GraphicsDevice.Clear(new Color(17, 22, 33));
        var batch = Core.SpriteBatch;
        var viewport = Core.GraphicsDevice.Viewport;
        var camera = GetCameraTransform(viewport);
        batch.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.PointClamp, transformMatrix: camera);

        foreach (var tile in _elements["Floor"])
            batch.Draw(_floor, tile.Position, Color.White);
        foreach (var tile in _elements["Gap"])
            batch.Draw(_gap, tile.Position, Color.White);
        foreach (var (tile, sprite) in _bridges)
            sprite.Draw(batch, tile.ToVector2());

        int columns = _walls.Width / TileSize;
        foreach (var tile in _elements["Wall"])
        {
            int id = tile.LocalId.Value;
            var source = new Rectangle(id % columns * TileSize, id / columns * TileSize, TileSize, TileSize);
            batch.Draw(_walls, tile.Position, source, Color.White);
        }

        bool switchLit = _hasPower && (_powerTransfer?.HasArrived ?? true);
        var switchTint = switchLit ? Color.White : new Color(132, 147, 160);
        foreach (var (bounds, pressed) in _switches)
            batch.Draw(pressed && switchLit ? _platePressed : _plateIdle, new Vector2(bounds.X, bounds.Y), switchTint);
        DrawPowerSources(batch);
        foreach (var exit in _elements["Exit"])
            _exitPortal.Draw(batch, TileBounds(exit.Position.ToPoint()));
        _exitPortal.DrawParticles(batch);
        DrawMagneticWaves(batch);
        foreach (var obj in _objects)
        {
            if (obj is IronBox { IsBridge: true })
                continue;

            if (_printEffects.TryGetValue(obj, out var effect))
            {
                effect.Draw(batch, _pixel, obj.Sprite, obj.GetBounds(TileSize));
            }
            else
                obj.Sprite.Draw(batch, obj.Position);
        }

        if (_hasPower && _powerSources.Length > 0)
        {
            foreach (var (bounds, _) in _switches)
            {
                _powerTransfer?.Draw(batch, _pixel, bounds);
                if (switchLit)
                    PowerTransferEffect.DrawPoweredReceiver(batch, _pixel, bounds);
            }
        }

        if (_exitTransfer != null)
        {
            foreach (var exit in _elements["Exit"])
                _exitTransfer.Draw(batch, _pixel, TileBounds(exit.Position.ToPoint()));
        }

        _playerSprite.Draw(batch, _player.Position);
        if (_prompt is InteractionPrompt { Action: HintAction.Copy } copy)
            DrawAimOutline(batch, copy.Target);
        else if (_canPrint && _aimTile is Rectangle cursor)
        {
            var preview = _scannedObject.Preview(_playerSprite.FacingDirection);
            HologramEffect.Draw(batch, preview, cursor.Location, gameTime.TotalGameTime);
            DrawAimOutline(batch, cursor);
        }
        _scannerEffect.Draw(batch, _pixel);
        batch.End();

        if (_printEffects.Count > 0 || _scannerEffect.HasParticles)
        {
            // Extended reads the device blend state when queuing particles. The world batch has applied AlphaBlend.
            batch.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.PointClamp,
                transformMatrix: camera);
            foreach (var effect in _printEffects.Values)
                effect.DrawParticles(batch);
            _scannerEffect.DrawParticles(batch);
            batch.End();
        }

        var player = _player.Position;
        _interactionHint.Layout(_prompt, new RectangleF(player.X, player.Y, TileSize, TileSize), camera, viewport);
        _inkHud.Layout(viewport);
        Gum.GumService.Default.Draw();
    }

    private void DrawMagneticWaves(SpriteBatch batch)
    {
        float halfTile = TileSize / 2f;
        var center = new Vector2(halfTile);
        foreach (var pull in _magneticPulls.Values)
        {
            if (!pull.ShowWave)
                continue;

            var direction = pull.Magnet.Direction.ToVector2();
            var opening = pull.Magnet.Position + center + direction * (halfTile - 2f);
            var objectEdge = pull.Item.Position + center - direction * (halfTile - 1f);
            MagneticWaveEffect.Draw(batch, _pixel, opening, direction, objectEdge, pull.ElapsedEffect);
        }
    }

    private void DrawPowerSources(SpriteBatch batch)
    {
        foreach (var (position, energized) in _powerSources)
        {
            var bounds = new Rectangle(position.X, position.Y + 4, TileSize, TileSize - 4);
            batch.Draw(_powerSource, bounds, energized ? Color.White : new Color(166, 178, 191));
            if (!energized)
                continue;

            batch.Draw(_pixel, new Rectangle(bounds.Left + 1, bounds.Bottom - 3, 2, 1), FabricationLight.BrightCyan);
            batch.Draw(_pixel, new Rectangle(bounds.Right - 3, bounds.Bottom - 3, 2, 1), FabricationLight.BrightCyan);
        }
    }

    private void DrawAimOutline(SpriteBatch batch, RectangleF bounds)
    {
        var tint = FabricationLight.Cyan * 0.70f;
        FabricationLight.DrawRectangle(batch, _pixel, new RectangleF(bounds.Left, bounds.Top, bounds.Width, 1), tint);
        FabricationLight.DrawRectangle(batch, _pixel, new RectangleF(bounds.Left, bounds.Bottom - 1, bounds.Width, 1), tint);
        FabricationLight.DrawRectangle(batch, _pixel, new RectangleF(bounds.Left, bounds.Top + 1, 1, bounds.Height - 2), tint);
        FabricationLight.DrawRectangle(batch, _pixel, new RectangleF(bounds.Right - 1, bounds.Top + 1, 1, bounds.Height - 2), tint);
    }

    public override void UnloadContent()
    {
        UpdateMovementSounds(movedRobot: false, movedBox: false);
        foreach (var pull in _magneticPulls.Values)
            pull.StopCharge();
        _pauseMenu?.Dispose();
        _interactionHint?.Dispose();
        _inkHud?.Dispose();
        _exitPortal?.Dispose();
        _scannerEffect?.Dispose();
        foreach (var effect in _printEffects.Values)
            effect.Dispose();
        _printEffects.Clear();
        _magnetSprites?.Dispose();
        _magnetSprites = null;
        _pixel?.Dispose();
        base.UnloadContent();
    }
}
