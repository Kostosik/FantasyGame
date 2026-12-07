
using Engine.Camera;
using Engine.Core.Math;
using Engine.Core.Time;
using Engine.ECS.Components;
using Engine.ECS.Entities;
using Engine.Graphics.Commands;
using Engine.Graphics.DebugGraphics;
using Engine.Input;
using Engine.Runtime;
using GameProject.Input;
using GameProject.Magic;

namespace GameProject;

internal sealed class GameMain : EngineGame
{
    private readonly MagicSpellBuilder _magicBuilder = new();

    private readonly MagicCompatibilityEvaluator
        _compatibilityEvaluator = new();

    private readonly MagicManaCostCalculator
        _manaCostCalculator = new();

    private IReadOnlyList<MagicWordDefinition> _magicOptions =
        Array.Empty<MagicWordDefinition>();

    private int _selectedMagicOptionIndex;

    private MagicCompatibilityResult? _lastCompatibilityResult;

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

    private readonly GameInputMap _input;

    private EntityId _player;

    public GameMain(EngineRuntime runtime, GameInputMap input)
        : base(runtime)
    {
        ArgumentNullException.ThrowIfNull(input);

        _camera = runtime.Services.Camera;
        _input = input;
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
        RefreshMagicOptions();
    }

    protected override void OnUpdate(TimeSnapshot time)
    {
        var input = Runtime.Services.Input;

        var direction = FixedVector2.Zero;

        if (input.IsDown(_input.MoveUp))
        {
            direction += new FixedVector2(
                Fixed32.Zero,
                Fixed32.One);
        }

        if (input.IsDown(_input.MoveDown))
        {
            direction += new FixedVector2(
                Fixed32.Zero,
                -Fixed32.One);
        }

        if (input.IsDown(_input.MoveLeft))
        {
            direction += new FixedVector2(
                -Fixed32.One,
                Fixed32.Zero);
        }

        if (input.IsDown(_input.MoveRight))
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
        UpdateMagicDebugInput(input);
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

        // Временные визуальные прототипы форм магии.
        // Располагаются относительно игрока, чтобы оставаться видимыми при движении камеры.

        var previewCenter = new Vector2(
            playerPosition.X.ToFloat(),
            playerPosition.Y.ToFloat() + 4.0f);

        // 1. Сфера — круглая область.
        var sphereCenter = previewCenter + new Vector2(-5.0f, 0.0f);

        graphics.Submit(
            new DrawDebugCircleCommand(
                sphereCenter,
                1.2f,
                DebugColor.White,
                Filled: false,
                Segments: 32,
                Space: DebugRenderSpace.World));

        // 2. Стена — вытянутая прямоугольная область.
        graphics.Submit(
            new DrawDebugRectangleCommand(
                previewCenter + new Vector2(-2.0f, -0.45f),
                new Vector2(4.0f, 0.9f),
                DebugColor.White,
                Filled: false,
                Space: DebugRenderSpace.World));

        // 3. Шторм — круглая область с внутренней структурой.
        var stormCenter = previewCenter + new Vector2(5.0f, 0.0f);

        graphics.Submit(
            new DrawDebugCircleCommand(
                stormCenter,
                1.8f,
                DebugColor.White,
                Filled: false,
                Segments: 32,
                Space: DebugRenderSpace.World));

        graphics.Submit(
            new DrawDebugCircleCommand(
                stormCenter,
                1.0f,
                DebugColor.White,
                Filled: false,
                Segments: 24,
                Space: DebugRenderSpace.World));

        // Внутренние линии шторма.
        graphics.Submit(
            new DrawDebugLineCommand(
                stormCenter + new Vector2(-1.2f, -0.8f),
                stormCenter + new Vector2(1.2f, 0.8f),
                DebugColor.White,
                DebugRenderSpace.World));

        graphics.Submit(
            new DrawDebugLineCommand(
                stormCenter + new Vector2(-1.2f, 0.8f),
                stormCenter + new Vector2(1.2f, -0.8f),
                DebugColor.White,
                DebugRenderSpace.World));

        // Временное визуальное представление элемента Огня.
        var fireColor = new DebugColor(220, 75, 20);
        var fireHighlight = new DebugColor(255, 180, 40);

        // Сфера: огненное содержимое внутри прежнего контура.
        graphics.Submit(
            new DrawDebugCircleCommand(
                sphereCenter,
                0.8f,
                fireColor,
                Filled: true,
                Segments: 24,
                Space: DebugRenderSpace.World));

        graphics.Submit(
            new DrawDebugCircleCommand(
                sphereCenter,
                0.3f,
                fireHighlight,
                Filled: true,
                Segments: 16,
                Space: DebugRenderSpace.World));

        // Стена: огненное заполнение внутри прежней геометрии.
        graphics.Submit(
            new DrawDebugRectangleCommand(
                previewCenter + new Vector2(-1.85f, -0.3f),
                new Vector2(3.7f, 0.6f),
                fireColor,
                Filled: true,
                Space: DebugRenderSpace.World));

        // Условные языки пламени.
        for (var i = 0; i < 4; i++)
        {
            var x = previewCenter.X - 1.4f + i * 0.9f;

            graphics.Submit(
                new DrawDebugLineCommand(
                    new Vector2(x, previewCenter.Y - 0.2f),
                    new Vector2(x + 0.3f, previewCenter.Y + 0.2f),
                    fireHighlight,
                    DebugRenderSpace.World));
        }

        // Шторм: огненное содержимое внутри структуры шторма.
        graphics.Submit(
            new DrawDebugCircleCommand(
                stormCenter,
                0.65f,
                fireColor,
                Filled: true,
                Segments: 24,
                Space: DebugRenderSpace.World));

        graphics.Submit(
            new DrawDebugCircleCommand(
                stormCenter,
                0.25f,
                fireHighlight,
                Filled: true,
                Segments: 16,
                Space: DebugRenderSpace.World));

        // Подсказка управления.
        graphics.Submit(
            new DrawDebugTextCommand(
                "Move: WASD / Arrow keys",
                new Vector2(16.0f, 16.0f),
                DebugColor.White,
                Scale: 1.5f,
                Space: DebugRenderSpace.Screen));
        RenderMagicDebugPanel(graphics);
    }

