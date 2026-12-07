namespace GameProject.Magic;

public sealed class MagicSpellBuilder
{
    private readonly List<MagicWordDefinition> _words = new();

    public IReadOnlyList<MagicWordDefinition> Words => _words;

    public bool IsComplete
    {
        get
        {
            if (_words.Count == 0)
                return false;

            var form = MagicCatalog.GetForm(_words[0].Id);

            return _words.Count - 1 >=
                   form.RequiredArguments.Count;
        }
    }

    public IReadOnlyList<MagicWordDefinition> GetAllowedNextWords()
    {
        var allowedCategories = GetAllowedNextCategories();

        return MagicCatalog.Words
            .Where(word => allowedCategories.Contains(word.Category))
            .ToArray();
    }

    public bool TryAdd(MagicWordId wordId)
    {
        var word = MagicCatalog.GetWord(wordId);
        var allowedCategories = GetAllowedNextCategories();

        if (!allowedCategories.Contains(word.Category))
            return false;

        _words.Add(word);
        return true;
    }

    public bool RemoveLast()
    {
        if (_words.Count == 0)
            return false;

        _words.RemoveAt(_words.Count - 1);
        return true;
    }

    public void Reset()
    {
        _words.Clear();
    }

    private IReadOnlyList<MagicWordCategory> GetAllowedNextCategories()
    {
        if (_words.Count == 0)
            return new[] { MagicWordCategory.Form };

        var form = MagicCatalog.GetForm(_words[0].Id);
        var argumentIndex = _words.Count - 1;

        if (argumentIndex < form.RequiredArguments.Count)
        {
            return new[]
            {
                form.RequiredArguments[argumentIndex]
            };
        }

        var optionalIndex =
            argumentIndex - form.RequiredArguments.Count;

        if (optionalIndex < form.OptionalArguments.Count)
        {
            return new[]
            {
                form.OptionalArguments[optionalIndex]
            };
        }

        return Array.Empty<MagicWordCategory>();
    }
}