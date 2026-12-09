
using Engine.Core.Math;
using Engine.Graphics.Commands;
using Engine.Graphics.DebugGraphics;

namespace GameProject.Magic;

public sealed class SpellVisualSystem
{
    private const float VisualLifetimeSeconds = 1.0f;
    private readonly List<ActiveSpellVisual> _active = new();

    public void Show(
        MagicSpellBuilder spell,
        Vector2 position,
        Vector2 direction)
    {
        ArgumentNullException.ThrowIfNull(spell);
        var lengthSquared = direction.X * direction.X + direction.Y * direction.Y;

        if (lengthSquared < 0.000001f)
        {
            throw new ArgumentException(
                "Spell direction must be non-zero.",
                nameof(direction));
        }

        direction /= MathF.Sqrt(lengthSquared);
        if (!spell.IsComplete)
        {
            throw new InvalidOperationException(
                "Cannot display an incomplete spell.");
        }

        var words = spell.Words;

        if (words.Count < 2 ||
            words[0].Category != MagicWordCategory.Form ||
            words[1].Category != MagicWordCategory.Element)
        {
            throw new InvalidOperationException(
                "Invalid spell structure.");
        }

        var form = words[0].Id;
        var primaryElement = words[1].Id;
        if (form == MagicWordId.Sphere)
        {
            throw new InvalidOperationException(
                "Sphere must be spawned through SpellProjectileSystem.");
        }
        MagicWordId? secondaryElement = null;

        if (form == MagicWordId.Storm)
        {
            if (words.Count < 3 ||
                words[2].Category != MagicWordCategory.Element)
            {
                throw new InvalidOperationException(
                    "Storm requires two elements.");
            }

            secondaryElement = words[2].Id;
        }

        if (form is not MagicWordId.Sphere
            and not MagicWordId.Wall
            and not MagicWordId.Storm)
        {
            throw new NotSupportedException(
                $"Unsupported spell form: {form}");
        }

        _active.Add(
            new ActiveSpellVisual(
                form,
                primaryElement,
                secondaryElement,
                position,
                direction));
    }

