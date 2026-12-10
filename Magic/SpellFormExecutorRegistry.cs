namespace GameProject.Magic;

public sealed class SpellFormExecutorRegistry
{
    private readonly Dictionary<MagicWordId, ISpellFormExecutor>
        _executors = new();

    public void Register(ISpellFormExecutor executor)
    {
        ArgumentNullException.ThrowIfNull(executor);

        if (MagicCatalog.GetWord(executor.Form).Category !=
            MagicWordCategory.Form)
        {
            throw new ArgumentException(
                "Executor must be registered for a spell form.",
                nameof(executor));
        }

        if (!_executors.TryAdd(executor.Form, executor))
        {
            throw new InvalidOperationException(
                $"An executor for '{executor.Form}' is already registered.");
        }
    }

    public void Execute(
        ResolvedMagicSpell spell,
        SpellExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(spell);

        if (!_executors.TryGetValue(spell.Form, out var executor))
        {
            throw new NotSupportedException(
                $"No executor registered for form '{spell.Form}'.");
        }

        executor.Execute(spell, context);
    }
}