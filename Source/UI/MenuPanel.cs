using System;
using Gum;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameLibrary;
using MonoGameLibrary.Input;
using Microsoft.Xna.Framework.Content;
using PrintToImpress.Audio;
using RenderingLibrary.Graphics;

namespace PrintToImpress.UI;

internal readonly record struct MenuOption(string Label, Action Activate, bool Closes = false);

internal sealed class MenuPanel : IDisposable
{
    private const int MaxVisibleRows = 6;
    private const float ColumnGap = 12f;
    private const float LogoWidth = 250f;
    private static readonly Color PanelTint = new(34, 57, 85);
    private static readonly Color ButtonTint = new(40, 65, 108);
    private static readonly Color SelectedButtonTint = new(88, 154, 249);
    private static readonly Color DisabledButtonTint = new(34, 47, 75);
    private static readonly Color TextColor = new(222, 236, 250);
    private static readonly Color SelectedTextColor = new(10, 22, 42);
    private static readonly Color DisabledTextColor = new(143, 162, 189);

    private readonly ContainerRuntime _root = new();
    private readonly MenuBackground _background;
    private readonly NineSliceRuntime[] _buttons;
    private readonly TextRuntime[] _labels;
    private readonly ControlHints _controls;
    private readonly TextRuntime _title;
    private readonly TextRuntime _credit;
    private readonly SpriteRuntime _titleLogo;
    private readonly NineSliceRuntime _panel;
    private readonly VolumeSlider _volume;
    private readonly int _maxColumns;
    private readonly bool _hasFooter;
    private int _columns = 1;
    private int _selected;
    private int _pressedButton = -1;
    private bool _draggingVolume;
    private int _firstVisibleRow;
    private int _layoutFirstVisibleRow;
    private Point _size;
    private float _controlsHeight;

    private readonly MenuOption[] _options;
    private int GridButtonCount => _options.Length - (_hasFooter ? 1 : 0);
    private int RowCount => (GridButtonCount + _columns - 1) / _columns;
    private bool VolumeSelected => _volume != null && _selected == _options.Length;

    public MenuPanel(ContentManager content, Texture2D titleLogo, bool showVolume, string credit, params MenuOption[] options)
        : this(content, null, null, 1, false, options, titleLogo, showVolume, credit)
    {
    }

    public MenuPanel(ContentManager content, string title, params MenuOption[] options)
        : this(content, title, null, 1, false, options)
    {
    }

    public MenuPanel(ContentManager content, string title, int columns, MenuOption footer, params MenuOption[] options)
        : this(content, title, null, columns, true, [.. options, footer])
    {
    }

    public MenuPanel(ContentManager content, string title, ControlIcons controls, bool showVolume, params MenuOption[] options)
        : this(content, title, controls, 1, false, options, showVolume: showVolume)
    {
    }

    private MenuPanel(ContentManager content, string title, ControlIcons controls, int columns, bool hasFooter,
        MenuOption[] options, Texture2D titleLogo = null, bool showVolume = false, string credit = null)
    {
        _options = options;
        _maxColumns = columns;
        _hasFooter = hasFooter;
        _buttons = new NineSliceRuntime[options.Length];
        _labels = new TextRuntime[options.Length];
        var font = UiStyle.LoadFont(content);
        var buttonTexture = content.Load<Texture2D>("UI/main-menu-button");
        NineSliceRuntime Frame(Texture2D texture, int border) => new()
        {
            Parent = _root, Texture = texture, CustomFrameTextureCoordinateWidth = border
        };
        TextRuntime Label(string text) => new()
        {
            Parent = _root, Typeface = font, Text = text, Color = TextColor,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };

        if (controls != null)
        {
            _panel = Frame(content.Load<Texture2D>("UI/control-panel"), 4);
            _panel.Color = PanelTint;
        }
        if (titleLogo == null)
            _title = Label(title);
        else
            _titleLogo = new SpriteRuntime { Parent = _root, Texture = titleLogo };
        for (int i = 0; i < _buttons.Length; i++)
        {
            _buttons[i] = Frame(buttonTexture, 8);
            _labels[i] = Label(options[i].Label);
        }
        if (controls != null)
            _controls = new ControlHints(_root, font, controls);
        if (showVolume)
            _volume = new VolumeSlider(_root, font, Core.Audio, content.Load<Texture2D>("UI/rounded-volume-frame"));
        if (credit != null)
        {
            _credit = Label(credit);
            _credit.Color = DisabledTextColor;
            _credit.HorizontalAlignment = HorizontalAlignment.Left;
        }
        Select(Array.FindIndex(options, option => option.Activate != null), playSound: false);
        _background = new MenuBackground(Core.GraphicsDevice);
        _root.Parent = GumService.Default.Root;
    }

