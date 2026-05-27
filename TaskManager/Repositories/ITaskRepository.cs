namespace TaskManager.Repositories;

using TaskManager.Models;

public interface ITaskRepository
{
    void Save(WorkTask task);
    WorkTask? GetById(Guid id);
    IEnumerable<WorkTask> GetAll();
    IEnumerable<WorkTask> Search(TaskSearchCriteria criteria);
    bool Delete(Guid id);
    int Count();
}
