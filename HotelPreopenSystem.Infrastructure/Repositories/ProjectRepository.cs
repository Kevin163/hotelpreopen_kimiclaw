using HotelPreopenSystem.Core.Entities;
using HotelPreopenSystem.Core.Enums;
using HotelPreopenSystem.Core.Interfaces;
using HotelPreopenSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HotelPreopenSystem.Infrastructure.Repositories;

public class ProjectRepository : Repository<Project>, IProjectRepository
{
    public ProjectRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Project?> GetByIdWithTasksAsync(Guid id)
    {
        return await _context.Projects
            .Include(p => p.Tasks)
                .ThenInclude(t => t.Predecessors)
            .Include(p => p.Tasks)
                .ThenInclude(t => t.Successors)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<IEnumerable<Project>> GetByStatusAsync(ProjectStatus status)
    {
        return await _context.Projects
            .Where(p => p.Status == status)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<Project>> GetOverdueProjectsAsync()
    {
        var today = DateTime.UtcNow.Date;
        return await _context.Projects
            .Where(p => p.Status == ProjectStatus.Preparing && p.TargetOpeningDate < today)
            .ToListAsync();
    }

    public async Task<ProjectStatistics> GetStatisticsAsync()
    {
        var projects = await _context.Projects.ToListAsync();
        
        var today = DateTime.UtcNow.Date;
        
        return new ProjectStatistics
        {
            TotalProjects = projects.Count,
            PreparingProjects = projects.Count(p => p.Status == ProjectStatus.Preparing),
            ReadyProjects = projects.Count(p => p.Status == ProjectStatus.Ready),
            OpenedProjects = projects.Count(p => p.Status == ProjectStatus.Opened),
            OverdueProjects = projects.Count(p => p.Status == ProjectStatus.Preparing && p.TargetOpeningDate < today),
            TotalBudget = projects.Sum(p => p.TotalBudget),
            AverageProgress = projects.Any() 
                ? projects.Average(p => p.TotalTasks > 0 ? (double)p.CompletedTasks / p.TotalTasks * 100 : 0)
                : 0
        };
    }
}
