using OnlineStore.Application.Repositories;
using OnlineStore.Domain.Common;

namespace OnlineStore.Infrastructure.Repositories;

public sealed class InMemoryRepository<T> : IRepository<T>
    where T : Entity
{
    private readonly List<T> _items = [];
    private readonly Lock _lock = new();

    public void Add(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        lock (_lock)
        {
            if (_items.Contains(entity))
            {
                throw new InvalidOperationException($"{typeof(T).Name} with id {entity.Id} already exists.");
            }

            _items.Add(entity);
        }
    }

    public bool Remove(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        lock (_lock)
        {
            return _items.Remove(entity);
        }
    }

    public T? GetById(Guid id)
    {
        lock (_lock)
        {
            return _items.FirstOrDefault(item => item.Id == id);
        }
    }

    // Returns a snapshot so callers can enumerate it while other requests add items.
    public IReadOnlyCollection<T> GetAll()
    {
        lock (_lock)
        {
            return _items.ToList().AsReadOnly();
        }
    }
}
