namespace GameProject.Magic;

public sealed class MagicManaPool
{
    public const int DefaultMaximumMana = 30;

    public int Current { get; private set; }

    public int Maximum { get; }

    public MagicManaPool(
        int maximumMana = DefaultMaximumMana)
    {
        if (maximumMana <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumMana));
        }

        Maximum = maximumMana;
        Current = maximumMana;
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount));
        }

        if (Current < amount)
            return false;

        Current -= amount;
        return true;
    }

    public void RestoreToFull()
    {
        Current = Maximum;
    }
}