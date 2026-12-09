using Engine.ECS;

namespace GameProject.Interactions;

internal static class InteractionSystemSmokeTest
{
    private static readonly InteractionTypeId TestType =
        new("test.multiple-handlers");

    public static void Run(World world)
    {
        ArgumentNullException.ThrowIfNull(world);

        var target = world.CreateEntity();

        using var system = new InteractionSystem(world);

        try
        {
            using var first = system.RegisterHandler(
                target,
                new FirstHandler());

            using var second = system.RegisterHandler(
                target,
                new SecondHandler());

            var interaction = new Interaction(
                TestType,
                null,
                target,
                new TestPayload());

            // Проверяем независимую оценку двух обработчиков.
            var result = system.Evaluate(
                interaction,
                default);

            var reactions = result.Responses
                .SelectMany(response => response.Reactions)
                .ToArray();

            if (reactions.Length != 2 ||
                !reactions.Any(r => r is FirstReaction) ||
                !reactions.Any(r => r is SecondReaction))
            {
                throw new InvalidOperationException(
                    "Interaction handlers did not produce both reactions.");
            }

            // Проверяем удаление отдельной регистрации.
            first.Dispose();

            var afterUnregister = system.Evaluate(
                interaction,
                default);

            var remaining = afterUnregister.Responses
                .SelectMany(response => response.Reactions)
                .ToArray();

            if (remaining.Length != 1 ||
                remaining[0] is not SecondReaction)
            {
                throw new InvalidOperationException(
                    "Handler unregistration failed.");
            }

            // Проверяем автоматическое удаление при уничтожении цели.
            world.DestroyEntity(target);

            var afterDestroy = system.Evaluate(
                interaction,
                default);

            if (afterDestroy.Responses.Count != 0)
            {
                throw new InvalidOperationException(
                    "Destroyed entity still receives interactions.");
            }

            Console.WriteLine(
                "InteractionSystem smoke test passed.");
        }
        finally
        {
            if (world.Exists(target))
                world.DestroyEntity(target);
        }
    }

    private sealed record TestPayload : IInteractionPayload;

    private sealed record FirstReaction : IInteractionReaction;

    private sealed record SecondReaction : IInteractionReaction;

    private sealed class FirstHandler : IInteractionHandler
    {
        public bool Supports(InteractionTypeId type) =>
            type == TestType;

        public bool CanHandle(
            Interaction interaction,
            in InteractionContext context) =>
            interaction.Payload is TestPayload;

        public InteractionResponse Evaluate(
            Interaction interaction,
            in InteractionContext context) =>
            new(new IInteractionReaction[]
            {
                new FirstReaction()
            });
    }

    private sealed class SecondHandler : IInteractionHandler
    {
        public bool Supports(InteractionTypeId type) =>
            type == TestType;

        public bool CanHandle(
            Interaction interaction,
            in InteractionContext context) =>
            interaction.Payload is TestPayload;

        public InteractionResponse Evaluate(
            Interaction interaction,
            in InteractionContext context) =>
            new(new IInteractionReaction[]
            {
                new SecondReaction()
            });
    }
}