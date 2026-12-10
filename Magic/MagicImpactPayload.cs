using GameProject.Interactions;

namespace GameProject.Magic;

public sealed record MagicImpactPayload(
    MagicElementDefinition Element) : IInteractionPayload;