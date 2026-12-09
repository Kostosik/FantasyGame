namespace GameProject.Interactions;

public static class WorldInteractionTypes
{
    public static readonly InteractionTypeId Use =
        new("world.use");
}

public sealed record WorldUsePayload : IInteractionPayload
{
    public static WorldUsePayload Instance { get; } = new();

    private WorldUsePayload()
    {
    }
}