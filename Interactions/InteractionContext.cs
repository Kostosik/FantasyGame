using Engine.Core.Math;

namespace GameProject.Interactions;

public readonly record struct InteractionContact(
    FixedVector2 Point,
    FixedVector2 Normal);

public readonly record struct InteractionContext(
    FixedVector2? Position = null,
    FixedVector2? Direction = null,
    InteractionContact? Contact = null);