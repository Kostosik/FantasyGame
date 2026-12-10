namespace GameProject.Magic;

public enum SpellCastingStatus
{
    Incomplete,
    InsufficientMana,
    Incompatible,
    ReadyToExecute
}

public sealed record SpellCastingResult(
    SpellCastingStatus Status,
    int ManaCost,
    ResolvedMagicSpell? Spell,
    MagicCompatibilityResult? Compatibility)
{
    public bool CanExecute =>
        Status == SpellCastingStatus.ReadyToExecute &&
        Spell is not null;
}