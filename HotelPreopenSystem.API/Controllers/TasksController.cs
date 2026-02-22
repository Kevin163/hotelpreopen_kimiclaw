using HotelPreopenSystem.Core.Entities;
using HotelPreopenSystem.Core.Enums;
using HotelPreopenSystem.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using HotelPreopenSystem.API.Hubs;
using TaskStatusEnum = HotelPreopenSystem.Core.Enums.TaskStatus;

namespace HotelPreopenSystem.API.Controllers;

/// <summary>
/// 任务控制器 - 管理项目任务节点
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICriticalPathService _criticalPathService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<TasksController> _logger;

    public TasksController(
        IUnitOfWork unitOfWork,
        ICriticalPathService criticalPathService,
        IHubContext<NotificationHub> hubContext,
        ILogger<TasksController> logger)
    {
        _unitOfWork = unitOfWork;
        _criticalPathService = criticalPathService;
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// 获取所有任务
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProjectTask>>> GetAll()
    {
        var tasks = await _unitOfWork.Tasks.GetAllAsync();
        return Ok(tasks);
    }

    /// <summary>
    /// 根据ID获取任务详情
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectTask>> GetById(Guid id)
    {
        var task = await _unitOfWork.Tasks.GetByIdWithDetailsAsync(id);
        if (task == null)
            return NotFound();

        return Ok(task);
    }

    /// <summary>
    /// 获取项目的所有任务
    /// </summary>
    [HttpGet("by-project/{projectId:guid}")]
    public async Task<ActionResult<IEnumerable<ProjectTask>>> GetByProject(Guid projectId)
    {
        var tasks = await _unitOfWork.Tasks.GetByProjectIdAsync(projectId);
        return Ok(tasks);
    }

    /// <summary>
    /// 获取任务列表（含依赖关系）
    /// </summary>
    [HttpGet("by-project/{projectId:guid}/with-dependencies")]
    public async Task<ActionResult<IEnumerable<ProjectTask>>> GetByProjectWithDependencies(Guid projectId)
    {
        var tasks = await _unitOfWork.Tasks.GetByProjectIdWithDependenciesAsync(projectId);
        return Ok(tasks);
    }

    /// <summary>
    /// 创建新任务
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ProjectTask>> Create([FromBody] CreateTaskRequest request)
    {
        var project = await _unitOfWork.Projects.GetByIdAsync(request.ProjectId);
        if (project == null)
            return BadRequest("项目不存在");

        var task = new ProjectTask
        {
            Id = Guid.NewGuid(),
            ProjectId = request.ProjectId,
            Name = request.Name,
            Description = request.Description,
            PlannedStart = request.PlannedStart,
            PlannedEnd = request.PlannedEnd,
            Duration = request.Duration,
            AssignedTo = request.AssignedTo,
            Status = TaskStatusEnum.Pending,
            ProgressPercent = 0,
            LagDays = request.LagDays,
            IsCriticalPath = false
        };

        await _unitOfWork.Tasks.AddAsync(task);
        
        // 更新项目任务计数
        project.TotalTasks++;
        await _unitOfWork.Projects.UpdateAsync(project);
        
        await _unitOfWork.SaveChangesAsync();

        // 添加依赖关系
        if (request.PredecessorTaskIds?.Any() == true)
        {
            foreach (var predecessorId in request.PredecessorTaskIds)
            {
                var dependency = new TaskDependency
                {
                    Id = Guid.NewGuid(),
                    TaskId = task.Id,
                    PredecessorTaskId = predecessorId,
                    DependencyType = DependencyType.FinishToStart,
                    LagDays = 0
                };
                await _unitOfWork.TaskDependencies.AddAsync(dependency);
            }
            await _unitOfWork.SaveChangesAsync();
        }

        // 重新计算关键路径
        await _criticalPathService.CalculateCriticalPathAsync(request.ProjectId);

        _logger.LogInformation("创建新任务: {TaskId} - {TaskName} 在项目 {ProjectId}", task.Id, task.Name, request.ProjectId);

        // 发送通知给项目负责人
        await _hubContext.Clients.Group($"project_{request.ProjectId}")
            .SendAsync("TaskCreated", new { TaskId = task.Id, TaskName = task.Name });

        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    /// <summary>
    /// 更新任务
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskRequest request)
    {
        var task = await _unitOfWork.Tasks.GetByIdAsync(id);
        if (task == null)
            return NotFound();

        task.Name = request.Name ?? task.Name;
        task.Description = request.Description ?? task.Description;
        task.PlannedStart = request.PlannedStart ?? task.PlannedStart;
        task.PlannedEnd = request.PlannedEnd ?? task.PlannedEnd;
        task.Duration = request.Duration ?? task.Duration;
        task.AssignedTo = request.AssignedTo ?? task.AssignedTo;
        task.Status = request.Status ?? task.Status;
        task.ProgressPercent = request.ProgressPercent ?? task.ProgressPercent;
        task.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Tasks.UpdateAsync(task);
        await _unitOfWork.SaveChangesAsync();

        // 重新计算关键路径
        await _criticalPathService.CalculateCriticalPathAsync(task.ProjectId);

        // 发送任务更新通知
        await _hubContext.Clients.Group($"project_{task.ProjectId}")
            .SendAsync("TaskUpdated", new { TaskId = id, UpdateTime = DateTime.UtcNow });

        return NoContent();
    }

    /// <summary>
    /// 完成任务
    /// </summary>
    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult<CompleteTaskResponse>> CompleteTask(Guid id, [FromBody] CompleteTaskRequest request)
    {
        var task = await _unitOfWork.Tasks.GetByIdWithDetailsAsync(id);
        if (task == null)
            return NotFound();

        // 验证前置任务是否完成
        var incompletePredecessors = task.Predecessors
            .Where(d => d.PredecessorTask.Status != TaskStatusEnum.Completed)
            .Select(d => d.PredecessorTask)
            .ToList();

        if (incompletePredecessors.Any())
        {
            return BadRequest(new CompleteTaskResponse
            {
                Success = false,
                Message = "存在未完成的前置任务",
                IncompletePredecessors = incompletePredecessors.Select(t => t.Name).ToList()
            });
        }

        // 完成任务
        await _unitOfWork.Tasks.CompleteTaskAsync(id, request.CompletedBy);

        _logger.LogInformation("完成任务: {TaskId} - {TaskName}", id, task.Name);

        // 检查采购触发规则
        var procurementTriggers = task.ProcurementTriggers.Where(p => p.TriggerOnComplete && !p.IsTriggered).ToList();
        foreach (var trigger in procurementTriggers)
        {
            trigger.IsTriggered = true;
            trigger.TriggeredAt = DateTime.UtcNow;
            trigger.TriggeredBy = request.CompletedBy.ToString();
            await _unitOfWork.ProcurementTriggers.UpdateAsync(trigger);

            // 发送采购触发通知
            await _hubContext.Clients.Group("role_SupplyChain")
                .SendAsync("ProcurementTriggered", new
                {
                    ProjectId = task.ProjectId,
                    TaskId = id,
                    SkuCode = trigger.SkuCode,
                    Quantity = trigger.EstimatedQuantity
                });
        }

        // 更新项目进度
        var project = await _unitOfWork.Projects.GetByIdAsync(task.ProjectId);
        if (project != null)
        {
            var progress = project.TotalTasks > 0 
                ? (double)project.CompletedTasks / project.TotalTasks * 100 
                : 0;
            
            await _hubContext.Clients.Group($"project_{task.ProjectId}")
                .SendAsync("ProjectProgressUpdated", new
                {
                    ProjectId = task.ProjectId,
                    ProgressPercent = progress,
                    CompletedTasks = project.CompletedTasks,
                    TotalTasks = project.TotalTasks
                });
        }

        // 重新计算关键路径
        await _criticalPathService.CalculateCriticalPathAsync(task.ProjectId);

        // 通知后续任务负责人
        foreach (var successor in task.Successors)
        {
            if (successor.Task.AssignedTo.HasValue)
            {
                await _hubContext.Clients.User(successor.Task.AssignedTo.Value.ToString())
                    .SendAsync("PredecessorCompleted", new
                    {
                        TaskId = successor.Task.Id,
                        TaskName = successor.Task.Name,
                        PredecessorTaskId = id,
                        PredecessorTaskName = task.Name
                    });
            }
        }

        await _unitOfWork.SaveChangesAsync();

        // 发送任务完成通知
        await _hubContext.Clients.Group($"project_{task.ProjectId}")
            .SendAsync("TaskCompleted", new { TaskId = id, TaskName = task.Name, CompletedAt = DateTime.UtcNow });

        return Ok(new CompleteTaskResponse
        {
            Success = true,
            Message = "任务已完成",
            TriggeredProcurements = procurementTriggers.Select(p => p.SkuCode).ToList()
        });
    }

    /// <summary>
    /// 添加任务依赖
    /// </summary>
    [HttpPost("{taskId:guid}/dependencies")]
    public async Task<IActionResult> AddDependency(Guid taskId, [FromBody] AddDependencyRequest request)
    {
        var task = await _unitOfWork.Tasks.GetByIdAsync(taskId);
        if (task == null)
            return NotFound("任务不存在");

        var predecessorTask = await _unitOfWork.Tasks.GetByIdAsync(request.PredecessorTaskId);
        if (predecessorTask == null)
            return NotFound("前置任务不存在");

        // 检查是否已存在依赖
        var existingDependency = await _unitOfWork.TaskDependencies
            .FindAsync(d => d.TaskId == taskId && d.PredecessorTaskId == request.PredecessorTaskId);
        
        if (existingDependency.Any())
            return BadRequest("依赖关系已存在");

        var dependency = new TaskDependency
        {
            Id = Guid.NewGuid(),
            TaskId = taskId,
            PredecessorTaskId = request.PredecessorTaskId,
            DependencyType = request.DependencyType,
            LagDays = request.LagDays
        };

        await _unitOfWork.TaskDependencies.AddAsync(dependency);
        await _unitOfWork.SaveChangesAsync();

        // 重新计算关键路径
        await _criticalPathService.CalculateCriticalPathAsync(task.ProjectId);

        return Ok(dependency);
    }

    /// <summary>
    /// 删除任务
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var task = await _unitOfWork.Tasks.GetByIdAsync(id);
        if (task == null)
            return NotFound();

        var projectId = task.ProjectId;
        
        await _unitOfWork.Tasks.DeleteAsync(task);
        
        // 更新项目任务计数
        var project = await _unitOfWork.Projects.GetByIdAsync(projectId);
        if (project != null)
        {
            project.TotalTasks--;
            if (task.Status == TaskStatusEnum.Completed)
                project.CompletedTasks--;
            await _unitOfWork.Projects.UpdateAsync(project);
        }
        
        await _unitOfWork.SaveChangesAsync();

        // 重新计算关键路径
        await _criticalPathService.CalculateCriticalPathAsync(projectId);

        return NoContent();
    }

    /// <summary>
    /// 获取逾期任务
    /// </summary>
    [HttpGet("overdue")]
    public async Task<ActionResult<IEnumerable<ProjectTask>>> GetOverdue()
    {
        var tasks = await _unitOfWork.Tasks.GetOverdueTasksAsync();
        return Ok(tasks);
    }

    /// <summary>
    /// 获取用户分配的任务
    /// </summary>
    [HttpGet("by-assignee/{assigneeId:guid}")]
    public async Task<ActionResult<IEnumerable<ProjectTask>>> GetByAssignee(Guid assigneeId)
    {
        var tasks = await _unitOfWork.Tasks.GetTasksByAssigneeAsync(assigneeId);
        return Ok(tasks);
    }
}

// DTOs
public class CreateTaskRequest
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime PlannedStart { get; set; }
    public DateTime PlannedEnd { get; set; }
    public int Duration { get; set; }
    public Guid? AssignedTo { get; set; }
    public int LagDays { get; set; }
    public List<Guid>? PredecessorTaskIds { get; set; }
}

public class UpdateTaskRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public DateTime? PlannedStart { get; set; }
    public DateTime? PlannedEnd { get; set; }
    public int? Duration { get; set; }
    public Guid? AssignedTo { get; set; }
    public TaskStatusEnum? Status { get; set; }
    public int? ProgressPercent { get; set; }
}

public class CompleteTaskRequest
{
    public Guid CompletedBy { get; set; }
    public string? Notes { get; set; }
}

public class CompleteTaskResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string>? IncompletePredecessors { get; set; }
    public List<string>? TriggeredProcurements { get; set; }
}

public class AddDependencyRequest
{
    public Guid PredecessorTaskId { get; set; }
    public DependencyType DependencyType { get; set; } = DependencyType.FinishToStart;
    public int LagDays { get; set; }
}
