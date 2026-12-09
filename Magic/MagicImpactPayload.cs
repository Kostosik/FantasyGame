using GameProject.Interactions;

namespace GameProject.Magic;

public sealed record MagicImpactPayload(
    MagicWordId Element) : IInteractionPayload;