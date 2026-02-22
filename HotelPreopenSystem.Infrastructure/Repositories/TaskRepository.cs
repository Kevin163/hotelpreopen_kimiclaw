using HotelPreopenSystem.Core.Entities;
using HotelPreopenSystem.Core.Enums;
using HotelPreopenSystem.Core.Interfaces;
using HotelPreopenSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using TaskStatusEnum = HotelPreopenSystem.Core.Enums.TaskStatus;

namespace HotelPreopenSystem.Infrastructure.Repositories;

public class TaskRepository : Repository<ProjectTask>, ITaskRepository
{
    public TaskRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<ProjectTask>> GetByProjectIdAsync(Guid projectId)
    {
        return await _context.Tasks
            .Where(t => t.ProjectId == projectId)
            .Include(t => t.Assignee)
            .OrderBy(t => t.PlannedStart)
            .ToListAsync();
    }

    public async Task<IEnumerable<ProjectTask>> GetByProjectIdWithDependenciesAsync(Guid projectId)
    {
        return await _context.Tasks
            .Where(t => t.ProjectId == projectId)
            .Include(t => t.Predecessors)
                .ThenInclude(d => d.PredecessorTask)
            .Include(t => t.Successors)
                .ThenInclude(d => d.Task)
            .Include(t => t.Assignee)
            .ToListAsync();
    }

    public async Task<IEnumerable<ProjectTask>> GetCriticalPathTasksAsync(Guid projectId)
    {
        return await _context.Tasks
            .Where(t => t.ProjectId == projectId && t.IsCriticalPath)
            .OrderBy(t => t.PlannedStart)
            .ToListAsync();
    }

    public async Task<IEnumerable<ProjectTask>> GetByStatusAsync(TaskStatusEnum status)
    {
        return await _context.Tasks
            .Where(t => t.Status == status)
            .Include(t => t.Project)
            .Include(t => t.Assignee)
            .ToListAsync();
    }

    public async Task<IEnumerable<ProjectTask>> GetOverdueTasksAsync()
    {
        var today = DateTime.UtcNow.Date;
        return await _context.Tasks
            .Where(t => t.Status != TaskStatusEnum.Completed && t.PlannedEnd < today)
            .Include(t => t.Project)
            .Include(t => t.Assignee)
            .ToListAsync();
    }

    public async Task<IEnumerable<ProjectTask>> GetTasksByAssigneeAsync(Guid assigneeId)
    {
        return await _context.Tasks
            .Where(t => t.AssignedTo == assigneeId)
            .Include(t => t.Project)
            .OrderByDescending(t => t.PlannedEnd)
            .ToListAsync();
    }

    public async Task<ProjectTask?> GetByIdWithDetailsAsync(Guid id)
    {
        return await _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Assignee)
            .Include(t => t.Predecessors)
                .ThenInclude(d => d.PredecessorTask)
            .Include(t => t.Successors)
                .ThenInclude(d => d.Task)
            .Include(t => t.Inspections)
            .Include(t => t.ProcurementTriggers)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task CompleteTaskAsync(Guid taskId, Guid completedBy)
    {
        var task = await _context.Tasks.FindAsync(taskId);
        if (task != null)
        {
            task.Status = TaskStatusEnum.Completed;
            task.ActualEnd = DateTime.UtcNow;
            task.ProgressPercent = 100;
            task.UpdatedAt = DateTime.UtcNow;
            
            // 更新项目完成数
            var project = await _context.Projects.FindAsync(task.ProjectId);
            if (project != null)
            {
                project.CompletedTasks++;
                project.UpdatedAt = DateTime.UtcNow;
            }
            
            await _context.SaveChangesAsync();
        }
    }
}
