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
        if (interaction.Payload is not MagicImpactPayload payload)
            return false;

        if (!_world.Exists(interaction.Target) ||
            !_world.Has<FlammableObjectState>(interaction.Target))
        {
            return false;
        }

        var isBurning = _world
            .GetReadOnly<FlammableObjectState>(interaction.Target)
            .IsBurning;

        return payload.Element switch
        {
            MagicWordId.Fire => !isBurning,
            MagicWordId.Water => isBurning,
            _ => false
        };
    }

    public InteractionResponse Evaluate(
        Interaction interaction,
        in InteractionContext context)
    {
        if (interaction.Payload is not MagicImpactPayload payload)
            return InteractionResponse.Empty;

        IInteractionReaction? reaction = payload.Element switch
        {
            MagicWordId.Fire =>
                new IgniteFlammableObjectReaction(),

            MagicWordId.Water =>
                new ExtinguishFlammableObjectReaction(),

            _ => null
        };

        return reaction is null
            ? InteractionResponse.Empty
            : new InteractionResponse(
                new IInteractionReaction[] { reaction });
    }
}