    private void Select(int index, bool playSound = true)
    {
        if (playSound && index >= 0 && index != _selected)
            GameSounds.Play("select1", 0.30f);
        _selected = index;
        _volume?.SetFocused(VolumeSelected);
        if (_panel == null)
            KeepSelectionVisible();

        for (int i = 0; i < _buttons.Length; i++)
        {
            if (_options[i].Activate == null)
            {
                _buttons[i].Color = DisabledButtonTint;
                _labels[i].Color = DisabledTextColor;
                continue;
            }

            _buttons[i].Color = i == index ? SelectedButtonTint : ButtonTint;
            _labels[i].Color = i == index ? SelectedTextColor : TextColor;
        }
    }

    private void KeepSelectionVisible()
    {
        int lastStart = Math.Max(0, RowCount - MaxVisibleRows);
        if (_selected == GridButtonCount)
        {
            _firstVisibleRow = Math.Min(_firstVisibleRow, lastStart);
            return;
        }

        int row = Math.Max(0, _selected) / _columns;
        _firstVisibleRow = Math.Clamp(_firstVisibleRow, Math.Max(0, row - MaxVisibleRows + 1), Math.Min(row, lastStart));
    }

    private void MoveSelection(int direction, bool horizontal = false)
    {
        if (_selected < 0)
            return;

        if (VolumeSelected && horizontal)
        {
            _volume.Adjust(direction);
            return;
        }

        if (_selected == GridButtonCount)
        {
            if (!horizontal && direction < 0 && GridButtonCount > 0)
            {
                int lastVisible = Math.Min(GridButtonCount, (_firstVisibleRow + MaxVisibleRows) * _columns) - 1;
                int previous = Array.FindLastIndex(_options, lastVisible, option => option.Activate != null);
                if (previous >= 0)
                    Select(previous);
            }
            return;
        }

        int step = direction * (horizontal ? 1 : _columns);
        int row = _selected / _columns;
        for (int index = _selected + step; index >= 0 && index / _columns < RowCount; index += step)
        {
            if (horizontal && index / _columns != row)
                return;

            int candidate = Math.Min(index, GridButtonCount - 1);
            if (_options[candidate].Activate == null)
                continue;

            Select(candidate);
            return;
        }

        if ((_hasFooter || _volume != null) && !horizontal && direction > 0)
            Select(GridButtonCount);
    }

    public void Update()
    {
        UpdateLayout();
        if (UpdateMouse())
            return;

        var keyboard = Core.Input.Keyboard;
        var pad = Core.Input.ActiveGamePad;
        var stick = GamePadInfo.CardinalDirection(pad.LeftThumbStick);
        var previousStick = GamePadInfo.CardinalDirection(pad.PreviousState.ThumbSticks.Left);
        if (keyboard.WasKeyJustPressed(Keys.Up) || keyboard.WasKeyJustPressed(Keys.W) ||
            pad.WasButtonJustPressed(Buttons.DPadUp) || (stick.Y == -1 && previousStick.Y != stick.Y))
            MoveSelection(-1);
        else if (keyboard.WasKeyJustPressed(Keys.Down) || keyboard.WasKeyJustPressed(Keys.S) ||
                 pad.WasButtonJustPressed(Buttons.DPadDown) || (stick.Y == 1 && previousStick.Y != stick.Y))
            MoveSelection(1);
        else if (keyboard.WasKeyJustPressed(Keys.Left) || keyboard.WasKeyJustPressed(Keys.A) ||
                 pad.WasButtonJustPressed(Buttons.DPadLeft) || (stick.X == -1 && previousStick.X != stick.X))
            MoveSelection(-1, horizontal: true);
        else if (keyboard.WasKeyJustPressed(Keys.Right) || keyboard.WasKeyJustPressed(Keys.D) ||
                 pad.WasButtonJustPressed(Buttons.DPadRight) || (stick.X == 1 && previousStick.X != stick.X))
            MoveSelection(1, horizontal: true);

        if (_selected >= 0 && _selected < _options.Length &&
            (keyboard.WasKeyJustPressed(Keys.Enter) || pad.WasButtonJustPressed(Buttons.A)))
            Activate(_selected);
    }

