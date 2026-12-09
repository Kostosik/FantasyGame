using GameProject.Interactions;
using GameProject.Magic;

namespace GameProject.WorldObjects.ManaSource;

public sealed class ManaSourceRestoreApplier
    : IInteractionReactionApplier<RestoreManaReaction>
{
    private readonly MagicManaPool _manaPool;

    public ManaSourceRestoreApplier(MagicManaPool manaPool)
    {
        ArgumentNullException.ThrowIfNull(manaPool);
        _manaPool = manaPool;
    }

    public void Apply(
        Interaction interaction,
        InteractionContext context,
        RestoreManaReaction reaction)
    {
        _manaPool.RestoreToFull();
    }
}