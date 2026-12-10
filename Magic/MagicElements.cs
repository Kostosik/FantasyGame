namespace GameProject.Magic;

[Flags]
public enum MagicElementTraits : ushort
{
    None = 0,

    Heat = 1 << 0,
    Moisture = 1 << 1,
    Flow = 1 << 2,
    Pressure = 1 << 3,
    Solidity = 1 << 4,
    Mass = 1 << 5
}

public sealed record MagicElementDefinition(
    MagicWordId Id,
    MagicElementTraits Traits)
{
    public bool HasTrait(MagicElementTraits trait)
    {
        return trait != MagicElementTraits.None &&
               (Traits & trait) == trait;
    }
}

public static class MagicElementCatalog
{
    private static readonly IReadOnlyDictionary<
        MagicWordId,
        MagicElementDefinition> Elements =

        new Dictionary<MagicWordId, MagicElementDefinition>
        {
            [MagicWordId.Fire] = new(
                MagicWordId.Fire,
                MagicElementTraits.Heat),

            [MagicWordId.Water] = new(
                MagicWordId.Water,
                MagicElementTraits.Moisture |
                MagicElementTraits.Flow),

            [MagicWordId.Air] = new(
                MagicWordId.Air,
                MagicElementTraits.Flow |
                MagicElementTraits.Pressure),

            [MagicWordId.Stone] = new(
                MagicWordId.Stone,
                MagicElementTraits.Solidity |
                MagicElementTraits.Mass)
        };

    public static MagicElementDefinition Get(MagicWordId id)
    {
        return Elements.TryGetValue(id, out var element)
            ? element
            : throw new ArgumentOutOfRangeException(nameof(id));
    }
}