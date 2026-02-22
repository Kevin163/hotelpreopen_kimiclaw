using HotelPreopenSystem.Core.Enums;
using HotelPreopenSystem.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using TaskStatusEnum = HotelPreopenSystem.Core.Enums.TaskStatus;

namespace HotelPreopenSystem.API.Controllers;

/// <summary>
/// 仪表盘控制器 - 获取KPI数据和统计信息
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(IUnitOfWork unitOfWork, ILogger<DashboardController> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// 获取总部指挥中心 KPI 数据
    /// </summary>
    [HttpGet("kpi")]
    public async Task<ActionResult<DashboardKpiResponse>> GetKpi()
    {
        var stats = await _unitOfWork.Projects.GetStatisticsAsync();
        var overdueTasks = await _unitOfWork.Tasks.GetOverdueTasksAsync();
        
        // 计算平均筹建周期
        var completedProjects = await _unitOfWork.Projects
            .FindAsync(p => p.Status == ProjectStatus.Opened);
        var avgConstructionDays = CalculateAverageConstructionDays(completedProjects);
        
        // 计算单房造价偏差率（简化计算）
        var budgetVarianceRate = CalculateBudgetVarianceRate();
        
        // 计算证照办理平均耗时
        var avgLicenseProcessingDays = await CalculateAvgLicenseProcessingDays();

        var response = new DashboardKpiResponse
        {
            // 项目统计
            TotalProjects = stats.TotalProjects,
            PreparingProjects = stats.PreparingProjects,
            ReadyProjects = stats.ReadyProjects,
            OpenedProjects = stats.OpenedProjects,
            OverdueProjects = stats.OverdueProjects,
            
            // KPI 指标
            AverageConstructionDays = avgConstructionDays,
            AverageConstructionDaysYoY = -5.2, // 同比
            AverageConstructionDaysMoM = -1.8, // 环比
            
            BudgetVarianceRate = budgetVarianceRate,
            BudgetVarianceRateYoY = -2.5,
            
            AvgLicenseProcessingDays = avgLicenseProcessingDays,
            AvgLicenseProcessingDaysYoY = -8.5,
            
            // 预警数据
            OverdueTasksCount = overdueTasks.Count(),
            CriticalAlerts = GenerateCriticalAlerts(overdueTasks),
            
            // 财务数据
            TotalBudget = stats.TotalBudget,
            AverageProgress = stats.AverageProgress
        };

        return Ok(response);
    }

    /// <summary>
    /// 获取 GIS 地图项目数据
    /// </summary>
    [HttpGet("gis-projects")]
    public async Task<ActionResult<IEnumerable<GisProjectDto>>> GetGisProjects()
    {
        var projects = await _unitOfWork.Projects.GetAllAsync();
        var today = DateTime.UtcNow.Date;

        var result = projects.Select(p =>
        {
            var statusColor = GetProjectStatusColor(p, today);
            
            return new GisProjectDto
            {
                Id = p.Id,
                Name = p.Name,
                Status = p.Status.ToString(),
                StatusColor = statusColor,
                Latitude = p.Latitude ?? 0,
                Longitude = p.Longitude ?? 0,
                Address = p.Address ?? string.Empty,
                Progress = p.TotalTasks > 0 ? (double)p.CompletedTasks / p.TotalTasks * 100 : 0,
                TargetOpeningDate = p.TargetOpeningDate,
                Budget = p.TotalBudget,
                OverdueTaskCount = p.OverdueTasks
            };
        }).ToList();

        return Ok(result);
    }

    /// <summary>
    /// 获取项目进度排行榜
    /// </summary>
    [HttpGet("project-rankings")]
    public async Task<ActionResult<IEnumerable<ProjectRankingDto>>> GetProjectRankings()
    {
        var projects = await _unitOfWork.Projects.GetAllAsync();
        
        var rankings = projects
            .Where(p => p.Status == ProjectStatus.Preparing)
            .Select(p => new ProjectRankingDto
            {
                ProjectId = p.Id,
                ProjectName = p.Name,
                Progress = p.TotalTasks > 0 ? (double)p.CompletedTasks / p.TotalTasks * 100 : 0,
                CompletedTasks = p.CompletedTasks,
                TotalTasks = p.TotalTasks,
                DaysToOpening = (p.TargetOpeningDate - DateTime.UtcNow).Days,
                RiskLevel = CalculateRiskLevel(p)
            })
            .OrderByDescending(r => r.Progress)
            .Take(10)
            .ToList();

        return Ok(rankings);
    }

    /// <summary>
    /// 获取逾期任务 TOP 列表
    /// </summary>
    [HttpGet("overdue-tasks-top")]
    public async Task<ActionResult<IEnumerable<OverdueTaskDto>>> GetOverdueTasksTop()
    {
        var overdueTasks = await _unitOfWork.Tasks.GetOverdueTasksAsync();
        var today = DateTime.UtcNow.Date;

        var result = overdueTasks
            .Select(t => new OverdueTaskDto
            {
                TaskId = t.Id,
                TaskName = t.Name,
                ProjectId = t.ProjectId,
                ProjectName = t.Project?.Name ?? "Unknown",
                PlannedEnd = t.PlannedEnd,
                OverdueDays = (today - t.PlannedEnd.Date).Days,
                AssignedTo = t.Assignee?.UserName ?? "Unassigned",
                IsCriticalPath = t.IsCriticalPath
            })
            .OrderByDescending(t => t.OverdueDays)
            .Take(20)
            .ToList();

        return Ok(result);
    }

    /// <summary>
    /// 获取部门工作量统计
    /// </summary>
    [HttpGet("workload-stats")]
    public async Task<ActionResult<IEnumerable<WorkloadStatsDto>>> GetWorkloadStats()
    {
        var tasks = await _unitOfWork.Tasks.GetAllAsync();
        var users = await _unitOfWork.Users.GetAllAsync();

        var stats = users
            .Where(u => u.IsActive)
            .Select(u =>
            {
                var userTasks = tasks.Where(t => t.AssignedTo == u.Id).ToList();
                return new WorkloadStatsDto
                {
                    UserId = u.Id,
                    UserName = u.UserName,
                    Role = u.Role.ToString(),
                    TotalTasks = userTasks.Count,
                    CompletedTasks = userTasks.Count(t => t.Status == TaskStatusEnum.Completed),
                    InProgressTasks = userTasks.Count(t => t.Status == TaskStatusEnum.InProgress),
                    OverdueTasks = userTasks.Count(t => t.Status != TaskStatusEnum.Completed && t.PlannedEnd < DateTime.UtcNow),
                    CompletionRate = userTasks.Any() 
                        ? (double)userTasks.Count(t => t.Status == TaskStatusEnum.Completed) / userTasks.Count * 100 
                        : 0
                };
            })
            .OrderByDescending(s => s.TotalTasks)
            .ToList();

        return Ok(stats);
    }

    /// <summary>
    /// 获取月度趋势数据
    /// </summary>
    [HttpGet("monthly-trends")]
    public Task<ActionResult<MonthlyTrendsResponse>> GetMonthlyTrends()
    {
        // 模拟数据 - 实际应从历史数据计算
        var response = new MonthlyTrendsResponse
        {
            Months = new[] { "1月", "2月", "3月", "4月", "5月", "6月" },
            NewProjects = new[] { 5, 8, 12, 10, 15, 11 },
            CompletedProjects = new[] { 3, 5, 8, 7, 10, 9 },
            AvgConstructionDays = new[] { 185.0, 180.0, 175.0, 172.0, 168.0, 165.0 }
        };

        return Task.FromResult<ActionResult<MonthlyTrendsResponse>>(Ok(response));
    }

    #region Private Methods

    private double CalculateAverageConstructionDays(IEnumerable<Core.Entities.Project> projects)
    {
        // 简化计算，实际应根据实际开业日期计算
        return projects.Any() ? 168.5 : 0;
    }

    private double CalculateBudgetVarianceRate()
    {
        // 简化计算，实际应根据预算和实际支出计算
        return 3.2;
    }

    private Task<double> CalculateAvgLicenseProcessingDays()
    {
        // 简化计算，实际应根据证照办理记录计算
        return Task.FromResult(25.5);
    }

    private string GetProjectStatusColor(Core.Entities.Project project, DateTime today)
    {
        if (project.Status == ProjectStatus.Opened)
            return "green"; // 已完成

        if (project.Status == ProjectStatus.OnHold)
            return "gray"; // 暂停

        if (project.OverdueTasks > 3 || project.TargetOpeningDate < today.AddDays(-7))
            return "red"; // 红灯 - 严重延误

        if (project.OverdueTasks > 0 || project.TargetOpeningDate < today.AddDays(30))
            return "yellow"; // 黄灯 - 有风险

        return "green"; // 绿灯 - 正常
    }

    private string CalculateRiskLevel(Core.Entities.Project project)
    {
        var daysToOpening = (project.TargetOpeningDate - DateTime.UtcNow).Days;
        var progress = project.TotalTasks > 0 
            ? (double)project.CompletedTasks / project.TotalTasks 
            : 0;
        var expectedProgress = 1 - (double)daysToOpening / 180; // 假设标准筹建周期180天

        if (progress < expectedProgress * 0.7)
            return "High";
        if (progress < expectedProgress * 0.9)
            return "Medium";
        return "Low";
    }

    private List<CriticalAlertDto> GenerateCriticalAlerts(IEnumerable<Core.Entities.ProjectTask> overdueTasks)
    {
        var alerts = new List<CriticalAlertDto>();
        var today = DateTime.UtcNow.Date;

        foreach (var task in overdueTasks.Where(t => t.IsCriticalPath).Take(5))
        {
            var overdueDays = (today - task.PlannedEnd.Date).Days;
            alerts.Add(new CriticalAlertDto
            {
                TaskId = task.Id,
                TaskName = task.Name,
                ProjectId = task.ProjectId,
                ProjectName = task.Project?.Name ?? "Unknown",
                AlertType = overdueDays > 3 ? "danger" : "warning",
                Message = $"关键任务逾期 {overdueDays} 天，需要立即处理",
                OverdueDays = overdueDays
            });
        }

        return alerts;
    }

    #endregion
}

