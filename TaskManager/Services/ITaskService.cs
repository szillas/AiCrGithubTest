namespace TaskManager.Services;

using TaskManager.Models;

public interface ITaskService
{
    void AddTask(WorkTask task);
    WorkTask? GetTask(Guid id);
    IEnumerable<WorkTask> GetAllTasks();
    bool UpdateTask(WorkTask task);
    bool DeleteTask(Guid id);
    IEnumerable<WorkTask> SearchTasks(TaskSearchCriteria criteria);
    TaskBatchResult ProcessTaskBatch(IEnumerable<WorkTask> tasks, BatchOptions options);
}
