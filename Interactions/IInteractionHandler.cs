namespace GameProject.Interactions;

public interface IInteractionHandler
{
    bool Supports(InteractionTypeId type);

    bool CanHandle(
        Interaction interaction,
        in InteractionContext context);

    InteractionResponse Evaluate(
        Interaction interaction,
        in InteractionContext context);
}