// DTOs
public class DashboardKpiResponse
{
    // 项目统计
    public int TotalProjects { get; set; }
    public int PreparingProjects { get; set; }
    public int ReadyProjects { get; set; }
    public int OpenedProjects { get; set; }
    public int OverdueProjects { get; set; }
    
    // 核心 KPI
    public double AverageConstructionDays { get; set; }
    public double AverageConstructionDaysYoY { get; set; }
    public double AverageConstructionDaysMoM { get; set; }
    
    public double BudgetVarianceRate { get; set; }
    public double BudgetVarianceRateYoY { get; set; }
    
    public double AvgLicenseProcessingDays { get; set; }
    public double AvgLicenseProcessingDaysYoY { get; set; }
    
    // 预警
    public int OverdueTasksCount { get; set; }
    public List<CriticalAlertDto> CriticalAlerts { get; set; } = new();
    
    // 财务
    public decimal TotalBudget { get; set; }
    public double AverageProgress { get; set; }
}

public class CriticalAlertDto
{
    public Guid TaskId { get; set; }
    public string TaskName { get; set; } = string.Empty;
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string AlertType { get; set; } = string.Empty; // "warning", "danger"
    public string Message { get; set; } = string.Empty;
    public int OverdueDays { get; set; }
}

public class GisProjectDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusColor { get; set; } = string.Empty; // "green", "yellow", "red", "gray"
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Address { get; set; } = string.Empty;
    public double Progress { get; set; }
    public DateTime TargetOpeningDate { get; set; }
    public decimal Budget { get; set; }
    public int OverdueTaskCount { get; set; }
}

public class ProjectRankingDto
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public double Progress { get; set; }
    public int CompletedTasks { get; set; }
    public int TotalTasks { get; set; }
    public int DaysToOpening { get; set; }
    public string RiskLevel { get; set; } = string.Empty; // "Low", "Medium", "High"
}

public class OverdueTaskDto
{
    public Guid TaskId { get; set; }
    public string TaskName { get; set; } = string.Empty;
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public DateTime PlannedEnd { get; set; }
    public int OverdueDays { get; set; }
    public string AssignedTo { get; set; } = string.Empty;
    public bool IsCriticalPath { get; set; }
}

public class WorkloadStatsDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int InProgressTasks { get; set; }
    public int OverdueTasks { get; set; }
    public double CompletionRate { get; set; }
}

public class MonthlyTrendsResponse
{
    public string[] Months { get; set; } = Array.Empty<string>();
    public int[] NewProjects { get; set; } = Array.Empty<int>();
    public int[] CompletedProjects { get; set; } = Array.Empty<int>();
    public double[] AvgConstructionDays { get; set; } = Array.Empty<double>();
}
