namespace GameProject.Interactions;

public interface IInteractionReactionApplier<TReaction>
    where TReaction : IInteractionReaction
{
    void Apply(
        Interaction interaction,
        InteractionContext context,
        TReaction reaction);
}