    private bool UpdateMouse()
    {
        if (!Core.Instance.IsActive)
        {
            _pressedButton = -1;
            _draggingVolume = false;
            return false;
        }

        var mouse = Core.Input.Mouse;
        if (_panel == null && RowCount > MaxVisibleRows && mouse.ScrollWheelDelta != 0)
        {
            int direction = mouse.ScrollWheelDelta < 0 ? 1 : -1;
            _firstVisibleRow = Math.Clamp(_firstVisibleRow + direction, 0, RowCount - MaxVisibleRows);
            int first = _firstVisibleRow * _columns;
            int last = Math.Min(GridButtonCount, (_firstVisibleRow + MaxVisibleRows) * _columns) - 1;
            if (_selected < GridButtonCount && (_selected < first || _selected > last))
                Select(Math.Clamp(_selected, first, last));
            _pressedButton = -1;
            return false;
        }

        bool pressed = mouse.WasButtonJustPressed(MouseButton.Left);
        bool released = mouse.WasButtonJustReleased(MouseButton.Left);
        bool overVolume = _volume?.Contains(mouse.Position) == true;
        if (_draggingVolume || (pressed && overVolume))
        {
            _pressedButton = -1;
            _draggingVolume = mouse.IsButtonDown(MouseButton.Left);
            if (!VolumeSelected)
                Select(_options.Length, playSound: false);
            _volume.SetFromPointer(mouse.X);
            return true;
        }

        if (!mouse.WasMoved && !pressed && !released)
            return false;

        if (overVolume && !VolumeSelected)
            Select(_options.Length);

        int hoveredButton = FindClickableButtonAt(mouse.Position);
        if (hoveredButton >= 0)
            Select(hoveredButton);

        if (pressed)
            _pressedButton = hoveredButton;
        if (!released)
            return false;

        int clicked = _pressedButton;
        _pressedButton = -1;
        if (clicked < 0 || clicked != hoveredButton)
            return false;

        Activate(clicked);
        return true;
    }

    private void Activate(int index)
    {
        var option = _options[index];
        GameSounds.Play(option.Closes ? "close1" : "select2", 0.42f);
        option.Activate();
    }

    private int FindClickableButtonAt(Point position)
    {
        for (int i = 0; i < _buttons.Length; i++)
        {
            var button = _buttons[i];
            if (!button.Visible || _options[i].Activate == null)
                continue;

            float x = _root.X + button.X;
            float y = _root.Y + button.Y;
            if (position.X >= x && position.X < x + button.Width && position.Y >= y && position.Y < y + button.Height)
                return i;
        }

        return -1;
    }

    public void Draw(GameTime gameTime)
    {
        _background.Draw(Core.SpriteBatch, gameTime.TotalGameTime);
        UpdateLayout();
        Point mousePosition = Core.Input.Mouse.Position;
        if (Core.Instance is Game1 game && game.IsActive &&
            (_draggingVolume || _volume?.Contains(mousePosition) == true || FindClickableButtonAt(mousePosition) >= 0))
            game.RequestHandCursor();
        _controls?.Update();
        GumService.Default.Draw();
    }

