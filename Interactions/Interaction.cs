using Engine.ECS.Entities;

namespace GameProject.Interactions;

public sealed record Interaction(
    InteractionTypeId Type,
    EntityId? Source,
    EntityId Target,
    IInteractionPayload Payload);