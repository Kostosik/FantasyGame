using Engine.Core.Math;
using Engine.ECS.Entities;

namespace GameProject.Magic;

public readonly record struct SpellExecutionContext(
    EntityId Caster,
    Vector2 Position,
    Vector2 Direction);

public interface ISpellFormExecutor
{
    MagicWordId Form { get; }

    void Execute(
        ResolvedMagicSpell spell,
        SpellExecutionContext context);
}