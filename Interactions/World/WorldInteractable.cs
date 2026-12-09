using Engine.Core.Determinism;
using Engine.Core.Math;

namespace GameProject.Interactions;

public struct WorldInteractable : IDeterministicState
{
    public Fixed32 InteractionRange { get; private set; }

    public WorldInteractable(Fixed32 interactionRange)
    {
        if (interactionRange <= Fixed32.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(interactionRange));
        }

        InteractionRange = interactionRange;
    }

    public void AddToHash(
        ref DeterministicStateHasher hasher)
    {
        hasher.AddFixed32(InteractionRange);
    }
}