using GameProject.Interactions;
using GameProject.Magic;

namespace GameProject.Arena;

public sealed record TrainingTargetImpactReaction(
    MagicWordId Element) : IInteractionReaction;

public sealed class TrainingTargetInteractionHandler
    : IInteractionHandler
{
    public bool Supports(InteractionTypeId type) =>
        type == MagicInteractionTypes.ElementalImpact;

    public bool CanHandle(
        Interaction interaction,
        in InteractionContext context) =>
        interaction.Payload is MagicImpactPayload;

    public InteractionResponse Evaluate(
        Interaction interaction,
        in InteractionContext context)
    {
        var payload = (MagicImpactPayload)interaction.Payload;

        return new InteractionResponse(
            new IInteractionReaction[]
            {
                new TrainingTargetImpactReaction(payload.Element.Id)
            });
    }
}