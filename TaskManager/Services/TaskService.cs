namespace TaskManager.Services;

using Microsoft.Extensions.Logging;
using TaskManager.Models;
using TaskManager.Notifications;
using TaskManager.Repositories;
using TaskManager.Validators;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _repository;
    private readonly TaskValidator _validator;
    private readonly NotificationService _notificationService;
    private readonly ILogger<TaskService> _logger;

    public TaskService(
        ITaskRepository repository,
        TaskValidator validator,
        NotificationService notificationService,
        ILogger<TaskService> logger)
    {
        _repository = repository;
        _validator = validator;
        _notificationService = notificationService;
        _logger = logger;
    }

    public void AddTask(WorkTask task)
    {
        var errors = _validator.ValidateTask(task);
        if (errors.Any())
            throw new ArgumentException($"Task validation failed: {string.Join("; ", errors)}");

        _repository.Save(task);
        _logger.LogInformation("Added task '{Title}' with ID {Id}", task.Title, task.Id);
    }

    public WorkTask? GetTask(Guid id) => _repository.GetById(id);

    public IEnumerable<WorkTask> GetAllTasks() => _repository.GetAll();

    public bool UpdateTask(WorkTask task)
    {
        var existing = _repository.GetById(task.Id);
        if (existing == null)
        {
            _logger.LogWarning("UpdateTask: Task {Id} not found", task.Id);
            return false;
        }

        var errors = _validator.ValidateTask(task);
        if (errors.Any())
        {
            _logger.LogWarning("UpdateTask: Validation failed for {Id}: {Errors}",
                task.Id, string.Join("; ", errors));
            return false;
        }

        var previousAssignee = existing.AssignedTo;
        _repository.Save(task);

        if (!string.Equals(previousAssignee, task.AssignedTo, StringComparison.OrdinalIgnoreCase))
        {
            _notificationService.SendTaskAssignedNotification(task, previousAssignee);
        }

        _logger.LogInformation("Updated task {Id}", task.Id);
        return true;
    }

    public bool DeleteTask(Guid id) => _repository.Delete(id);

    public IEnumerable<WorkTask> SearchTasks(TaskSearchCriteria criteria) =>
        _repository.Search(criteria);

    public TaskBatchResult ProcessTaskBatch(IEnumerable<WorkTask> tasks, BatchOptions options)
    {
        if (tasks == null)
            throw new ArgumentNullException(nameof(tasks));
        if (options == null)
            throw new ArgumentNullException(nameof(options));

        var taskList = tasks.ToList();
        var result = new TaskBatchResult
        {
            ProcessedAt = DateTime.UtcNow,
            TotalCount = taskList.Count
        };

        // Validate all tasks upfront
        var validationErrors = new List<string>();
        foreach (var task in taskList)
        {
            var errors = _validator.ValidateTask(task);
            if (errors.Any())
            {
                validationErrors.AddRange(errors.Select(e => $"Task '{task.Title}' ({task.Id}): {e}"));
            }
        }

        if (validationErrors.Any() && options.StrictValidation)
        {
            result.Success = false;
            result.Errors = validationErrors;
            _logger.LogWarning("Batch processing aborted due to {Count} validation error(s)", validationErrors.Count);
            return result;
        }

        // Exclude cancelled tasks unless explicitly requested
        if (!options.IncludeCancelled)
        {
            taskList = taskList.Where(t => t.Status != WorkTaskStatus.Cancelled).ToList();
        }

        // Identify overdue tasks
        var now = DateTime.UtcNow;
        var overdueTasks = taskList
            .Where(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value < now &&
                t.Status != WorkTaskStatus.Done &&
                t.Status != WorkTaskStatus.Cancelled)
            .ToList();

        foreach (var overdueTask in overdueTasks)
        {
            var daysOverdue = (int)(now - overdueTask.DueDate!.Value).TotalDays;
            _logger.LogWarning(
                "Task '{Title}' (ID: {Id}) is {Days} day(s) overdue. Assigned to: {Assignee}",
                overdueTask.Title, overdueTask.Id, daysOverdue, overdueTask.AssignedTo);
            result.OverdueTasks.Add(overdueTask.Id);
        }

        // Sort: highest priority first, then earliest due date, then oldest creation date
        var sortedTasks = taskList
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.DueDate ?? DateTime.MaxValue)
            .ThenBy(t => t.CreatedAt)
            .ToList();

        var processedCount = 0;
        var failedCount = 0;

        foreach (var task in sortedTasks)
        {
            try
            {
                // Auto-assign if the task has no assignee
                if (options.AutoAssign && string.IsNullOrWhiteSpace(task.AssignedTo))
                {
                    _logger.LogDebug("Auto-assigning task {Id} to {Assignee}",
                        task.Id, options.DefaultAssignee);
                    task.AssignedTo = options.DefaultAssignee;
                }

                // Append batch tags
                if (options.TagsToAdd?.Any() == true)
                {
                    task.Tags ??= new List<string>();
                    foreach (var tag in options.TagsToAdd)
                    {
                        if (!task.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase))
                        {
                            task.Tags.Add(tag);
                        }
                    }
                }

                _repository.Save(task);
                processedCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process task '{Title}' ({Id}): {Message}",
                    task.Title, task.Id, ex.Message);
                failedCount++;
                result.FailedTaskIds.Add(task.Id);
            }
        }

        // Send consolidated overdue notifications after batch is complete
        if (overdueTasks.Any())
        {
            _notificationService.SendOverdueNotifications(overdueTasks);
        }

        result.Success = failedCount == 0;
        result.ProcessedCount = processedCount;
        result.FailedCount = failedCount;

        _logger.LogInformation(
            "Batch complete. Total={Total}, Processed={Processed}, Failed={Failed}, Overdue={Overdue}",
            taskList.Count, processedCount, failedCount, overdueTasks.Count);

        return result;
    }
}
