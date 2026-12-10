using Engine.Core.Math;
using Engine.Core.Systems;
using Engine.ECS;
using Engine.ECS.Components;
using Engine.Physics.Components;

namespace GameProject.Characters.Movement;

public sealed class CharacterMovementSystem : IFixedUpdateSystem
{
    private readonly World _world;

    public CharacterMovementSystem(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        _world = world;
    }

    public void FixedUpdate(FixedSystemContext context)
    {
        foreach (var item in _world.Query<CharacterMovement>())
        {
            var entity = item.Entity;

            if (!_world.Has<PhysicsBody2D>(entity) ||
                !_world.Has<Collider2D>(entity) ||
                !_world.Has<WorldTransform2D>(entity))
            {
                throw new InvalidOperationException(
                    $"Character '{entity}' is missing required physics components.");
            }

            ref var body =
                ref _world.Get<PhysicsBody2D>(entity);

            if (body.BodyType != PhysicsBodyType.Dynamic)
            {
                throw new InvalidOperationException(
                    $"Character '{entity}' must use a dynamic physics body.");
            }

            var direction = item.Component.MoveDirection;

            if (direction.LengthSquared() > Fixed32.Zero)
            {
                direction = direction.Normalize();
            }

            var velocity = direction * item.Component.Speed;

            if (velocity != FixedVector2.Zero && body.IsSleeping)
            {
                body.WakeUp();
            }

            body.Velocity = velocity;
        }
    }
}