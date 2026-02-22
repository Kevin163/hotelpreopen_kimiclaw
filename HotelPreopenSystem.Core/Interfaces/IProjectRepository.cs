using HotelPreopenSystem.Core.Entities;

namespace HotelPreopenSystem.Core.Interfaces;

public interface IProjectRepository : IRepository<Project>
{
    Task<Project?> GetByIdWithTasksAsync(Guid id);
    Task<IEnumerable<Project>> GetByStatusAsync(Enums.ProjectStatus status);
    Task<IEnumerable<Project>> GetOverdueProjectsAsync();
    Task<ProjectStatistics> GetStatisticsAsync();
}

public class ProjectStatistics
{
    public int TotalProjects { get; set; }
    public int PreparingProjects { get; set; }
    public int ReadyProjects { get; set; }
    public int OpenedProjects { get; set; }
    public int OverdueProjects { get; set; }
    public decimal TotalBudget { get; set; }
    public double AverageProgress { get; set; }
}
