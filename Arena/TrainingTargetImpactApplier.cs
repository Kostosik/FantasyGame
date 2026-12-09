using GameProject.Interactions;
using GameProject.Magic;

namespace GameProject.Arena;

public sealed class TrainingTargetImpactApplier
    : IInteractionReactionApplier<TrainingTargetImpactReaction>
{
    public void Apply(
        Interaction interaction,
        InteractionContext context,
        TrainingTargetImpactReaction reaction)
    {
        var elementName =
            MagicCatalog.GetWord(reaction.Element).DisplayName;

        var contact = context.Contact is { } value
            ? value.Point.ToString()
            : "unknown";

        Console.WriteLine(
            $"Training target {interaction.Target} received " +
            $"{elementName} impact at {contact}.");
    }
}