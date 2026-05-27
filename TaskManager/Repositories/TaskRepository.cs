namespace TaskManager.Repositories;

using Microsoft.Extensions.Logging;
using TaskManager.Models;

public class TaskRepository : ITaskRepository
{
    private readonly Dictionary<Guid, WorkTask> _store = new();
    private readonly ILogger<TaskRepository> _logger;

    public TaskRepository(ILogger<TaskRepository> logger)
    {
        _logger = logger;
    }

    public void Save(WorkTask task)
    {
        _store[task.Id] = task;
        _logger.LogDebug("Saved task {Id}", task.Id);
    }

    public WorkTask? GetById(Guid id)
    {
        _store.TryGetValue(id, out var task);
        return task;
    }

    public IEnumerable<WorkTask> GetAll() => _store.Values.ToList();

    public bool Delete(Guid id)
    {
        var removed = _store.Remove(id);
        if (removed)
            _logger.LogDebug("Deleted task {Id}", id);
        return removed;
    }

    public int Count() => _store.Count;

    public IEnumerable<WorkTask> Search(TaskSearchCriteria criteria)
    {
        if (criteria == null)
            throw new ArgumentNullException(nameof(criteria));

        _logger.LogDebug("Searching tasks with criteria: Statuses={Statuses}, MinPriority={MinPriority}, Text={Text}",
            criteria.Statuses, criteria.MinPriority, criteria.SearchText);

        var query = _store.Values.AsEnumerable();

        // Filter by status
        if (criteria.Statuses?.Any() == true)
        {
            query = query.Where(t => criteria.Statuses.Contains(t.Status));
        }

        // Filter by priority range
        if (criteria.MinPriority.HasValue)
        {
            query = query.Where(t => t.Priority >= criteria.MinPriority.Value);
        }

        if (criteria.MaxPriority.HasValue)
        {
            query = query.Where(t => t.Priority <= criteria.MaxPriority.Value);
        }

        // Filter by assignee (case-insensitive)
        if (!string.IsNullOrWhiteSpace(criteria.AssignedTo))
        {
            query = query.Where(t =>
                string.Equals(t.AssignedTo, criteria.AssignedTo, StringComparison.OrdinalIgnoreCase));
        }

        // Filter by tags (any match)
        if (criteria.Tags?.Any() == true)
        {
            query = query.Where(t =>
                t.Tags != null &&
                criteria.Tags.Any(tag => t.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)));
        }

        // Full-text search in title and description
        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            var searchText = criteria.SearchText.ToLowerInvariant();
            query = query.Where(t =>
                t.Title.ToLowerInvariant().Contains(searchText) ||
                t.Description.ToLowerInvariant().Contains(searchText));
        }

        // Filter by due date range
        if (criteria.DueDateFrom.HasValue)
        {
            query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value >= criteria.DueDateFrom.Value);
        }

        if (criteria.DueDateTo.HasValue)
        {
            query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value <= criteria.DueDateTo.Value);
        }

        // Filter by created date range
        if (criteria.CreatedFrom.HasValue)
        {
            query = query.Where(t => t.CreatedAt >= criteria.CreatedFrom.Value);
        }

        if (criteria.CreatedTo.HasValue)
        {
            query = query.Where(t => t.CreatedAt <= criteria.CreatedTo.Value);
        }

        // Filter overdue tasks only
        if (criteria.OverdueOnly)
        {
            var now = DateTime.UtcNow;
            query = query.Where(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value < now &&
                t.Status != WorkTaskStatus.Done &&
                t.Status != WorkTaskStatus.Cancelled);
        }

        // Apply sorting
        query = criteria.SortBy switch
        {
            TaskSortField.Priority => criteria.SortDescending
                ? query.OrderByDescending(t => t.Priority)
                : query.OrderBy(t => t.Priority),
            TaskSortField.DueDate => criteria.SortDescending
                ? query.OrderByDescending(t => t.DueDate ?? DateTime.MaxValue)
                : query.OrderBy(t => t.DueDate ?? DateTime.MaxValue),
            TaskSortField.CreatedAt => criteria.SortDescending
                ? query.OrderByDescending(t => t.CreatedAt)
                : query.OrderBy(t => t.CreatedAt),
            TaskSortField.Title => criteria.SortDescending
                ? query.OrderByDescending(t => t.Title)
                : query.OrderBy(t => t.Title),
            _ => query.OrderByDescending(t => t.Priority).ThenBy(t => t.DueDate ?? DateTime.MaxValue)
        };

        // Apply pagination
        if (criteria.Skip.HasValue && criteria.Skip.Value > 0)
        {
            query = query.Skip(criteria.Skip.Value);
        }

        if (criteria.Take.HasValue && criteria.Take.Value > 0)
        {
            query = query.Take(criteria.Take.Value);
        }

        var results = query.ToList();
        _logger.LogDebug("Search returned {Count} task(s)", results.Count);
        return results;
    }
}
