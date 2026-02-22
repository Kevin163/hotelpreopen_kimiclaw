using HotelPreopenSystem.Core.Entities;
using HotelPreopenSystem.Core.Enums;
using HotelPreopenSystem.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using HotelPreopenSystem.API.Hubs;

namespace HotelPreopenSystem.API.Controllers;

/// <summary>
/// 项目控制器 - 管理酒店筹开项目
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICriticalPathService _criticalPathService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<ProjectsController> _logger;

    public ProjectsController(
        IUnitOfWork unitOfWork,
        ICriticalPathService criticalPathService,
        IHubContext<NotificationHub> hubContext,
        ILogger<ProjectsController> logger)
    {
        _unitOfWork = unitOfWork;
        _criticalPathService = criticalPathService;
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// 获取所有项目
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Project>>> GetAll()
    {
        var projects = await _unitOfWork.Projects.GetAllAsync();
        return Ok(projects);
    }

    /// <summary>
    /// 根据ID获取项目
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Project>> GetById(Guid id)
    {
        var project = await _unitOfWork.Projects.GetByIdWithTasksAsync(id);
        if (project == null)
            return NotFound();

        return Ok(project);
    }

    /// <summary>
    /// 创建新项目
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<Project>> Create([FromBody] CreateProjectRequest request)
    {
        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            TotalBudget = request.TotalBudget,
            TargetOpeningDate = request.TargetOpeningDate,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Address = request.Address,
            Status = ProjectStatus.Preparing,
            TotalTasks = 0,
            CompletedTasks = 0,
            OverdueTasks = 0
        };

        await _unitOfWork.Projects.AddAsync(project);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("创建新项目: {ProjectId} - {ProjectName}", project.Id, project.Name);

        return CreatedAtAction(nameof(GetById), new { id = project.Id }, project);
    }

    /// <summary>
    /// 更新项目
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProjectRequest request)
    {
        var project = await _unitOfWork.Projects.GetByIdAsync(id);
        if (project == null)
            return NotFound();

        project.Name = request.Name ?? project.Name;
        project.Description = request.Description ?? project.Description;
        project.TotalBudget = request.TotalBudget ?? project.TotalBudget;
        project.TargetOpeningDate = request.TargetOpeningDate ?? project.TargetOpeningDate;
        project.Latitude = request.Latitude ?? project.Latitude;
        project.Longitude = request.Longitude ?? project.Longitude;
        project.Address = request.Address ?? project.Address;
        project.Status = request.Status ?? project.Status;
        project.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Projects.UpdateAsync(project);
        await _unitOfWork.SaveChangesAsync();

        // 发送项目更新通知
        await _hubContext.Clients.Group($"project_{id}")
            .SendAsync("ProjectUpdated", new { ProjectId = id, UpdateTime = DateTime.UtcNow });

        return NoContent();
    }

    /// <summary>
    /// 删除项目
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var project = await _unitOfWork.Projects.GetByIdAsync(id);
        if (project == null)
            return NotFound();

        await _unitOfWork.Projects.DeleteAsync(project);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("删除项目: {ProjectId}", id);

        return NoContent();
    }

    /// <summary>
    /// 根据状态获取项目
    /// </summary>
    [HttpGet("by-status/{status}")]
    public async Task<ActionResult<IEnumerable<Project>>> GetByStatus(ProjectStatus status)
    {
        var projects = await _unitOfWork.Projects.GetByStatusAsync(status);
        return Ok(projects);
    }

    /// <summary>
    /// 获取逾期项目
    /// </summary>
    [HttpGet("overdue")]
    public async Task<ActionResult<IEnumerable<Project>>> GetOverdue()
    {
        var projects = await _unitOfWork.Projects.GetOverdueProjectsAsync();
        return Ok(projects);
    }

    /// <summary>
    /// 获取甘特图数据
    /// </summary>
    [HttpGet("{id:guid}/gantt")]
    public async Task<ActionResult<GanttDataResponse>> GetGanttData(Guid id)
    {
        var project = await _unitOfWork.Projects.GetByIdWithTasksAsync(id);
        if (project == null)
            return NotFound();

        var tasks = await _unitOfWork.Tasks.GetByProjectIdWithDependenciesAsync(id);
        var criticalPath = await _criticalPathService.CalculateCriticalPathAsync(id);

        var ganttTasks = tasks.Select(t => new GanttTaskDto
        {
            Id = t.Id,
            Name = t.Name,
            StartDate = t.PlannedStart,
            EndDate = t.PlannedEnd,
            ActualStart = t.ActualStart,
            ActualEnd = t.ActualEnd,
            Progress = t.ProgressPercent,
            Duration = t.Duration,
            ParentId = null, // 简化处理，不考虑层级
            IsCritical = t.IsCriticalPath,
            Status = t.Status.ToString(),
            AssignedTo = t.Assignee?.UserName,
            Dependencies = t.Predecessors.Select(d => d.PredecessorTaskId.ToString()).ToList()
        }).ToList();

        var ganttLinks = tasks.SelectMany(t => t.Predecessors.Select(d => new GanttLinkDto
        {
            Id = d.Id,
            Source = d.PredecessorTaskId,
            Target = t.Id,
            Type = d.DependencyType.ToString()
        })).ToList();

        var response = new GanttDataResponse
        {
            ProjectId = id,
            ProjectName = project.Name,
            Tasks = ganttTasks,
            Links = ganttLinks,
            CriticalPath = criticalPath.CriticalTaskIds,
            ProjectStart = criticalPath.ProjectStartDate,
            ProjectEnd = criticalPath.ProjectEndDate
        };

        return Ok(response);
    }

    /// <summary>
    /// 重新计算项目关键路径
    /// </summary>
    [HttpPost("{id:guid}/recalculate")]
    public async Task<ActionResult<CriticalPathResult>> RecalculateCriticalPath(Guid id)
    {
        var project = await _unitOfWork.Projects.GetByIdAsync(id);
        if (project == null)
            return NotFound();

        var result = await _criticalPathService.CalculateCriticalPathAsync(id);
        
        // 发送进度更新通知
        await _hubContext.Clients.Group($"project_{id}")
            .SendAsync("CriticalPathRecalculated", new { ProjectId = id, Timestamp = DateTime.UtcNow });

        return Ok(result);
    }
}

// DTOs
public class CreateProjectRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal TotalBudget { get; set; }
    public DateTime TargetOpeningDate { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Address { get; set; }
}

public class UpdateProjectRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public decimal? TotalBudget { get; set; }
    public DateTime? TargetOpeningDate { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Address { get; set; }
    public ProjectStatus? Status { get; set; }
}

public class GanttDataResponse
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public List<GanttTaskDto> Tasks { get; set; } = new();
    public List<GanttLinkDto> Links { get; set; } = new();
    public List<Guid> CriticalPath { get; set; } = new();
    public DateTime? ProjectStart { get; set; }
    public DateTime? ProjectEnd { get; set; }
}

public class GanttTaskDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime? ActualStart { get; set; }
    public DateTime? ActualEnd { get; set; }
    public int Progress { get; set; }
    public int Duration { get; set; }
    public Guid? ParentId { get; set; }
    public bool IsCritical { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? AssignedTo { get; set; }
    public List<string> Dependencies { get; set; } = new();
}

public class GanttLinkDto
{
    public Guid Id { get; set; }
    public Guid Source { get; set; }
    public Guid Target { get; set; }
    public string Type { get; set; } = string.Empty;
}
