namespace GameProject.Magic;

public sealed class SpellCastingService
{
    private readonly MagicSpellResolver _spellResolver;
    private readonly MagicCompatibilityEvaluator _compatibilityEvaluator;
    private readonly MagicManaCostCalculator _manaCostCalculator;
    private readonly MagicManaPool _manaPool;

    public SpellCastingService(
        MagicSpellResolver spellResolver,
        MagicCompatibilityEvaluator compatibilityEvaluator,
        MagicManaCostCalculator manaCostCalculator,
        MagicManaPool manaPool)
    {
        ArgumentNullException.ThrowIfNull(spellResolver);
        ArgumentNullException.ThrowIfNull(compatibilityEvaluator);
        ArgumentNullException.ThrowIfNull(manaCostCalculator);
        ArgumentNullException.ThrowIfNull(manaPool);

        _spellResolver = spellResolver;
        _compatibilityEvaluator = compatibilityEvaluator;
        _manaCostCalculator = manaCostCalculator;
        _manaPool = manaPool;
    }

    public SpellCastingResult TryCast(MagicSpellBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (!builder.IsComplete)
        {
            return new SpellCastingResult(
                SpellCastingStatus.Incomplete,
                0,
                null,
                _compatibilityEvaluator.Evaluate(builder));
        }

        var spell = _spellResolver.Resolve(builder.Words);
        var manaCost = _manaCostCalculator.Calculate(builder);

        if (_manaPool.Current < manaCost)
        {
            return new SpellCastingResult(
                SpellCastingStatus.InsufficientMana,
                manaCost,
                null,
                null);
        }

        var compatibility =
            _compatibilityEvaluator.Evaluate(builder);

        if (!_manaPool.TrySpend(manaCost))
        {
            return new SpellCastingResult(
                SpellCastingStatus.InsufficientMana,
                manaCost,
                null,
                compatibility);
        }

        if (!compatibility.IsCompatible)
        {
            return new SpellCastingResult(
                SpellCastingStatus.Incompatible,
                manaCost,
                null,
                compatibility);
        }

        return new SpellCastingResult(
            SpellCastingStatus.ReadyToExecute,
            manaCost,
            spell,
            compatibility);
    }
}