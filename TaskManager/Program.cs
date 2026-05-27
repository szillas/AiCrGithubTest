using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TaskManager.Models;
using TaskManager.Notifications;
using TaskManager.Repositories;
using TaskManager.Reports;
using TaskManager.Services;
using TaskManager.Validators;

// ── Dependency Injection setup ──────────────────────────────────────────────
var services = new ServiceCollection();

services.AddLogging(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Information);
});

services.AddSingleton<ITaskRepository, TaskRepository>();
services.AddSingleton<TaskValidator>();
services.AddSingleton<NotificationService>();
services.AddSingleton<ITaskService, TaskService>();
services.AddSingleton<ReportGenerator>();

var sp = services.BuildServiceProvider();

// ── Resolve top-level services ───────────────────────────────────────────────
var logger = sp.GetRequiredService<ILogger<Program>>();
var taskService = sp.GetRequiredService<ITaskService>();
var reportGenerator = sp.GetRequiredService<ReportGenerator>();

logger.LogInformation("Task Manager Application starting...");

// ── Seed sample tasks ────────────────────────────────────────────────────────
var seedTasks = new List<WorkTask>
{
    new WorkTask
    {
        Id = Guid.NewGuid(),
        Title = "Implement JWT authentication",
        Description = "Add user authentication with JWT tokens and refresh token rotation",
        Priority = TaskPriority.High,
        Status = WorkTaskStatus.InProgress,
        AssignedTo = "alice@example.com",
        CreatedAt = DateTime.UtcNow.AddDays(-5),
        DueDate = DateTime.UtcNow.AddDays(2),
        EstimatedHours = 16,
        ActualHours = 6,
        Tags = new List<string> { "backend", "security", "sprint-1" }
    },
    new WorkTask
    {
        Id = Guid.NewGuid(),
        Title = "Fix null reference in order processing",
        Description = "NullReferenceException thrown intermittently in the order fulfilment pipeline",
        Priority = TaskPriority.Critical,
        Status = WorkTaskStatus.InProgress,
        AssignedTo = "bob@example.com",
        CreatedAt = DateTime.UtcNow.AddDays(-3),
        DueDate = DateTime.UtcNow.AddDays(-1),   // already overdue
        EstimatedHours = 4,
        ActualHours = 2,
        Tags = new List<string> { "bug", "urgent" }
    },
    new WorkTask
    {
        Id = Guid.NewGuid(),
        Title = "Write unit tests for payment service",
        Description = "Achieve at least 80 % code coverage for the payment module",
        Priority = TaskPriority.Medium,
        Status = WorkTaskStatus.Todo,
        AssignedTo = "carol@example.com",
        CreatedAt = DateTime.UtcNow.AddDays(-2),
        DueDate = DateTime.UtcNow.AddDays(7),
        EstimatedHours = 8,
        ActualHours = 0,
        Tags = new List<string> { "testing", "quality" }
    },
    new WorkTask
    {
        Id = Guid.NewGuid(),
        Title = "Update Swagger / OpenAPI documentation",
        Description = "Sync API docs with the latest endpoint changes introduced in v1.9",
        Priority = TaskPriority.Low,
        Status = WorkTaskStatus.InProgress,
        AssignedTo = "alice@example.com",
        CreatedAt = DateTime.UtcNow.AddDays(-10),
        DueDate = DateTime.UtcNow.AddDays(14),
        EstimatedHours = 6,
        ActualHours = 1,
        Tags = new List<string> { "docs" }
    },
    new WorkTask
    {
        Id = Guid.NewGuid(),
        Title = "Database schema migration for v2.0",
        Description = "Migrate the users table to support multi-tenancy with a tenant_id column",
        Priority = TaskPriority.High,
        Status = WorkTaskStatus.Review,
        AssignedTo = "bob@example.com",
        CreatedAt = DateTime.UtcNow.AddDays(-7),
        DueDate = DateTime.UtcNow.AddDays(3),
        EstimatedHours = 12,
        ActualHours = 10,
        Tags = new List<string> { "database", "migration", "sprint-1" }
    },
    new WorkTask
    {
        Id = Guid.NewGuid(),
        Title = "Set up CI/CD pipeline",
        Description = "Configure GitHub Actions workflows for build, test, and deploy stages",
        Priority = TaskPriority.Medium,
        Status = WorkTaskStatus.Todo,
        AssignedTo = "carol@example.com",
        CreatedAt = DateTime.UtcNow.AddDays(-1),
        DueDate = DateTime.UtcNow.AddDays(10),
        EstimatedHours = 10,
        ActualHours = 0,
        Tags = new List<string> { "devops", "automation" }
    }
};

foreach (var task in seedTasks)
{
    taskService.AddTask(task);
}

logger.LogInformation("Seeded {Count} tasks", seedTasks.Count);

// ── Batch processing ─────────────────────────────────────────────────────────
var batchOptions = new BatchOptions
{
    IncludeCancelled = false,
    StrictValidation = false,
    AutoAssign = true,
    DefaultAssignee = "team@example.com",
    TagsToAdd = new List<string> { "batch-processed" }
};

var batchResult = taskService.ProcessTaskBatch(seedTasks, batchOptions);

logger.LogInformation(
    "Batch result — Success={Success}, Processed={Processed}, Failed={Failed}, Overdue={Overdue}",
    batchResult.Success, batchResult.ProcessedCount, batchResult.FailedCount, batchResult.OverdueTasks.Count);

// ── Search demo ───────────────────────────────────────────────────────────────
var highPriorityActive = taskService.SearchTasks(new TaskSearchCriteria
{
    MinPriority = TaskPriority.High,
    Statuses = new List<WorkTaskStatus> { WorkTaskStatus.Todo, WorkTaskStatus.InProgress, WorkTaskStatus.Review },
    SortBy = TaskSortField.DueDate,
    SortDescending = false
});

logger.LogInformation("High-priority active tasks: {Count}", highPriorityActive.Count());

// ── Generate and print report ─────────────────────────────────────────────────
var allTasks = taskService.GetAllTasks().ToList();
var report = reportGenerator.GenerateDetailedReport(allTasks);
Console.WriteLine(report);

logger.LogInformation("Task Manager Application finished.");
