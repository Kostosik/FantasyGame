using Engine.Core.Math;
using Engine.ECS;
using Engine.ECS.Components;
using Engine.ECS.Entities;

namespace GameProject.Interactions;

public enum PlayerWorldInteractionStatus
{
    NoTarget,
    NoReaction,
    Applied
}

public sealed class PlayerWorldInteractionSystem
{
    private readonly World _world;
    private readonly EntityId _player;
    private readonly InteractionSystem _interactionSystem;
    private readonly InteractionReactionApplierRegistry _reactionAppliers;

    public EntityId? CurrentTarget { get; private set; }

    public PlayerWorldInteractionSystem(
        World world,
        EntityId player,
        InteractionSystem interactionSystem,
        InteractionReactionApplierRegistry reactionAppliers)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(interactionSystem);
        ArgumentNullException.ThrowIfNull(reactionAppliers);

        if (!world.Exists(player) ||
            !world.Has<WorldTransform2D>(player))
        {
            throw new ArgumentException(
                "Player must exist and have WorldTransform2D.",
                nameof(player));
        }

        _world = world;
        _player = player;
        _interactionSystem = interactionSystem;
        _reactionAppliers = reactionAppliers;
    }

    public void Update()
    {
        CurrentTarget = null;

        if (!_world.Exists(_player))
            return;

        var playerPosition =
            _world.GetReadOnly<WorldTransform2D>(
                _player).Position;

        var hasBestTarget = false;
        var bestTarget = EntityId.Invalid;
        var bestDistanceSquared = Fixed32.Zero;

        foreach (var candidate in
                 _world.QueryReadOnly<
                     WorldInteractable,
                     WorldTransform2D>())
        {
            if (candidate.Entity == _player)
                continue;

            var rangeSquared =
                candidate.First.InteractionRange *
                candidate.First.InteractionRange;

            var distanceSquared =
                FixedVector2.DistanceSquared(
                    playerPosition,
                    candidate.Second.Position);

            if (distanceSquared > rangeSquared)
                continue;

            var isCloser =
                !hasBestTarget ||
                distanceSquared < bestDistanceSquared;

            var winsTie =
                hasBestTarget &&
                distanceSquared == bestDistanceSquared &&
                candidate.Entity.Index < bestTarget.Index;

            if (!isCloser && !winsTie)
                continue;

            hasBestTarget = true;
            bestTarget = candidate.Entity;
            bestDistanceSquared = distanceSquared;
        }

        if (hasBestTarget)
            CurrentTarget = bestTarget;
    }

    public PlayerWorldInteractionStatus TryInteract(
        FixedVector2 facingDirection)
    {
        Update();

        if (CurrentTarget is not EntityId target)
            return PlayerWorldInteractionStatus.NoTarget;

        var playerPosition =
            _world.GetReadOnly<WorldTransform2D>(
                _player).Position;

        var interaction = new Interaction(
            WorldInteractionTypes.Use,
            _player,
            target,
            WorldUsePayload.Instance);

        var context = new InteractionContext(
            Position: playerPosition,
            Direction: facingDirection);

        var result = _interactionSystem.Evaluate(
            interaction,
            context);

        var appliedCount = _reactionAppliers.Apply(
            interaction,
            context,
            result);

        return appliedCount > 0
            ? PlayerWorldInteractionStatus.Applied
            : PlayerWorldInteractionStatus.NoReaction;
    }
}