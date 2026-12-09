namespace GameProject.Interactions;

public sealed record InteractionResponse(
    IReadOnlyList<IInteractionReaction> Reactions)
{
    public static InteractionResponse Empty { get; } =
        new(Array.Empty<IInteractionReaction>());
}

public sealed record InteractionResult(
    IReadOnlyList<InteractionResponse> Responses)
{
    public static InteractionResult Empty { get; } =
        new(Array.Empty<InteractionResponse>());
}