namespace TaskManager.Validators;

using Microsoft.Extensions.Logging;
using TaskManager.Models;

public class TaskValidator
{
    private readonly ILogger<TaskValidator> _logger;

    public TaskValidator(ILogger<TaskValidator> logger)
    {
        _logger = logger;
    }

    public List<string> ValidateTask(WorkTask task)
    {
        var errors = new List<string>();

        if (task == null)
        {
            errors.Add("Task cannot be null.");
            return errors;
        }

        // Validate ID
        if (task.Id == Guid.Empty)
        {
            errors.Add("Task ID must not be empty.");
        }

        // Validate title
        if (string.IsNullOrWhiteSpace(task.Title))
        {
            errors.Add("Task title is required.");
        }
        else if (task.Title.Length < 3)
        {
            errors.Add("Task title must be at least 3 characters long.");
        }
        else if (task.Title.Length > 200)
        {
            errors.Add("Task title must not exceed 200 characters.");
        }

        // Validate description
        if (task.Description != null && task.Description.Length > 2000)
        {
            errors.Add("Task description must not exceed 2000 characters.");
        }

        // Validate due date consistency
        if (task.DueDate.HasValue)
        {
            if (task.DueDate.Value < task.CreatedAt)
            {
                errors.Add("Due date cannot be earlier than the creation date.");
            }
        }

        // Validate assignee email format
        if (!string.IsNullOrWhiteSpace(task.AssignedTo))
        {
            if (!task.AssignedTo.Contains('@'))
            {
                errors.Add("AssignedTo must be a valid email address.");
            }
            else if (task.AssignedTo.Length > 254)
            {
                errors.Add("AssignedTo email address must not exceed 254 characters.");
            }
            else
            {
                var parts = task.AssignedTo.Split('@');
                if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
                {
                    errors.Add("AssignedTo email address is not in a valid format.");
                }
                else if (!parts[1].Contains('.'))
                {
                    errors.Add("AssignedTo email domain must contain at least one dot.");
                }
            }
        }

        // Validate estimated hours
        if (task.EstimatedHours < 0)
        {
            errors.Add("Estimated hours cannot be negative.");
        }
        else if (task.EstimatedHours > 10000)
        {
            errors.Add("Estimated hours exceeds the maximum allowed value of 10000.");
        }

        // Validate actual hours
        if (task.ActualHours < 0)
        {
            errors.Add("Actual hours cannot be negative.");
        }

        // Validate tags
        if (task.Tags != null)
        {
            var emptyTagFound = false;
            foreach (var tag in task.Tags)
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    if (!emptyTagFound)
                    {
                        errors.Add("Tags must not contain empty values.");
                        emptyTagFound = true;
                    }
                }
                else if (tag.Length > 50)
                {
                    errors.Add($"Tag '{tag}' exceeds the maximum allowed length of 50 characters.");
                }
            }

            if (task.Tags.Distinct(StringComparer.OrdinalIgnoreCase).Count() != task.Tags.Count)
            {
                errors.Add("Tags must not contain duplicate values (case-insensitive).");
            }
        }

        // Validate completion state consistency
        if (task.Status == WorkTaskStatus.Done && !task.CompletedAt.HasValue)
        {
            errors.Add("A task with Done status must have a CompletedAt timestamp.");
        }

        if (task.CompletedAt.HasValue && task.Status != WorkTaskStatus.Done)
        {
            errors.Add("CompletedAt should only be set when the task status is Done.");
        }

        if (errors.Any())
        {
            _logger.LogDebug("Validation found {Count} error(s) for task {Id}", errors.Count, task.Id);
        }

        return errors;
    }
}
