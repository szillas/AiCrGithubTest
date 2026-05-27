namespace TaskManager.Models;

public class WorkTask
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public WorkTaskStatus Status { get; set; } = WorkTaskStatus.Todo;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string AssignedTo { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public int EstimatedHours { get; set; }
    public int ActualHours { get; set; }
}

public enum TaskPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public enum WorkTaskStatus
{
    Todo,
    InProgress,
    Review,
    Done,
    Cancelled
}

public enum TaskSortField
{
    Priority,
    DueDate,
    CreatedAt,
    Title
}

public class TaskSearchCriteria
{
    public List<WorkTaskStatus>? Statuses { get; set; }
    public TaskPriority? MinPriority { get; set; }
    public TaskPriority? MaxPriority { get; set; }
    public string? AssignedTo { get; set; }
    public List<string>? Tags { get; set; }
    public string? SearchText { get; set; }
    public DateTime? DueDateFrom { get; set; }
    public DateTime? DueDateTo { get; set; }
    public DateTime? CreatedFrom { get; set; }
    public DateTime? CreatedTo { get; set; }
    public bool OverdueOnly { get; set; }
    public TaskSortField SortBy { get; set; } = TaskSortField.Priority;
    public bool SortDescending { get; set; } = true;
    public int? Skip { get; set; }
    public int? Take { get; set; }
}

public class BatchOptions
{
    public bool IncludeCancelled { get; set; } = false;
    public bool StrictValidation { get; set; } = true;
    public bool AutoAssign { get; set; } = false;
    public string DefaultAssignee { get; set; } = string.Empty;
    public List<string>? TagsToAdd { get; set; }
}

public class TaskBatchResult
{
    public bool Success { get; set; }
    public DateTime ProcessedAt { get; set; }
    public int TotalCount { get; set; }
    public int ProcessedCount { get; set; }
    public int FailedCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<Guid> OverdueTasks { get; set; } = new();
    public List<Guid> FailedTaskIds { get; set; } = new();
}