    protected override void OnShutdown()
    {
        Console.WriteLine(
            "FantasyGame stopped.");
    }

    private void RenderMagicDebugPanel(
    IGraphicsDevice graphics)
    {
        var line = 0;

        void DrawLine(string text, DebugColor color)
        {
            graphics.Submit(
                new DrawDebugTextCommand(
                    text,
                    new Vector2(16.0f, 48.0f + line * 22.0f),
                    color,
                    Scale: 1.5f,
                    Space: DebugRenderSpace.Screen));

            line++;
        }

        var spellText = _magicBuilder.Words.Count == 0
            ? "(empty)"
            : string.Join(
                " -> ",
                _magicBuilder.Words.Select(word => word.DisplayName));

        DrawLine("MAGIC DEBUG", DebugColor.Yellow);
        DrawLine($"Spell: {spellText}", DebugColor.White);

        var allowedText = _magicOptions.Count == 0
            ? "(none)"
            : string.Join(
                ", ",
                _magicOptions.Select(word => word.DisplayName));

        DrawLine($"Allowed: {allowedText}", DebugColor.White);

        if (_magicOptions.Count > 0)
        {
            DrawLine(
                $"Selected: {_magicOptions[_selectedMagicOptionIndex].DisplayName}",
                DebugColor.Green);
        }

        DrawLine(
            $"Structure: {(_magicBuilder.IsComplete ? "Complete" : "Incomplete")}",
            DebugColor.White);

        var compatibilityText = _lastCompatibilityResult?.Status switch
        {
            MagicCompatibilityStatus.Compatible => "Compatible",
            MagicCompatibilityStatus.Incompatible => "Incompatible",
            MagicCompatibilityStatus.NotEvaluated => "Not evaluated",
            _ => "Not checked"
        };

        DrawLine(
            $"Compatibility: {compatibilityText}",
            _lastCompatibilityResult?.Status ==
                MagicCompatibilityStatus.Incompatible
                    ? DebugColor.Red
                    : DebugColor.White);

        if (_lastCompatibilityResult?.Reason is string reason)
            DrawLine(reason, DebugColor.Yellow);

        var manaCost = _magicBuilder.IsComplete
            ? _manaCostCalculator.Calculate(_magicBuilder).ToString()
            : "-";

        DrawLine($"Mana cost: {manaCost}", DebugColor.White);

        DrawLine("Tab: Select | Space: Add", DebugColor.White);
        DrawLine("Backspace: Undo | R: Reset", DebugColor.White);
        DrawLine("Enter: Evaluate", DebugColor.White);
    }

    private void UpdateMagicDebugInput(Engine.Input.IInput input)
    {
        if (input.IsPressed(_input.MagicReset))
        {
            _magicBuilder.Reset();
            RefreshMagicOptions();
            return;
        }

        if (input.IsPressed(_input.MagicRemoveWord))
        {
            if (_magicBuilder.RemoveLast())
                RefreshMagicOptions();
        }

        if (input.IsPressed(_input.MagicNextWord) &&
            _magicOptions.Count > 0)
        {
            _selectedMagicOptionIndex =
                (_selectedMagicOptionIndex + 1) %
                _magicOptions.Count;
        }

        if (input.IsPressed(_input.MagicAddWord) &&
            _magicOptions.Count > 0)
        {
            var selectedWord =
                _magicOptions[_selectedMagicOptionIndex];

            if (_magicBuilder.TryAdd(selectedWord.Id))
                RefreshMagicOptions();
        }

        if (input.IsPressed(_input.MagicEvaluate))
        {
            _lastCompatibilityResult =
                _compatibilityEvaluator.Evaluate(_magicBuilder);
        }
    }

    private void RefreshMagicOptions()
    {
        _magicOptions = _magicBuilder
            .GetAllowedNextWords()
            .OrderBy(word => word.Id)
            .ToArray();

        _selectedMagicOptionIndex = 0;
        _lastCompatibilityResult = null;
    }
}
