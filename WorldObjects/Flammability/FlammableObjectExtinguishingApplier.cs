using Engine.ECS;
using GameProject.Interactions;

namespace GameProject.WorldObjects.Flammability;

public sealed class FlammableObjectExtinguishingApplier
    : IInteractionReactionApplier<ExtinguishFlammableObjectReaction>
{
    private readonly World _world;

    public FlammableObjectExtinguishingApplier(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        _world = world;
    }

    public void Apply(
        Interaction interaction,
        InteractionContext context,
        ExtinguishFlammableObjectReaction reaction)
    {
        var target = interaction.Target;

        if (!_world.Exists(target) ||
            !_world.Has<FlammableObjectState>(target))
        {
            return;
        }

        ref var state =
            ref _world.Get<FlammableObjectState>(target);

        if (!state.IsBurning)
            return;

        state.IsBurning = false;

        Console.WriteLine(
            $"Flammable object {target} extinguished.");
    }
}