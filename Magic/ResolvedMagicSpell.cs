namespace GameProject.Magic;

public sealed record ResolvedMagicSpell(
    MagicWordId Form,
    MagicElementDefinition PrimaryElement,
    IReadOnlyList<MagicElementDefinition> AdditionalElements,
    IReadOnlyList<MagicWordId> Modifiers);