using Engine.ECS;
using GameProject.Interactions;
using GameProject.Magic;

namespace GameProject.WorldObjects.Flammability;

public sealed record IgniteFlammableObjectReaction
    : IInteractionReaction;

public sealed record ExtinguishFlammableObjectReaction
    : IInteractionReaction;

public sealed class FlammableObjectInteractionHandler
    : IInteractionHandler
{
    private readonly World _world;

    public FlammableObjectInteractionHandler(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        _world = world;
    }

    public bool Supports(InteractionTypeId type) =>
        type == MagicInteractionTypes.ElementalImpact;

    public bool CanHandle(
        Interaction interaction,
        in InteractionContext context)
    {
        if (interaction.Payload is not MagicImpactPayload payload ||
            !TryGetTargetBurningState(interaction, out var isBurning))
        {
            return false;
        }

        return isBurning
            ? payload.Element.HasTrait(MagicElementTraits.Moisture)
            : payload.Element.HasTrait(MagicElementTraits.Heat);
    }

    public InteractionResponse Evaluate(
        Interaction interaction,
        in InteractionContext context)
    {
        if (interaction.Payload is not MagicImpactPayload payload ||
            !TryGetTargetBurningState(interaction, out var isBurning))
        {
            return InteractionResponse.Empty;
        }

        IInteractionReaction? reaction = isBurning
            ? payload.Element.HasTrait(MagicElementTraits.Moisture)
                ? new ExtinguishFlammableObjectReaction()
                : null
            : payload.Element.HasTrait(MagicElementTraits.Heat)
                ? new IgniteFlammableObjectReaction()
                : null;

        return reaction is null
            ? InteractionResponse.Empty
            : new InteractionResponse(
                new IInteractionReaction[] { reaction });
    }

    private bool TryGetTargetBurningState(
    Interaction interaction,
    out bool isBurning)
    {
        if (!_world.Exists(interaction.Target) ||
            !_world.Has<FlammableObjectState>(interaction.Target))
        {
            isBurning = false;
            return false;
        }

        isBurning = _world
            .GetReadOnly<FlammableObjectState>(interaction.Target)
            .IsBurning;

        return true;
    }
}