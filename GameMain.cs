
using Engine.Camera;
using Engine.Core.Assets;
using Engine.Core.Math;
using Engine.Core.Time;
using Engine.ECS.Components;
using Engine.ECS.Entities;
using Engine.Graphics.Commands;
using Engine.Graphics.DebugGraphics;
using Engine.Graphics.Fonts;
using Engine.Hosting.Desktop;
using Engine.Input;
using Engine.Physics.Components;
using Engine.Physics.Queries;
using Engine.Physics.Shapes;
using Engine.Runtime;
using Engine.UI.Core;
using Engine.UI.Styling;
using GameProject.Arena;
using GameProject.Input;
using GameProject.Interactions;
using GameProject.Magic;
using GameProject.UI;
using GameProject.WorldObjects.Flammability;

namespace GameProject;

internal sealed class GameMain : EngineGame
{
    private readonly DesktopGameHostContext _hostContext;

    private SpellProjectileSystem? _spellProjectileSystem;

    private InteractionSystem? _interactionSystem;
    private InteractionReactionApplierRegistry? _reactionAppliers;

    private IDisposable? _trainingTargetHandlerRegistration;
    private IDisposable? _trainingTargetApplierRegistration;
    private IDisposable? _trainingTargetExtinguishingApplierRegistration;

    private EntityId _trainingTarget;
    private UiSystem? _ui;
    private MagicHud? _magicHud;

    private readonly MagicSpellBuilder _magicBuilder = new();
    private readonly SpellVisualSystem _spellVisualSystem = new();
    private readonly MagicCompatibilityEvaluator _compatibilityEvaluator = new();
    private readonly MagicManaPool _manaPool = new();
    private readonly MagicManaCostCalculator
        _manaCostCalculator = new();
    private string? _lastCastMessage;
    private IReadOnlyList<MagicWordDefinition> _magicOptions =
        Array.Empty<MagicWordDefinition>();

    private int _selectedMagicOptionIndex;

    private MagicCompatibilityResult? _lastCompatibilityResult;

    private const float MovementSpeed = 5.0f;

    private const float ArenaMinX = -48.0f;
    private const float ArenaMinY = -27.0f;
    private const float ArenaWidth = 96.0f;
    private const float ArenaHeight = 54.0f;

    private const float ManaSourceX = -35.0f;
    private const float ManaSourceY = -18.0f;

    private const float ManaSourceVisualRadius = 1.1f;
    private const float ManaSourceInteractionRadius = 2.0f;
    private bool _isNearManaSource;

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
    private Vector2 _playerFacingDirection = new Vector2(0f, 1f);
    private readonly GameInputMap _input;

    private EntityId _player;

    public GameMain(
        DesktopGameHostContext context,
        GameInputMap input)
        : base(
            (context ?? throw new ArgumentNullException(nameof(context)))
            .Runtime)
    {
        ArgumentNullException.ThrowIfNull(input);

        _hostContext = context;
        _camera = context.Camera;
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

        _trainingTarget = Runtime.EcsWorld.CreateEntity();

        Runtime.EcsWorld.Add(
            _trainingTarget,
            new WorldTransform2D(
                new FixedVector2(
                    Fixed32.FromInt(18),
                    Fixed32.FromInt(14))));
        Runtime.EcsWorld.Add(
    _trainingTarget,
    new FlammableObjectState());

        Runtime.EcsWorld.Add(
            _trainingTarget,
            new Collider2D(
                new CircleShape2D(Fixed32.FromInt(1))));

        var physicsQuery = new PhysicsQuery2D(Runtime.EcsWorld);

        _spellProjectileSystem = new SpellProjectileSystem(physicsQuery);

        _interactionSystem = new InteractionSystem(Runtime.EcsWorld);
        _reactionAppliers = new InteractionReactionApplierRegistry();

        _trainingTargetHandlerRegistration =
            _interactionSystem.RegisterHandler(
                _trainingTarget,
                new FlammableObjectInteractionHandler(
                    Runtime.EcsWorld));

        _trainingTargetApplierRegistration =
            _reactionAppliers.Register(
                new FlammableObjectIgnitionApplier(
                    Runtime.EcsWorld));

        _trainingTargetExtinguishingApplierRegistration =
            _reactionAppliers.Register(
                new FlammableObjectExtinguishingApplier(
                    Runtime.EcsWorld));

        _spellProjectileSystem.Impacted += OnSpellProjectileImpacted;

        var stoneObstacle = Runtime.EcsWorld.CreateEntity();

        Runtime.EcsWorld.Add(
            stoneObstacle,
            new WorldTransform2D(
                new FixedVector2(
                    Fixed32.FromFloat(16.5f),
                    Fixed32.FromFloat(0.5f))));

        Runtime.EcsWorld.Add(
            stoneObstacle,
            new Collider2D(
                new AabbShape2D(
                    new FixedVector2(
                        Fixed32.FromInt(3),
                        Fixed32.FromInt(7)))));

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
        InitializeUi();
    }

