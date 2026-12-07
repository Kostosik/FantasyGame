namespace GameProject.Magic;

public sealed class MagicManaCostCalculator
{
    public int Calculate(MagicSpellBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (!builder.IsComplete)
        {
            throw new InvalidOperationException(
                "Cannot calculate mana cost for an incomplete spell.");
        }

        var totalCost = 0;

        foreach (var word in builder.Words)
        {
            totalCost = checked(totalCost + word.ManaCost);
        }

        return totalCost;
    }
}