namespace TaskManager.Notifications;

using System.Text;
using Microsoft.Extensions.Logging;
using TaskManager.Models;

public class NotificationService
{
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(ILogger<NotificationService> logger)
    {
        _logger = logger;
    }

    public void SendOverdueNotifications(List<WorkTask> overdueTasks)
    {
        if (overdueTasks == null || !overdueTasks.Any())
        {
            _logger.LogDebug("No overdue tasks to notify about.");
            return;
        }

        _logger.LogInformation("Preparing overdue notifications for {Count} task(s)", overdueTasks.Count);

        // Group by assignee so each person gets one consolidated email
        var tasksByAssignee = overdueTasks
            .Where(t => !string.IsNullOrWhiteSpace(t.AssignedTo))
            .GroupBy(t => t.AssignedTo)
            .ToList();

        var now = DateTime.UtcNow;
        var notificationsSent = 0;
        var notificationsFailed = 0;

        foreach (var assigneeGroup in tasksByAssignee)
        {
            var assignee = assigneeGroup.Key;
            var assigneeTasks = assigneeGroup.ToList();

            try
            {
                var subject = assigneeTasks.Count == 1
                    ? $"Overdue Task: {assigneeTasks[0].Title}"
                    : $"You have {assigneeTasks.Count} overdue tasks";

                var body = BuildNotificationBody(assigneeTasks, now);

                _logger.LogInformation(
                    "Sending overdue notification to {Assignee}: Subject='{Subject}', TaskCount={Count}",
                    assignee, subject, assigneeTasks.Count);

                SimulateSendEmail(assignee, subject, body);
                notificationsSent++;

                // Escalate critical overdue tasks to management
                var criticalTasks = assigneeTasks
                    .Where(t => t.Priority == TaskPriority.Critical)
                    .ToList();

                if (criticalTasks.Any())
                {
                    var escalationSubject =
                        $"ESCALATION: {criticalTasks.Count} critical overdue task(s) assigned to {assignee}";

                    _logger.LogWarning(
                        "Escalating {Count} critical overdue task(s) for {Assignee} to management",
                        criticalTasks.Count, assignee);

                    SimulateSendEmail(
                        "management@example.com",
                        escalationSubject,
                        BuildNotificationBody(criticalTasks, now));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send overdue notification to {Assignee}", assignee);
                notificationsFailed++;
            }
        }

        _logger.LogInformation(
            "Notification dispatch complete. Sent: {Sent}, Failed: {Failed}",
            notificationsSent, notificationsFailed);
    }

    public void SendTaskAssignedNotification(WorkTask task, string previousAssignee)
    {
        if (task == null)
            throw new ArgumentNullException(nameof(task));

        if (string.IsNullOrWhiteSpace(task.AssignedTo))
        {
            _logger.LogDebug("Task {Id} has no assignee — skipping assignment notification", task.Id);
            return;
        }

        var subject = $"Task Assigned: {task.Title}";
        var body = new StringBuilder()
            .AppendLine($"A task has been assigned to you.")
            .AppendLine()
            .AppendLine($"Title:    {task.Title}")
            .AppendLine($"Priority: {task.Priority}")
            .AppendLine($"Status:   {task.Status}")
            .AppendLine($"Due Date: {(task.DueDate.HasValue ? task.DueDate.Value.ToString("yyyy-MM-dd") : "Not set")}")
            .AppendLine()
            .AppendLine(task.Description)
            .ToString();

        _logger.LogInformation("Notifying {Assignee} about newly assigned task '{Title}'",
            task.AssignedTo, task.Title);

        SimulateSendEmail(task.AssignedTo, subject, body);

        if (!string.IsNullOrWhiteSpace(previousAssignee) &&
            !string.Equals(previousAssignee, task.AssignedTo, StringComparison.OrdinalIgnoreCase))
        {
            SimulateSendEmail(
                previousAssignee,
                $"Task Unassigned: {task.Title}",
                $"The task '{task.Title}' has been reassigned to {task.AssignedTo}.");
        }
    }

    private string BuildNotificationBody(List<WorkTask> tasks, DateTime now)
    {
        var sb = new StringBuilder();
        sb.AppendLine("The following tasks are overdue and require your immediate attention:");
        sb.AppendLine();

        foreach (var task in tasks.OrderByDescending(t => t.Priority))
        {
            var daysOverdue = (int)(now - task.DueDate!.Value).TotalDays;
            sb.AppendLine($"  [{task.Priority.ToString().ToUpper()}] {task.Title}");
            sb.AppendLine($"    Due date:   {task.DueDate:yyyy-MM-dd} ({daysOverdue} day(s) overdue)");
            sb.AppendLine($"    Status:     {task.Status}");
            sb.AppendLine($"    Estimated:  {task.EstimatedHours}h");
            sb.AppendLine();
        }

        sb.AppendLine("Please update the task statuses or reach out to your team lead.");
        return sb.ToString();
    }

    private void SimulateSendEmail(string recipient, string subject, string body)
    {
        // In a real implementation this would call an SMTP client or HTTP notification API.
        _logger.LogDebug("[EmailSim] To={Recipient} | Subject={Subject} | BodyLength={Length}",
            recipient, subject, body.Length);
    }
}