    protected override void OnUpdate(TimeSnapshot time)
    {
        var input = Runtime.Services.Input;

        var direction = FixedVector2.Zero;
        if (_ui?.Focus.FocusedWidget is null)
        {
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
        }

        var deltaSeconds =
            (float)time.Delta.TotalSeconds;

        _spellProjectileSystem?.Update(deltaSeconds);
        _spellVisualSystem.Update(deltaSeconds);

        if (direction.LengthSquared() > Fixed32.Zero)
        {
            // Нормализация исключает ускорение по диагонали.
            direction = direction.Normalize();

            _playerFacingDirection = new Vector2(
                direction.X.ToFloat(),
                direction.Y.ToFloat());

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
        UpdateManaSourceInteraction(input, playerPosition);
        UpdateMagicDebugInput(input);

        UpdateMagicHud();
        _ui?.Update(time.Delta.TotalSeconds);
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

        if (Runtime.EcsWorld
    .GetReadOnly<FlammableObjectState>(_trainingTarget)
    .IsBurning)
        {
            var center = new Vector2(18.0f, 14.0f);

            graphics.Submit(
                new DrawDebugCircleCommand(
                    center,
                    0.55f,
                    new DebugColor(230, 70, 15),
                    Filled: true,
                    Segments: 20));

            graphics.Submit(
                new DrawDebugCircleCommand(
                    center + new Vector2(0.0f, 0.65f),
                    0.3f,
                    new DebugColor(255, 170, 30),
                    Filled: true,
                    Segments: 16));
        }

        // Место восстановления маны.
        graphics.Submit(
            new DrawDebugCircleCommand(
                new Vector2(ManaSourceX, ManaSourceY),
                ManaSourceVisualRadius,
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

        var arrowStart = new Vector2(
    playerPosition.X.ToFloat(),
    playerPosition.Y.ToFloat())
    + _playerFacingDirection * 0.65f;

        var arrowTip = arrowStart + _playerFacingDirection * 1.6f;
        var arrowSide = new Vector2(
    -_playerFacingDirection.Y,
    _playerFacingDirection.X) * 0.3f;

        graphics.Submit(new DrawDebugLineCommand(
            arrowStart,
            arrowTip,
            DebugColor.Yellow));

        graphics.Submit(new DrawDebugLineCommand(
            arrowTip,
            arrowTip - _playerFacingDirection * 0.5f + arrowSide,
            DebugColor.Yellow));

        graphics.Submit(new DrawDebugLineCommand(
            arrowTip,
            arrowTip - _playerFacingDirection * 0.5f - arrowSide,
            DebugColor.Yellow));

        // Подсказка управления.
        graphics.Submit(
            new DrawDebugTextCommand(
                "Move: WASD / Arrow keys",
                new Vector2(16.0f, 16.0f),
                DebugColor.White,
                Scale: 1.5f,
                Space: DebugRenderSpace.Screen));

        if (_spellProjectileSystem is not null)
        {
            foreach (var projectile in _spellProjectileSystem.Projectiles)
            {
                _spellVisualSystem.RenderProjectile(
                    graphics,
                    projectile.Element,
                    new Vector2(
                        projectile.Position.X.ToFloat(),
                        projectile.Position.Y.ToFloat()));
            }
        }

        _spellVisualSystem.Render(graphics);
        RenderMagicDebugPanel(graphics);
        _ui?.Render();
    }

    private static Vector2 NormalizeOrDefault(Vector2 value, Vector2 fallback)
    {
        float lengthSquared = value.X * value.X + value.Y * value.Y;

        if (lengthSquared < 0.0001f)
            return fallback;

        float inverseLength = 1f / MathF.Sqrt(lengthSquared);

        return new Vector2(
            value.X * inverseLength,
            value.Y * inverseLength);
    }

    protected override void OnShutdown()
    {
        _hostContext.Resized -= OnHostResized;
        Console.WriteLine(
            "FantasyGame stopped.");

        if (_spellProjectileSystem is not null)
            _spellProjectileSystem.Impacted -= OnSpellProjectileImpacted;

        _trainingTargetHandlerRegistration?.Dispose();
        _trainingTargetApplierRegistration?.Dispose();

        _interactionSystem?.Dispose();
        _reactionAppliers?.Dispose();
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
        if (_lastCastMessage is not null)
            DrawLine(_lastCastMessage, DebugColor.Yellow);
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
        DrawLine(
            $"Mana: {_manaPool.Current} / {_manaPool.Maximum}",
            DebugColor.White);

        if (_isNearManaSource)
        {
            DrawLine("E: Restore mana", DebugColor.Blue);
        }

        DrawLine("Tab: Select | Space: Add", DebugColor.White);
        DrawLine("Backspace: Undo | R: Reset", DebugColor.White);
        DrawLine("Enter: Cast spell", DebugColor.White);
    }

    private void TryCastSpell()
    {
        if (!_magicBuilder.IsComplete)
        {
            _lastCompatibilityResult =
                _compatibilityEvaluator.Evaluate(_magicBuilder);

            _lastCastMessage = "Spell is incomplete. No mana spent.";
            return;
        }

        var cost = _manaCostCalculator.Calculate(_magicBuilder);

        if (_manaPool.Current < cost)
        {
            _lastCastMessage =
                $"Not enough mana. Required: {cost}, available: {_manaPool.Current}.";

            return;
        }

        _lastCompatibilityResult =
            _compatibilityEvaluator.Evaluate(_magicBuilder);

        if (!_manaPool.TrySpend(cost))
        {
            _lastCastMessage = "Not enough mana.";
            return;
        }

        if (!_lastCompatibilityResult.IsCompatible)
        {
            _lastCastMessage =
                $"Spell failed. Lost {cost} mana. " +
                _lastCompatibilityResult.Reason;

            return;
        }

        var playerPosition =
            Runtime.EcsWorld.GetReadOnly<WorldTransform2D>(
                _player).Position;

        var direction = _playerFacingDirection;

        var spawnPosition = new Vector2(
            playerPosition.X.ToFloat(),
            playerPosition.Y.ToFloat())
            + direction * (PlayerRadius + 0.9f);

        if (_magicBuilder.Words[0].Id == MagicWordId.Sphere)
        {
            _spellProjectileSystem!.Spawn(
                _player,
                _magicBuilder.Words[1].Id,
                spawnPosition,
                direction);
        }
        else
        {
            _spellVisualSystem.Show(
                _magicBuilder,
                spawnPosition,
                direction);
        }

        _lastCastMessage = $"Spell applied. Spent {cost} mana.";
        _magicBuilder.Reset();
        RefreshMagicOptions();
    }

    private void OnSpellProjectileImpacted(
    SpellProjectileImpact impact)
    {
        var interaction = new Interaction(
            MagicInteractionTypes.ElementalImpact,
            impact.Source,
            impact.Hit.Entity,
            new MagicImpactPayload(impact.Element));

        var context = new InteractionContext(
            Direction: impact.Direction,
            Contact: new InteractionContact(
                impact.Hit.Point,
                impact.Hit.Normal));

        var result = _interactionSystem!.Evaluate(
            interaction,
            context);

        var appliedCount = _reactionAppliers!.Apply(
            interaction,
            context,
            result);

        if (appliedCount > 0)
        {
            var elementName =
                MagicCatalog.GetWord(impact.Element).DisplayName;

            _lastCastMessage = $"Target hit by {elementName}.";
        }
        else
        {
            _lastCastMessage =
                $"Sphere hit {impact.Hit.Entity}, but no reaction was registered.";
        }

        UpdateMagicHud();
    }

    private void UpdateManaSourceInteraction(
    Engine.Input.IInput input,
    FixedVector2 playerPosition)
    {
        var dx = playerPosition.X.ToFloat() - ManaSourceX;
        var dy = playerPosition.Y.ToFloat() - ManaSourceY;

        var distanceSquared = dx * dx + dy * dy;

        _isNearManaSource =
            distanceSquared <=
            ManaSourceInteractionRadius * ManaSourceInteractionRadius;

        if (!input.IsPressed(_input.Interact))
            return;

        if (!_isNearManaSource)
        {
            _lastCastMessage = "Mana source is out of reach.";
            return;
        }

        var wasFull = _manaPool.Current == _manaPool.Maximum;

        _manaPool.RestoreToFull();

        _lastCastMessage = wasFull
            ? "Mana is already full."
            : "Mana fully restored.";
    }

    private void UpdateMagicDebugInput(
    Engine.Input.IInput input)
    {
        if (_ui is null)
            return;

        if (input.IsPressed(_input.MagicNextWord))
        {
            _ui.Focus.MoveNext();
            return;
        }

        if (input.IsPressed(_input.MagicAddWord))
        {
            _ui.Focus.Activate();
            return;
        }

        if (input.IsPressed(_input.MagicRemoveWord))
        {
            OnMagicUndoRequested();
            return;
        }

        if (input.IsPressed(_input.MagicReset))
        {
            OnMagicResetRequested();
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

        _magicHud?.SetAvailableWords(_magicOptions);

        UpdateMagicHud();

        if (_ui?.Focus.FocusedWidget is not null &&
            _magicHud?.FirstAvailableControl is { } nextFocus)
        {
            _ui.Focus.SetFocus(nextFocus);
        }
    }

    private void InitializeUi()
    {
        var pointerInput = _hostContext.PointerInput
            ?? throw new InvalidOperationException(
                "FantasyGame requires pointer input for its UI.");

        var fontData = _hostContext.AssetSource.Load(
            new AssetPath("Fonts/ARIAL.TTF"));

        var defaultFont = _hostContext.Graphics.Fonts.Create(
            fontData,
            new FontDescription(24));

        var uiTheme = new UiTheme
        {
            DefaultFont = defaultFont
        };

        _ui = new UiSystem(
            _hostContext.Graphics,
            _hostContext.WindowWidth,
            _hostContext.WindowHeight,
            pointerInput,
            _hostContext.TextInput,
            _hostContext.Cursor,
            uiTheme);

        _magicHud = new MagicHud();

        _ui.Root.AddChild(_magicHud);

        _hostContext.Resized += OnHostResized;

        _magicHud.WordSelected += OnMagicWordSelected;
        _magicHud.UndoRequested += OnMagicUndoRequested;
        _magicHud.ResetRequested += OnMagicResetRequested;
        _magicHud.CastRequested += OnMagicCastRequested;

        _magicHud.SetAvailableWords(_magicOptions);

        UpdateMagicHud();
    }

    private void OnMagicWordSelected(MagicWordId wordId)
    {
        if (!_magicBuilder.TryAdd(wordId))
            return;

        _lastCastMessage = null;
        RefreshMagicOptions();
    }

    private void OnMagicUndoRequested()
    {
        if (!_magicBuilder.RemoveLast())
            return;

        _lastCastMessage = null;
        RefreshMagicOptions();
    }

    private void OnMagicResetRequested()
    {
        _magicBuilder.Reset();
        _lastCastMessage = null;
        RefreshMagicOptions();
    }

    private void OnMagicCastRequested()
    {
        TryCastSpell();
        UpdateMagicHud();
    }

    private void UpdateMagicHud()
    {
        if (_magicHud is null)
            return;

        var spellText = _magicBuilder.Words.Count == 0
            ? "Выберите форму"
            : string.Join(
                " > ",
                _magicBuilder.Words.Select(
                    word => word.DisplayName));

        _magicHud.SetSpellText(spellText);

        _magicHud.SetMana(
            _manaPool.Current,
            _manaPool.Maximum);

        _magicHud.SetManaCost(
            _magicBuilder.IsComplete
                ? _manaCostCalculator.Calculate(_magicBuilder)
                : null);

        _magicHud.SetCommandState(
            _magicBuilder.Words.Count > 0,
            _magicBuilder.IsComplete);

        var status = _isNearManaSource
            ? "E — восстановить ману"
            : _lastCastMessage ?? "Составьте заклинание из слов";

        _magicHud.SetStatus(status);
    }

    private void OnHostResized(int width, int height)
    {
        _ui?.Resize(width, height);
    }
}
