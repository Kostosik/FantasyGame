using Engine.Core.Math;
using Engine.ECS.Entities;
using Engine.Physics.Queries;

namespace GameProject.Magic;

public sealed class SpellProjectileSystem
{
    private static readonly Fixed32 ProjectileSpeed =
        Fixed32.FromInt(12);

    private static readonly Fixed32 ProjectileLifetime =
        Fixed32.FromInt(2);

    private readonly PhysicsQuery2D _physicsQuery;
    private readonly List<SpellProjectile> _projectiles = new();
    private readonly IReadOnlyList<SpellProjectile> _projectileView;

    public IReadOnlyList<SpellProjectile> Projectiles =>
        _projectileView;

    public event Action<SpellProjectileImpact>? Impacted;

    public SpellProjectileSystem(PhysicsQuery2D physicsQuery)
    {
        ArgumentNullException.ThrowIfNull(physicsQuery);

        _physicsQuery = physicsQuery;
        _projectileView = _projectiles.AsReadOnly();
    }

    public void Spawn(
        EntityId source,
        MagicWordId element,
        Vector2 position,
        Vector2 direction)
    {
        if (!float.IsFinite(position.X) ||
            !float.IsFinite(position.Y) ||
            !float.IsFinite(direction.X) ||
            !float.IsFinite(direction.Y))
        {
            throw new ArgumentException(
                "Projectile position and direction must be finite.");
        }

        var fixedDirection = new FixedVector2(
            Fixed32.FromFloat(direction.X),
            Fixed32.FromFloat(direction.Y));

        if (fixedDirection.LengthSquared() == Fixed32.Zero)
        {
            throw new ArgumentException(
                "Projectile direction must not be zero.",
                nameof(direction));
        }

        fixedDirection = fixedDirection.Normalize();

        var fixedPosition = new FixedVector2(
            Fixed32.FromFloat(position.X),
            Fixed32.FromFloat(position.Y));

        _projectiles.Add(
            new SpellProjectile(
                source,
                element,
                fixedPosition,
                fixedDirection,
                ProjectileLifetime));
    }

    public void Update(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) ||
            deltaSeconds < 0.0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deltaSeconds));
        }

        if (deltaSeconds == 0.0f)
            return;

        var frameTime = Fixed32.FromFloat(deltaSeconds);
        var impacts = new List<SpellProjectileImpact>();

        for (var i = _projectiles.Count - 1; i >= 0; i--)
        {
            var projectile = _projectiles[i];

            // Не перемещаем снаряд дальше его времени жизни.
            var stepTime = Fixed32.Min(
                frameTime,
                projectile.RemainingLifetime);

            var displacement =
                projectile.Direction *
                (ProjectileSpeed * stepTime);

            var distance = displacement.Length();

            // Проверяем весь отрезок движения, а не только
            // конечную позицию снаряда.
            if (distance > Fixed32.Zero &&
                _physicsQuery.Raycast(
                    projectile.Position,
                    displacement,
                    distance,
                    out var hit))
            {
                _projectiles.RemoveAt(i);

                impacts.Add(
                    new SpellProjectileImpact(
                        projectile.Source,
                        projectile.Element,
                        projectile.Direction,
                        hit));

                continue;
            }

            projectile.Position += displacement;
            projectile.RemainingLifetime -= stepTime;

            if (projectile.RemainingLifetime <= Fixed32.Zero)
                _projectiles.RemoveAt(i);
        }

        // События вызываются после обработки списка.
        // Подписчик может создать новый снаряд, который
        // начнёт движение со следующего Update.
        for (var i = impacts.Count - 1; i >= 0; i--)
            Impacted?.Invoke(impacts[i]);
    }
}

public sealed class SpellProjectile
{
    internal SpellProjectile(
        EntityId source,
        MagicWordId element,
        FixedVector2 position,
        FixedVector2 direction,
        Fixed32 remainingLifetime)
    {
        Source = source;
        Element = element;
        Position = position;
        Direction = direction;
        RemainingLifetime = remainingLifetime;
    }

    public EntityId Source { get; }

    public MagicWordId Element { get; }

    public FixedVector2 Position { get; internal set; }

    internal FixedVector2 Direction { get; }

    internal Fixed32 RemainingLifetime { get; set; }
}

public readonly record struct SpellProjectileImpact(
    EntityId Source,
    MagicWordId Element,
    FixedVector2 Direction,
    PhysicsRaycastHit2D Hit);