using Engine.ECS;
using Engine.ECS.Entities;

namespace GameProject.Interactions;

public sealed class InteractionSystem : IDisposable
{
    private readonly World _world;

    private readonly Dictionary<
        EntityId,
        List<HandlerRegistration>> _handlers = new();

    private bool _disposed;

    public InteractionSystem(World world)
    {
        ArgumentNullException.ThrowIfNull(world);

        _world = world;
        _world.EntityDestroyed += OnEntityDestroyed;
    }

    public IDisposable RegisterHandler(
        EntityId entity,
        IInteractionHandler handler)
    {
        ThrowIfDisposed();

        ArgumentNullException.ThrowIfNull(handler);

        if (!_world.Exists(entity))
        {
            throw new ArgumentException(
                "Target entity does not exist.",
                nameof(entity));
        }

        if (!_handlers.TryGetValue(entity, out var registrations))
        {
            registrations = new List<HandlerRegistration>();
            _handlers.Add(entity, registrations);
        }

        var registration = new HandlerRegistration(
            this,
            entity,
            handler);

        registrations.Add(registration);

        return registration;
    }

    public InteractionResult Evaluate(
        Interaction interaction,
        in InteractionContext context)
    {
        ThrowIfDisposed();

        ArgumentNullException.ThrowIfNull(interaction);
        ArgumentNullException.ThrowIfNull(interaction.Payload);

        if (!interaction.Type.IsValid)
        {
            throw new ArgumentException(
                "Interaction type is invalid.",
                nameof(interaction));
        }

        if (!interaction.Target.IsValid)
        {
            throw new ArgumentException(
                "Interaction target is invalid.",
                nameof(interaction));
        }

        // Цель могла быть уничтожена после создания воздействия.
        if (!_world.Exists(interaction.Target))
            return InteractionResult.Empty;

        if (!_handlers.TryGetValue(
                interaction.Target,
                out var registrations))
        {
            return InteractionResult.Empty;
        }

        // Фиксируем набор обработчиков на время оценки.
        var snapshot = registrations.ToArray();

        var responses = new List<InteractionResponse>();

        foreach (var registration in snapshot)
        {
            // Регистрация могла быть удалена во время оценки.
            if (!registration.IsActive)
                continue;

            var handler = registration.Handler;

            if (!handler.Supports(interaction.Type))
                continue;

            if (!handler.CanHandle(interaction, context))
                continue;

            var response = handler.Evaluate(
                interaction,
                context);

            if (response is null)
            {
                throw new InvalidOperationException(
                    $"Handler '{handler.GetType().Name}' returned null.");
            }

            ArgumentNullException.ThrowIfNull(response.Reactions);

            if (response.Reactions.Count > 0)
            {
                responses.Add(
                    new InteractionResponse(
                        Array.AsReadOnly(response.Reactions.ToArray())));
            }
        }

        if (responses.Count == 0)
            return InteractionResult.Empty;

        return new InteractionResult(
            Array.AsReadOnly(responses.ToArray()));
    }

    private void Unregister(
        HandlerRegistration registration)
    {
        if (!_handlers.TryGetValue(
                registration.Entity,
                out var registrations))
        {
            return;
        }

        registrations.Remove(registration);

        if (registrations.Count == 0)
            _handlers.Remove(registration.Entity);
    }

    private void OnEntityDestroyed(EntityId entity)
    {
        if (!_handlers.Remove(entity, out var registrations))
            return;

        foreach (var registration in registrations)
            registration.Detach();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _world.EntityDestroyed -= OnEntityDestroyed;

        foreach (var registrations in _handlers.Values)
        {
            foreach (var registration in registrations)
                registration.Detach();
        }

        _handlers.Clear();
        _disposed = true;
    }

    private sealed class HandlerRegistration : IDisposable
    {
        private InteractionSystem? _owner;

        public EntityId Entity { get; }

        public IInteractionHandler Handler { get; }

        public bool IsActive => _owner is not null;

        public HandlerRegistration(
            InteractionSystem owner,
            EntityId entity,
            IInteractionHandler handler)
        {
            _owner = owner;
            Entity = entity;
            Handler = handler;
        }

        public void Dispose()
        {
            var owner = _owner;

            if (owner is null)
                return;

            _owner = null;
            owner.Unregister(this);
        }

        public void Detach()
        {
            _owner = null;
        }
    }
}