namespace GameProject.Magic;

public sealed class SphereSpellFormExecutor : ISpellFormExecutor
{
    private readonly SpellProjectileSystem _projectiles;

    public MagicWordId Form => MagicWordId.Sphere;

    public SphereSpellFormExecutor(SpellProjectileSystem projectiles)
    {
        ArgumentNullException.ThrowIfNull(projectiles);
        _projectiles = projectiles;
    }

    public void Execute(
        ResolvedMagicSpell spell,
        SpellExecutionContext context)
    {
        if (spell.Form != Form)
            throw new ArgumentException("Invalid spell form.", nameof(spell));

        _projectiles.Spawn(
            context.Caster,
            spell.PrimaryElement.Id,
            context.Position,
            context.Direction);
    }
}

public sealed class SpellVisualFormExecutor : ISpellFormExecutor
{
    private readonly SpellVisualSystem _visuals;

    public MagicWordId Form { get; }

    public SpellVisualFormExecutor(
        MagicWordId form,
        SpellVisualSystem visuals)
    {
        if (form != MagicWordId.Wall &&
            form != MagicWordId.Storm)
        {
            throw new ArgumentOutOfRangeException(nameof(form));
        }

        ArgumentNullException.ThrowIfNull(visuals);

        Form = form;
        _visuals = visuals;
    }

    public void Execute(
        ResolvedMagicSpell spell,
        SpellExecutionContext context)
    {
        if (spell.Form != Form)
            throw new ArgumentException("Invalid spell form.", nameof(spell));

        _visuals.Show(
            spell,
            context.Position,
            context.Direction);
    }
}