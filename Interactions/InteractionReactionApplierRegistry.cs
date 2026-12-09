namespace GameProject.Interactions;

public sealed class InteractionReactionApplierRegistry : IDisposable
{
    private readonly Dictionary<Type, IEntry> _entries = new();

    private bool _disposed;

    public IDisposable Register<TReaction>(
        IInteractionReactionApplier<TReaction> applier)
        where TReaction : IInteractionReaction
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(applier);

        var entry = new Entry<TReaction>(applier);
        var type = typeof(TReaction);

        if (!_entries.TryAdd(type, entry))
        {
            throw new InvalidOperationException(
                $"An applier for '{type.Name}' is already registered.");
        }

        return new Registration(this, type, entry);
    }

    public int Apply(
        Interaction interaction,
        InteractionContext context,
        InteractionResult result)
    {
        ThrowIfDisposed();

        ArgumentNullException.ThrowIfNull(interaction);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(result.Responses);

        var reactions = new List<IInteractionReaction>();

        foreach (var response in result.Responses)
        {
            ArgumentNullException.ThrowIfNull(response);
            ArgumentNullException.ThrowIfNull(response.Reactions);

            foreach (var reaction in response.Reactions)
            {
                ArgumentNullException.ThrowIfNull(reaction);
                reactions.Add(reaction);
            }
        }

        // Сначала проверяем наличие всех обработчиков.
        // Не начинаем применение, если какой-либо отсутствует.
        var entries = new IEntry[reactions.Count];

        for (var i = 0; i < reactions.Count; i++)
        {
            var reaction = reactions[i];
            var type = reaction.GetType();

            if (!_entries.TryGetValue(type, out var entry))
            {
                throw new InvalidOperationException(
                    $"No applier registered for reaction '{type.Name}'.");
            }

            entries[i] = entry;
        }

        // Затем применяем реакции в порядке их получения.
        for (var i = 0; i < reactions.Count; i++)
        {
            entries[i].Apply(
                interaction,
                context,
                reactions[i]);
        }

        return reactions.Count;
    }

    private void Unregister(Type type, IEntry entry)
    {
        if (_entries.TryGetValue(type, out var current) &&
            ReferenceEquals(current, entry))
        {
            _entries.Remove(type);
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _entries.Clear();
        _disposed = true;
    }

    private interface IEntry
    {
        void Apply(
            Interaction interaction,
            InteractionContext context,
            IInteractionReaction reaction);
    }

    private sealed class Entry<TReaction> : IEntry
        where TReaction : IInteractionReaction
    {
        private readonly IInteractionReactionApplier<TReaction> _applier;

        public Entry(IInteractionReactionApplier<TReaction> applier)
        {
            _applier = applier;
        }

        public void Apply(
            Interaction interaction,
            InteractionContext context,
            IInteractionReaction reaction)
        {
            if (reaction is not TReaction typedReaction)
            {
                throw new InvalidOperationException(
                    "Reaction type does not match its registered applier.");
            }

            _applier.Apply(
                interaction,
                context,
                typedReaction);
        }
    }

    private sealed class Registration : IDisposable
    {
        private InteractionReactionApplierRegistry? _owner;
        private readonly Type _type;
        private readonly IEntry _entry;

        public Registration(
            InteractionReactionApplierRegistry owner,
            Type type,
            IEntry entry)
        {
            _owner = owner;
            _type = type;
            _entry = entry;
        }

        public void Dispose()
        {
            var owner = _owner;

            if (owner is null)
                return;

            _owner = null;
            owner.Unregister(_type, _entry);
        }
    }
}