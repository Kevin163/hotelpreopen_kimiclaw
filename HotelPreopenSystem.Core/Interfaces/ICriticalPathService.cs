using HotelPreopenSystem.Core.Entities;

namespace HotelPreopenSystem.Core.Interfaces;

public interface ICriticalPathService
{
    /// <summary>
    /// 计算项目的关键路径
    /// </summary>
    Task<CriticalPathResult> CalculateCriticalPathAsync(Guid projectId);
    
    /// <summary>
    /// 计算所有任务的最早/最晚开始和结束时间
    /// </summary>
    Task<Dictionary<Guid, TaskSchedule>> CalculateTaskSchedulesAsync(Guid projectId);
    
    /// <summary>
    /// 重新计算整个项目的关键路径
    /// </summary>
    Task RecalculateProjectAsync(Guid projectId);
}

public class CriticalPathResult
{
    public Guid ProjectId { get; set; }
    public List<Guid> CriticalTaskIds { get; set; } = new();
    public int ProjectDuration { get; set; }
    public DateTime? ProjectStartDate { get; set; }
    public DateTime? ProjectEndDate { get; set; }
    public List<TaskSchedule> TaskSchedules { get; set; } = new();
}

public class TaskSchedule
{
    public Guid TaskId { get; set; }
    public string TaskName { get; set; } = string.Empty;
    public DateTime? EarliestStart { get; set; }
    public DateTime? EarliestFinish { get; set; }
    public DateTime? LatestStart { get; set; }
    public DateTime? LatestFinish { get; set; }
    public int TotalFloat { get; set; }
    public int FreeFloat { get; set; }
    public bool IsOnCriticalPath { get; set; }
}
