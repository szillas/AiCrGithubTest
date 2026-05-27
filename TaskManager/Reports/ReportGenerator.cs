namespace TaskManager.Reports;

using System.Text;
using Microsoft.Extensions.Logging;
using TaskManager.Models;

public class ReportGenerator
{
    private readonly ILogger<ReportGenerator> _logger;
    private const int SeparatorWidth = 80;

    public ReportGenerator(ILogger<ReportGenerator> logger)
    {
        _logger = logger;
    }

    public string GenerateDetailedReport(List<WorkTask> tasks)
    {
        if (tasks == null || !tasks.Any())
        {
            _logger.LogWarning("GenerateDetailedReport called with no tasks");
            return "No tasks available for report generation.";
        }

        _logger.LogInformation("Generating detailed report for {Count} task(s)", tasks.Count);
        var now = DateTime.UtcNow;
        var sb = new StringBuilder();

        // Header
        sb.AppendLine(new string('=', SeparatorWidth));
        sb.AppendLine("  TASK MANAGER — DETAILED REPORT");
        sb.AppendLine($"  Generated : {now:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"  Total Tasks: {tasks.Count}");
        sb.AppendLine(new string('=', SeparatorWidth));
        sb.AppendLine();

        // Status summary
        sb.AppendLine("STATUS SUMMARY");
        sb.AppendLine(new string('-', 40));
        sb.AppendLine($"  {"Todo",-14} {tasks.Count(t => t.Status == WorkTaskStatus.Todo),4}");
        sb.AppendLine($"  {"In Progress",-14} {tasks.Count(t => t.Status == WorkTaskStatus.InProgress),4}");
        sb.AppendLine($"  {"In Review",-14} {tasks.Count(t => t.Status == WorkTaskStatus.Review),4}");
        sb.AppendLine($"  {"Done",-14} {tasks.Count(t => t.Status == WorkTaskStatus.Done),4}");
        sb.AppendLine($"  {"Cancelled",-14} {tasks.Count(t => t.Status == WorkTaskStatus.Cancelled),4}");
        sb.AppendLine();

        // Priority breakdown
        sb.AppendLine("PRIORITY BREAKDOWN");
        sb.AppendLine(new string('-', 40));
        sb.AppendLine($"  {"Critical",-14} {tasks.Count(t => t.Priority == TaskPriority.Critical),4}");
        sb.AppendLine($"  {"High",-14} {tasks.Count(t => t.Priority == TaskPriority.High),4}");
        sb.AppendLine($"  {"Medium",-14} {tasks.Count(t => t.Priority == TaskPriority.Medium),4}");
        sb.AppendLine($"  {"Low",-14} {tasks.Count(t => t.Priority == TaskPriority.Low),4}");
        sb.AppendLine();

        // Overdue tasks
        var overdueTasks = tasks
            .Where(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value < now &&
                t.Status != WorkTaskStatus.Done &&
                t.Status != WorkTaskStatus.Cancelled)
            .OrderBy(t => t.DueDate)
            .ToList();

        if (overdueTasks.Any())
        {
            sb.AppendLine($"OVERDUE TASKS ({overdueTasks.Count})");
            sb.AppendLine(new string('-', 40));
            foreach (var task in overdueTasks)
            {
                var daysOverdue = (int)(now - task.DueDate!.Value).TotalDays;
                sb.AppendLine($"  [{task.Priority.ToString().ToUpper(),-8}] {task.Title}");
                sb.AppendLine($"    Assigned : {task.AssignedTo}");
                sb.AppendLine($"    Due      : {task.DueDate:yyyy-MM-dd}  ({daysOverdue} day(s) overdue)");
                sb.AppendLine($"    Status   : {task.Status}");
            }
            sb.AppendLine();
        }

        // Due soon (within 3 days)
        var dueSoon = tasks
            .Where(t =>
                t.DueDate.HasValue &&
                t.DueDate.Value >= now &&
                t.DueDate.Value <= now.AddDays(3) &&
                t.Status != WorkTaskStatus.Done &&
                t.Status != WorkTaskStatus.Cancelled)
            .OrderBy(t => t.DueDate)
            .ToList();

        if (dueSoon.Any())
        {
            sb.AppendLine($"DUE SOON — within 3 days ({dueSoon.Count})");
            sb.AppendLine(new string('-', 40));
            foreach (var task in dueSoon)
            {
                var hoursLeft = (int)(task.DueDate!.Value - now).TotalHours;
                sb.AppendLine($"  [{task.Priority.ToString().ToUpper(),-8}] {task.Title}");
                sb.AppendLine($"    Assigned : {task.AssignedTo}");
                sb.AppendLine($"    Due in   : ~{hoursLeft}h  ({task.DueDate:yyyy-MM-dd HH:mm} UTC)");
            }
            sb.AppendLine();
        }

        // Workload per assignee (active tasks only)
        var activeStatuses = new[] { WorkTaskStatus.Todo, WorkTaskStatus.InProgress, WorkTaskStatus.Review };
        var workloadGroups = tasks
            .Where(t => !string.IsNullOrWhiteSpace(t.AssignedTo) && activeStatuses.Contains(t.Status))
            .GroupBy(t => t.AssignedTo)
            .OrderByDescending(g => g.Count())
            .ToList();

        if (workloadGroups.Any())
        {
            sb.AppendLine("WORKLOAD BY ASSIGNEE (active tasks)");
            sb.AppendLine(new string('-', 40));
            foreach (var group in workloadGroups)
            {
                var totalEstimated = group.Sum(t => t.EstimatedHours);
                var totalSpent = group.Sum(t => t.ActualHours);
                var remaining = Math.Max(0, totalEstimated - totalSpent);
                sb.AppendLine($"  {group.Key}");
                sb.AppendLine($"    Tasks     : {group.Count()}");
                sb.AppendLine($"    Estimated : {totalEstimated}h  |  Spent: {totalSpent}h  |  Remaining: ~{remaining}h");
            }
            sb.AppendLine();
        }

        // Full task list
        sb.AppendLine("ALL TASKS");
        sb.AppendLine(new string('-', SeparatorWidth));
        foreach (var task in tasks.OrderByDescending(t => t.Priority).ThenBy(t => t.DueDate))
        {
            var dueDateStr = task.DueDate.HasValue
                ? task.DueDate.Value.ToString("yyyy-MM-dd")
                : "Not set";
            var overdueFlag = overdueTasks.Contains(task) ? "  *** OVERDUE ***" : string.Empty;

            sb.AppendLine($"[{task.Priority.ToString().ToUpper(),-8}] {task.Title}{overdueFlag}");
            sb.AppendLine($"  ID          : {task.Id}");
            sb.AppendLine($"  Status      : {task.Status}");
            sb.AppendLine($"  Assigned to : {(string.IsNullOrWhiteSpace(task.AssignedTo) ? "(unassigned)" : task.AssignedTo)}");
            sb.AppendLine($"  Due date    : {dueDateStr}");
            sb.AppendLine($"  Hours       : Estimated={task.EstimatedHours}h  Actual={task.ActualHours}h");

            if (task.Tags?.Any() == true)
                sb.AppendLine($"  Tags        : {string.Join(", ", task.Tags)}");

            if (!string.IsNullOrWhiteSpace(task.Description))
                sb.AppendLine($"  Description : {task.Description}");

            sb.AppendLine();
        }

        // Footer
        sb.AppendLine(new string('=', SeparatorWidth));
        sb.AppendLine("END OF REPORT");
        sb.AppendLine(new string('=', SeparatorWidth));

        _logger.LogInformation("Detailed report generated successfully ({Length} chars)", sb.Length);
        return sb.ToString();
    }

    public string GenerateSummaryReport(List<WorkTask> tasks)
    {
        if (tasks == null || !tasks.Any())
            return "No data.";

        var now = DateTime.UtcNow;
        var sb = new StringBuilder();

        sb.AppendLine("=== SUMMARY ===");
        sb.AppendLine($"Total    : {tasks.Count}");
        sb.AppendLine($"Overdue  : {tasks.Count(t => t.DueDate < now && t.Status != WorkTaskStatus.Done && t.Status != WorkTaskStatus.Cancelled)}");
        sb.AppendLine($"Done     : {tasks.Count(t => t.Status == WorkTaskStatus.Done)}");
        sb.AppendLine($"Critical : {tasks.Count(t => t.Priority == TaskPriority.Critical && t.Status != WorkTaskStatus.Done)}");

        return sb.ToString();
    }
}
