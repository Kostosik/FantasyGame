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
    MagicWordCategory Category,
    int ManaCost);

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
                new(MagicWordId.Sphere, "Сфера", MagicWordCategory.Form,2),

            [MagicWordId.Wall] =
                new(MagicWordId.Wall, "Стена", MagicWordCategory.Form,3),

            [MagicWordId.Storm] =
                new(MagicWordId.Storm, "Шторм", MagicWordCategory.Form,4),

            [MagicWordId.Fire] =
                new(MagicWordId.Fire, "Огонь", MagicWordCategory.Element, 2),

            [MagicWordId.Water] =
                new(MagicWordId.Water, "Вода", MagicWordCategory.Element, 2),

            [MagicWordId.Air] =
                new(MagicWordId.Air, "Воздух", MagicWordCategory.Element, 2),

            [MagicWordId.Stone] =
                new(MagicWordId.Stone, "Камень", MagicWordCategory.Element, 2),

            [MagicWordId.Power] =
                new(MagicWordId.Power, "Сила", MagicWordCategory.Modifier, 2),

            [MagicWordId.Duration] =
                new(MagicWordId.Duration, "Продолжительность", MagicWordCategory.Modifier, 2)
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