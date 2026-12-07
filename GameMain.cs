
using Engine.Camera;
using Engine.Core.Math;
using Engine.Core.Time;
using Engine.ECS.Components;
using Engine.ECS.Entities;
using Engine.Graphics.Commands;
using Engine.Graphics.DebugGraphics;
using Engine.Input;
using Engine.Runtime;

namespace GameProject;

internal sealed class GameMain : EngineGame
{
    private const float MovementSpeed = 5.0f;

    private const float ArenaMinX = -48.0f;
    private const float ArenaMinY = -27.0f;
    private const float ArenaWidth = 96.0f;
    private const float ArenaHeight = 54.0f;

    private const float PlayerRadius = 0.5f;

    private static readonly Fixed32 MinPlayerX =
        Fixed32.FromFloat(ArenaMinX + PlayerRadius);

    private static readonly Fixed32 MaxPlayerX =
        Fixed32.FromFloat(ArenaMinX + ArenaWidth - PlayerRadius);

    private static readonly Fixed32 MinPlayerY =
        Fixed32.FromFloat(ArenaMinY + PlayerRadius);

    private static readonly Fixed32 MaxPlayerY =
        Fixed32.FromFloat(ArenaMinY + ArenaHeight - PlayerRadius);

    private readonly Camera2D _camera;

    private readonly InputAction _moveUp;
    private readonly InputAction _moveDown;
    private readonly InputAction _moveLeft;
    private readonly InputAction _moveRight;

    private EntityId _player;

    public GameMain(
        EngineRuntime runtime,
        InputAction moveUp,
        InputAction moveDown,
        InputAction moveLeft,
        InputAction moveRight)
        : base(runtime)
    {
        _camera = runtime.Services.Camera;

        _moveUp = moveUp;
        _moveDown = moveDown;
        _moveLeft = moveLeft;
        _moveRight = moveRight;
    }

    protected override void OnInitialize()
    {
        _player = Runtime.EcsWorld.CreateEntity();

        Runtime.EcsWorld.Add(
            _player,
            new WorldTransform2D(
                new FixedVector2(
                    Fixed32.Zero,
                    Fixed32.FromInt(-10))));

        // Сначала масштаб, затем границы мира:
        // Camera2D использует Zoom при ограничении позиции.
        _camera.Zoom = 24.0f;

        _camera.SetWorldLimit(
            new Rectangle(
                ArenaMinX,
                ArenaMinY,
                ArenaWidth,
                ArenaHeight));

        _camera.Position =
            new Vector2(0.0f, -10.0f);

        Console.WriteLine(
            "FantasyGame initialized.");
    }

    protected override void OnUpdate(TimeSnapshot time)
    {
        var input = Runtime.Services.Input;

        var direction = FixedVector2.Zero;

        if (input.IsDown(_moveUp))
        {
            direction += new FixedVector2(
                Fixed32.Zero,
                Fixed32.One);
        }

        if (input.IsDown(_moveDown))
        {
            direction += new FixedVector2(
                Fixed32.Zero,
                -Fixed32.One);
        }

        if (input.IsDown(_moveLeft))
        {
            direction += new FixedVector2(
                -Fixed32.One,
                Fixed32.Zero);
        }

        if (input.IsDown(_moveRight))
        {
            direction += new FixedVector2(
                Fixed32.One,
                Fixed32.Zero);
        }

        var deltaSeconds =
            (float)time.Delta.TotalSeconds;

        if (direction.LengthSquared() > Fixed32.Zero)
        {
            // Нормализация исключает ускорение по диагонали.
            direction = direction.Normalize();

            var displacement =
                direction *
                Fixed32.FromFloat(
                    MovementSpeed * deltaSeconds);

            ref var transform =
                ref Runtime.EcsWorld.Get<WorldTransform2D>(
                    _player);

            var nextPosition =
                transform.Position + displacement;

            // Ограничиваем положение центра игрока,
            // оставляя его радиус внутри арены.
            transform.Position = new FixedVector2(
                Fixed32.Clamp(
                    nextPosition.X,
                    MinPlayerX,
                    MaxPlayerX),

                Fixed32.Clamp(
                    nextPosition.Y,
                    MinPlayerY,
                    MaxPlayerY));
        }

        var playerPosition =
            Runtime.EcsWorld.GetReadOnly<WorldTransform2D>(
                _player).Position;

        _camera.Follow(
            new Vector2(
                playerPosition.X.ToFloat(),
                playerPosition.Y.ToFloat()),
            deltaSeconds,
            smoothTime: 0.15f);
    }

    protected override void OnRender(double interpolationAlpha)
    {
        var graphics = Runtime.Services.Graphics;

        // Граница арены.
        graphics.Submit(
            new DrawDebugRectangleCommand(
                new Vector2(ArenaMinX, ArenaMinY),
                new Vector2(ArenaWidth, ArenaHeight),
                DebugColor.White,
                Filled: false,
                Space: DebugRenderSpace.World));

        // Временные геометрические ориентиры.
        graphics.Submit(
            new DrawDebugRectangleCommand(
                new Vector2(-20.0f, 4.0f),
                new Vector2(4.0f, 3.0f),
                new DebugColor(100, 100, 100),
                Filled: true,
                Space: DebugRenderSpace.World));

        graphics.Submit(
            new DrawDebugRectangleCommand(
                new Vector2(15.0f, -3.0f),
                new Vector2(3.0f, 7.0f),
                new DebugColor(100, 100, 100),
                Filled: true,
                Space: DebugRenderSpace.World));

        // Будущая тренировочная мишень.
        graphics.Submit(
            new DrawDebugCircleCommand(
                new Vector2(18.0f, 14.0f),
                1.0f,
                DebugColor.Yellow,
                Filled: false,
                Space: DebugRenderSpace.World));

        // Будущее место восстановления маны.
        graphics.Submit(
            new DrawDebugCircleCommand(
                new Vector2(-35.0f, -18.0f),
                1.1f,
                DebugColor.Blue,
                Filled: true,
                Space: DebugRenderSpace.World));

        // Игрок.
        var playerPosition =
            Runtime.EcsWorld.GetReadOnly<WorldTransform2D>(
                _player).Position;

        graphics.Submit(
            new DrawDebugCircleCommand(
                new Vector2(
                    playerPosition.X.ToFloat(),
                    playerPosition.Y.ToFloat()),
                PlayerRadius,
                DebugColor.Green,
                Filled: true,
                Space: DebugRenderSpace.World));

        // Подсказка управления.
        graphics.Submit(
            new DrawDebugTextCommand(
                "Move: WASD / Arrow keys",
                new Vector2(16.0f, 16.0f),
                DebugColor.White,
                Scale: 1.5f,
                Space: DebugRenderSpace.Screen));
    }

    protected override void OnShutdown()
    {
        Console.WriteLine(
            "FantasyGame stopped.");
    }
}
