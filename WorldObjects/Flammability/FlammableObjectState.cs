using Engine.Core.Determinism;

namespace GameProject.WorldObjects.Flammability;

public struct FlammableObjectState : IDeterministicState
{
    public bool IsBurning { get; set; }

    public void AddToHash(ref DeterministicStateHasher hasher)
    {
        hasher.AddBool(IsBurning);
    }
}