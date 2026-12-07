namespace GameProject.Magic;

public enum MagicCompatibilityStatus
{
    NotEvaluated,
    Compatible,
    Incompatible
}

public sealed record MagicCompatibilityResult(
    MagicCompatibilityStatus Status,
    string? Reason = null)
{
    public bool IsCompatible =>
        Status == MagicCompatibilityStatus.Compatible;
}

public interface IMagicCompatibilityRule
{
    string? GetIncompatibilityReason(
        IReadOnlyList<MagicWordDefinition> words);
}

public sealed class MagicCompatibilityEvaluator
{
    private readonly IReadOnlyList<IMagicCompatibilityRule> _rules;

    public MagicCompatibilityEvaluator(
        IEnumerable<IMagicCompatibilityRule>? rules = null)
    {
        _rules = rules?.ToArray()
            ?? Array.Empty<IMagicCompatibilityRule>();
    }

    public MagicCompatibilityResult Evaluate(
        MagicSpellBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (!builder.IsComplete)
        {
            return new MagicCompatibilityResult(
                MagicCompatibilityStatus.NotEvaluated,
                "Заклинание ещё не завершено.");
        }

        var words = builder.Words.ToArray();

        foreach (var rule in _rules)
        {
            var reason = rule.GetIncompatibilityReason(words);

            if (!string.IsNullOrWhiteSpace(reason))
            {
                return new MagicCompatibilityResult(
                    MagicCompatibilityStatus.Incompatible,
                    reason);
            }
        }

        return new MagicCompatibilityResult(
            MagicCompatibilityStatus.Compatible);
    }
}