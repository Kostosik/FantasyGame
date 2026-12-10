namespace GameProject.Magic;

public sealed class MagicSpellResolver
{
    public ResolvedMagicSpell Resolve(
        IReadOnlyList<MagicWordDefinition> words)
    {
        ArgumentNullException.ThrowIfNull(words);

        if (words.Count == 0)
        {
            throw new InvalidOperationException(
                "Cannot resolve an empty spell.");
        }

        var formWord = words[0];

        if (formWord.Category != MagicWordCategory.Form)
        {
            throw new InvalidOperationException(
                "The first spell word must be a form.");
        }

        var form = MagicCatalog.GetForm(formWord.Id);
        var arguments = words.Skip(1).ToArray();

        var requiredCount = form.RequiredArguments.Count;
        var optionalCount = arguments.Length - requiredCount;

        if (optionalCount < 0)
        {
            throw new InvalidOperationException(
                "Spell is incomplete.");
        }

        if (optionalCount > form.OptionalArguments.Count)
        {
            throw new InvalidOperationException(
                "Spell contains too many arguments.");
        }

        for (var i = 0; i < requiredCount; i++)
        {
            if (arguments[i].Category != form.RequiredArguments[i])
            {
                throw new InvalidOperationException(
                    $"Invalid required argument at position {i + 1}.");
            }
        }

        for (var i = 0; i < optionalCount; i++)
        {
            if (arguments[requiredCount + i].Category !=
                form.OptionalArguments[i])
            {
                throw new InvalidOperationException(
                    $"Invalid optional argument at position {i + 1}.");
            }
        }

        var elements = arguments
            .Where(word => word.Category == MagicWordCategory.Element)
            .Select(word => MagicElementCatalog.Get(word.Id))
            .ToArray();

        var modifiers = arguments
            .Where(word => word.Category == MagicWordCategory.Modifier)
            .Select(word => word.Id)
            .ToArray();

        if (elements.Length == 0)
        {
            throw new InvalidOperationException(
                "Spell must contain a primary element.");
        }

        return new ResolvedMagicSpell(
            formWord.Id,
            elements[0],
            Array.AsReadOnly(elements.Skip(1).ToArray()),
            Array.AsReadOnly(modifiers));
    }
}