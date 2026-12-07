namespace GameProject.Magic;

public enum MagicWordId
{
    Sphere,
    Wall,
    Storm,

    Fire,
    Water,
    Air,
    Stone,

    Power,
    Duration
}

public enum MagicWordCategory
{
    Form,
    Element,
    Modifier
}

public sealed record MagicWordDefinition(
    MagicWordId Id,
    string DisplayName,
    MagicWordCategory Category);

public sealed record MagicFormDefinition(
    MagicWordId WordId,
    IReadOnlyList<MagicWordCategory> RequiredArguments,
    IReadOnlyList<MagicWordCategory> OptionalArguments);

public static class MagicCatalog
{
    private static readonly Dictionary<MagicWordId, MagicWordDefinition>
        WordsById = new()
        {
            [MagicWordId.Sphere] =
                new(MagicWordId.Sphere, "Сфера", MagicWordCategory.Form),

            [MagicWordId.Wall] =
                new(MagicWordId.Wall, "Стена", MagicWordCategory.Form),

            [MagicWordId.Storm] =
                new(MagicWordId.Storm, "Шторм", MagicWordCategory.Form),

            [MagicWordId.Fire] =
                new(MagicWordId.Fire, "Огонь", MagicWordCategory.Element),

            [MagicWordId.Water] =
                new(MagicWordId.Water, "Вода", MagicWordCategory.Element),

            [MagicWordId.Air] =
                new(MagicWordId.Air, "Воздух", MagicWordCategory.Element),

            [MagicWordId.Stone] =
                new(MagicWordId.Stone, "Камень", MagicWordCategory.Element),

            [MagicWordId.Power] =
                new(MagicWordId.Power, "Сила", MagicWordCategory.Modifier),

            [MagicWordId.Duration] =
                new(MagicWordId.Duration, "Продолжительность", MagicWordCategory.Modifier)
        };

    private static readonly Dictionary<MagicWordId, MagicFormDefinition>
        FormsById = new()
        {
            [MagicWordId.Sphere] = new(
                MagicWordId.Sphere,
                new[] { MagicWordCategory.Element },
                Array.Empty<MagicWordCategory>()),

            [MagicWordId.Wall] = new(
                MagicWordId.Wall,
                new[] { MagicWordCategory.Element },
                new[] { MagicWordCategory.Modifier }),

            [MagicWordId.Storm] = new(
                MagicWordId.Storm,
                new[]
                {
                    MagicWordCategory.Element,
                    MagicWordCategory.Element
                },
                new[] { MagicWordCategory.Modifier })
        };

    public static IEnumerable<MagicWordDefinition> Words =>
        WordsById.Values;

    public static MagicWordDefinition GetWord(MagicWordId id)
    {
        return WordsById.TryGetValue(id, out var word)
            ? word
            : throw new ArgumentOutOfRangeException(nameof(id));
    }

    public static MagicFormDefinition GetForm(MagicWordId id)
    {
        return FormsById.TryGetValue(id, out var form)
            ? form
            : throw new ArgumentOutOfRangeException(nameof(id));
    }
}