    private void UpdateLayout()
    {
        var view = Core.GraphicsDevice.Viewport;
        var size = new Point(view.Width, view.Height);
        float controlsHeight = _controls?.Height ?? 0f;
        if (_size == size && _controlsHeight == controlsHeight && _layoutFirstVisibleRow == _firstVisibleRow)
            return;

        _size = size;
        _controlsHeight = controlsHeight;
        if (_panel == null)
        {
            int availableColumns = size.X >= 600 ? 3 : size.X >= 380 ? 2 : 1;
            _columns = Math.Min(availableColumns, Math.Min(_maxColumns, Math.Max(1, GridButtonCount)));
            KeepSelectionVisible();
            _layoutFirstVisibleRow = _firstVisibleRow;

            const float compactButtonWidth = 112f;
            float titleHeight = _titleLogo == null ? 48f : LogoWidth * _titleLogo.Texture.Height / _titleLogo.Texture.Width;
            float firstButtonTop = titleHeight + (_titleLogo == null ? 24f : 18f);
            float buttonWidth = _columns == 1 ? 174f : compactButtonWidth;
            float gridWidth = _columns * buttonWidth + (_columns - 1) * ColumnGap;
            float menuWidth = Math.Max(328f, gridWidth);
            int visibleRows = Math.Min(RowCount, MaxVisibleRows);
            float gridHeight = firstButtonTop + 41 * (visibleRows - 1) + 32f;
            float footerTop = gridHeight + 18f;
            float menuHeight = _hasFooter ? footerTop + 32f : gridHeight;
            float mainScale = Math.Min(2f, Math.Min(size.X / (menuWidth + 24f), size.Y / (menuHeight + 36f)));
            float menuAreaHeight = size.Y;
            float volumeScale = Math.Min(mainScale, 1.5f);
            float volumeWidth = 148f * volumeScale;
            float volumeMargin = 16f * volumeScale;
            float volumeX = size.X - volumeMargin - volumeWidth;
            float volumeY = size.Y - volumeMargin - VolumeSlider.Height * volumeScale;
            float gap = 8f * volumeScale;
            if (_volume != null && volumeX < (size.X + menuWidth * mainScale) / 2 + gap &&
                volumeY < (size.Y + menuHeight * mainScale) / 2 + gap)
            {
                menuAreaHeight = volumeY - gap;
                mainScale = Math.Min(mainScale, menuAreaHeight / (menuHeight + 36f));
            }

            float width = menuWidth * mainScale;
            float height = menuHeight * mainScale;
            UiStyle.Place(_root, (size.X - width) / 2, (menuAreaHeight - height) / 2, width, height);
            if (_titleLogo == null)
            {
                _title.FontScale = 2.5f * mainScale;
                UiStyle.Place(_title, 0, 0, width, titleHeight * mainScale);
            }
            else
            {
                float logoWidth = LogoWidth * mainScale;
                UiStyle.Place(_titleLogo, (width - logoWidth) / 2, 0, logoWidth, titleHeight * mainScale);
            }
            LayoutButtons((menuWidth - gridWidth) / 2, firstButtonTop, buttonWidth, mainScale,
                _firstVisibleRow, visibleRows);
            if (_hasFooter)
                PlaceButton(GridButtonCount, (menuWidth - compactButtonWidth) / 2, footerTop, compactButtonWidth, mainScale);
            _volume?.Layout(volumeX - _root.X, volumeY - _root.Y, volumeWidth, volumeScale);
            if (_credit != null)
            {
                float creditHeight = 16f * volumeScale;
                _credit.FontScale = 0.75f * volumeScale;
                UiStyle.Place(_credit, volumeMargin - _root.X,
                    size.Y - volumeMargin - creditHeight - _root.Y, 160f * volumeScale, creditHeight);
            }
            return;
        }

        bool sideBySide = size.X >= 660;
        float pauseMenuHeight = 76 + 41 * _options.Length;
        float pauseVolumeTop = pauseMenuHeight - 10f;
        if (_volume != null)
            pauseMenuHeight += VolumeSlider.Height + 4f;
        float panelHeight = pauseMenuHeight + (sideBySide ? 0f : controlsHeight + 5f);
        float panelWidth = sideBySide ? 454f : 252f;
        float scale = Math.Min(2.25f, Math.Min(size.X / (panelWidth + 24f), size.Y / (panelHeight + 36f)));
        UiStyle.Place(_root, (size.X - panelWidth * scale) / 2, (size.Y - panelHeight * scale) / 2,
            panelWidth * scale, panelHeight * scale);
        UiStyle.Place(_panel, 0, 0, panelWidth * scale, panelHeight * scale);
        _panel.BorderScale = scale;
        _title.FontScale = scale * 1.4f;
        UiStyle.Place(_title, 0, 12 * scale, 252 * scale, 45 * scale);
        LayoutButtons(18, 63, 216, scale);
        _volume?.Layout(18 * scale, pauseVolumeTop * scale, 216 * scale, scale);

        if (sideBySide)
            _controls.Layout(252 * scale, 12 * scale, 184 * scale, scale);
        else
            _controls.Layout(18 * scale, (pauseMenuHeight - 3) * scale, 216 * scale, scale);
    }

    private void LayoutButtons(float left, float top, float width, float scale, int firstRow = 0, int rows = int.MaxValue)
    {
        for (int i = 0; i < GridButtonCount; i++)
        {
            int row = i / _columns - firstRow;
            bool visible = row >= 0 && row < rows;
            _buttons[i].Visible = _labels[i].Visible = visible;
            if (!visible)
                continue;

            float x = left + i % _columns * (width + ColumnGap);
            float y = top + 41 * row;
            PlaceButton(i, x, y, width, scale);
        }
    }

    private void PlaceButton(int index, float x, float y, float width, float scale)
    {
        UiStyle.Place(_buttons[index], x * scale, y * scale, width * scale, 32 * scale);
        UiStyle.Place(_labels[index], x * scale, y * scale, width * scale, 30 * scale);
        _buttons[index].BorderScale = _labels[index].FontScale = scale;
    }

    public void Dispose()
    {
        _root.Parent = null;
        _background.Dispose();
    }
}
