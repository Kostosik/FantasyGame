namespace GameProject.Interactions;

public readonly record struct InteractionTypeId(string Value)
{
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(Value);
}