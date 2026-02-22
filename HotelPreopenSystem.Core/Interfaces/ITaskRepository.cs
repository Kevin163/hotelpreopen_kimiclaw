using HotelPreopenSystem.Core.Entities;
using TaskStatusEnum = HotelPreopenSystem.Core.Enums.TaskStatus;

namespace HotelPreopenSystem.Core.Interfaces;

public interface ITaskRepository : IRepository<ProjectTask>
{
    Task<IEnumerable<ProjectTask>> GetByProjectIdAsync(Guid projectId);
    Task<IEnumerable<ProjectTask>> GetByProjectIdWithDependenciesAsync(Guid projectId);
    Task<IEnumerable<ProjectTask>> GetCriticalPathTasksAsync(Guid projectId);
    Task<IEnumerable<ProjectTask>> GetByStatusAsync(TaskStatusEnum status);
    Task<IEnumerable<ProjectTask>> GetOverdueTasksAsync();
    Task<IEnumerable<ProjectTask>> GetTasksByAssigneeAsync(Guid assigneeId);
    Task<ProjectTask?> GetByIdWithDetailsAsync(Guid id);
    Task CompleteTaskAsync(Guid taskId, Guid completedBy);
}