    public void RenderProjectile(
    IGraphicsDevice graphics,
    MagicWordId element,
    Vector2 position)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        RenderSphere(graphics, element, position);
    }

    public void Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) ||
            deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deltaSeconds));
        }

        for (var i = _active.Count - 1; i >= 0; i--)
        {
            var visual = _active[i];

            visual.RemainingSeconds -= deltaSeconds;

            if (visual.RemainingSeconds <= 0.0f)
                _active.RemoveAt(i);
        }
    }

    public void Render(IGraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(graphics);

        foreach (var visual in _active)
        {
            switch (visual.Form)
            {
                case MagicWordId.Sphere:
                    RenderSphere(graphics, visual);
                    break;

                case MagicWordId.Wall:
                    RenderWall(graphics, visual);
                    break;

                case MagicWordId.Storm:
                    RenderStorm(graphics, visual);
                    break;
            }
        }
    }

    private static void RenderSphere(
    IGraphicsDevice graphics,
    ActiveSpellVisual visual)
    {
        RenderSphere(
            graphics,
            visual.PrimaryElement,
            visual.Position);
    }

    private static void RenderSphere(
        IGraphicsDevice graphics,
        MagicWordId element, Vector2 position)
    {
        var color = GetElementColor(
            element);

        var highlight = GetHighlightColor(
            element);

        graphics.Submit(
            new DrawDebugCircleCommand(
                position,
                0.8f,
                color,
                Filled: true,
                Segments: 24));

        graphics.Submit(
            new DrawDebugCircleCommand(
                position + new Vector2(-0.15f, 0.2f),
                0.3f,
                highlight,
                Filled: true,
                Segments: 16));

        graphics.Submit(
            new DrawDebugCircleCommand(
                position,
                1.2f,
                DebugColor.White,
                Filled: false,
                Segments: 32));
    }

    private static void RenderWall(
        IGraphicsDevice graphics,
        ActiveSpellVisual visual)
    {
        var color = GetElementColor(
            visual.PrimaryElement);

        var highlight = GetHighlightColor(
            visual.PrimaryElement);

        graphics.Submit(
            new DrawDebugRectangleCommand(
                visual.Position + new Vector2(-1.85f, -0.3f),
                new Vector2(3.7f, 0.6f),
                color,
                Filled: true));

        graphics.Submit(
            new DrawDebugLineCommand(
                visual.Position + new Vector2(-1.4f, 0.0f),
                visual.Position + new Vector2(1.4f, 0.0f),
                highlight));

        graphics.Submit(
            new DrawDebugRectangleCommand(
                visual.Position + new Vector2(-2.0f, -0.45f),
                new Vector2(4.0f, 0.9f),
                DebugColor.White,
                Filled: false));
    }

    private static void RenderStorm(
        IGraphicsDevice graphics,
        ActiveSpellVisual visual)
    {
        var primaryColor = GetElementColor(
            visual.PrimaryElement);

        graphics.Submit(
            new DrawDebugCircleCommand(
                visual.Position,
                1.8f,
                DebugColor.White,
                Filled: false,
                Segments: 32));

        graphics.Submit(
            new DrawDebugCircleCommand(
                visual.Position,
                1.0f,
                DebugColor.White,
                Filled: false,
                Segments: 24));

        graphics.Submit(
            new DrawDebugCircleCommand(
                visual.Position,
                0.65f,
                primaryColor,
                Filled: true,
                Segments: 24));

        graphics.Submit(
            new DrawDebugLineCommand(
                visual.Position + new Vector2(-1.2f, -0.8f),
                visual.Position + new Vector2(1.2f, 0.8f),
                DebugColor.White));

        graphics.Submit(
            new DrawDebugLineCommand(
                visual.Position + new Vector2(-1.2f, 0.8f),
                visual.Position + new Vector2(1.2f, -0.8f),
                DebugColor.White));

        if (visual.SecondaryElement is { } secondary)
        {
            graphics.Submit(
                new DrawDebugCircleCommand(
                    visual.Position + new Vector2(0.9f, 0.0f),
                    0.25f,
                    GetElementColor(secondary),
                    Filled: true,
                    Segments: 16));
        }
    }

    private static DebugColor GetElementColor(
        MagicWordId element)
    {
        return element switch
        {
            MagicWordId.Fire => new DebugColor(220, 75, 20),
            MagicWordId.Water => new DebugColor(40, 130, 220),
            MagicWordId.Air => new DebugColor(190, 220, 235),
            MagicWordId.Stone => new DebugColor(135, 120, 95),
            _ => DebugColor.White
        };
    }

    private static DebugColor GetHighlightColor(
        MagicWordId element)
    {
        return element switch
        {
            MagicWordId.Fire => new DebugColor(255, 180, 40),
            MagicWordId.Water => new DebugColor(160, 220, 255),
            MagicWordId.Air => DebugColor.White,
            MagicWordId.Stone => new DebugColor(190, 180, 160),
            _ => DebugColor.White
        };
    }

    private sealed class ActiveSpellVisual
    {

        public ActiveSpellVisual(
            MagicWordId form,
            MagicWordId primaryElement,
            MagicWordId? secondaryElement,
            Vector2 position,Vector2 direction)
        {
            Direction = direction;
            RemainingSeconds = VisualLifetimeSeconds;
            Form = form;
            PrimaryElement = primaryElement;
            SecondaryElement = secondaryElement;
            Position = position;
        }

        public MagicWordId Form { get; }

        public MagicWordId PrimaryElement { get; }

        public MagicWordId? SecondaryElement { get; }

        public Vector2 Position { get; set; }

        public Vector2 Direction { get; }

        public float RemainingSeconds { get; set; }
    }
}
