using GameProject.Interactions;

namespace GameProject.WorldObjects.ManaSource;

public sealed record RestoreManaReaction : IInteractionReaction;

public sealed class ManaSourceInteractionHandler : IInteractionHandler
{
    public bool Supports(InteractionTypeId type) =>
        type == WorldInteractionTypes.Use;

    public bool CanHandle(
        Interaction interaction,
        in InteractionContext context)
    {
        return interaction.Payload is WorldUsePayload;
    }

    public InteractionResponse Evaluate(
        Interaction interaction,
        in InteractionContext context)
    {
        return new InteractionResponse(
            new IInteractionReaction[]
            {
                new RestoreManaReaction()
            });
    }
}