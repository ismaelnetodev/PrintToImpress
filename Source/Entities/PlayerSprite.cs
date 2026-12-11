using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace PrintToImpress.Entities;

internal sealed class PlayerSprite
{
    private const int FrameSize = 16;
    private const int WalkFrameCount = 6;
    private const float WalkFramesPerSecond = 8f;
    private const float WalkCycleDuration = WalkFrameCount / WalkFramesPerSecond;

    // The directional sheet stores right, left, then up from top to bottom.
    private enum Facing { Down = -1, Right, Left, Up }

    private readonly Texture2D _frontIdle;
    private readonly Texture2D _frontWalk;
    private readonly Texture2D _directionalWalk;
    private Facing _facing = Facing.Down;
    private bool _moving;
    private float _walkTime;

    public Point FacingDirection => _facing switch
    {
        Facing.Right => new Point(1, 0),
        Facing.Left => new Point(-1, 0),
        Facing.Up => new Point(0, -1),
        _ => new Point(0, 1)
    };

    public PlayerSprite(ContentManager content)
    {
        _frontIdle = content.Load<Texture2D>("Characters/robot-idle");
        _frontWalk = content.Load<Texture2D>("Characters/robot-walk");
        _directionalWalk = content.Load<Texture2D>("Characters/robot-directional-walk");
    }

    public void Update(Vector2 displacement, float elapsedSeconds)
    {
        _moving = displacement != Vector2.Zero;
        if (!_moving)
            return;

        _facing = displacement switch
        {
            { X: > 0 } => Facing.Right,
            { X: < 0 } => Facing.Left,
            { Y: < 0 } => Facing.Up,
            _ => Facing.Down,
        };
        _walkTime = (_walkTime + elapsedSeconds) % WalkCycleDuration;
    }

    public void Draw(SpriteBatch batch, Vector2 position)
    {
        // The first frame in each directional row is also its idle pose.
        int frame = _moving ? (int)(_walkTime * WalkFramesPerSecond) : 0;
        if (_facing == Facing.Down)
        {
            var frontFrame = new Rectangle(frame * FrameSize, 0, FrameSize, FrameSize);
            batch.Draw(_moving ? _frontWalk : _frontIdle, position, frontFrame, Color.White);
            return;
        }

        var directionalFrame = new Rectangle(frame * FrameSize, (int)_facing * FrameSize, FrameSize, FrameSize);
        batch.Draw(_directionalWalk, position, directionalFrame, Color.White);
    }
}
