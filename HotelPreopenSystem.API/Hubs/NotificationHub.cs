using Microsoft.AspNetCore.SignalR;

namespace HotelPreopenSystem.API.Hubs;

/// <summary>
/// SignalR 通知中心 - 用于实时推送任务状态更新、预警等信息
/// </summary>
public class NotificationHub : Hub
{
    private readonly ILogger<NotificationHub> _logger;

    public NotificationHub(ILogger<NotificationHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 客户端连接时调用
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("客户端已连接: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// 客户端断开连接时调用
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("客户端已断开连接: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// 用户加入项目组
    /// </summary>
    public async Task JoinProjectGroup(string projectId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"project_{projectId}");
        _logger.LogInformation("用户 {ConnectionId} 加入项目组: {ProjectId}", Context.ConnectionId, projectId);
    }

    /// <summary>
    /// 用户离开项目组
    /// </summary>
    public async Task LeaveProjectGroup(string projectId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"project_{projectId}");
        _logger.LogInformation("用户 {ConnectionId} 离开项目组: {ProjectId}", Context.ConnectionId, projectId);
    }

    /// <summary>
    /// 用户加入角色组
    /// </summary>
    public async Task JoinRoleGroup(string role)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"role_{role}");
    }

    /// <summary>
    /// 发送任务状态变更通知
    /// </summary>
    public async Task SendTaskStatusChanged(string projectId, string taskId, string status, string message)
    {
        await Clients.Group($"project_{projectId}").SendAsync("TaskStatusChanged", new
        {
            TaskId = taskId,
            Status = status,
            Message = message,
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// 发送预警通知
    /// </summary>
    public async Task SendAlert(string projectId, string alertType, string title, string message)
    {
        await Clients.Group($"project_{projectId}").SendAsync("Alert", new
        {
            Type = alertType,  // "warning", "danger", "info"
            Title = title,
            Message = message,
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// 发送任务逾期预警（给区域总监）
    /// </summary>
    public async Task SendOverdueAlert(string taskId, string taskName, string projectId, int overdueDays)
    {
        await Clients.Group("role_VP").SendAsync("OverdueAlert", new
        {
            TaskId = taskId,
            TaskName = taskName,
            ProjectId = projectId,
            OverdueDays = overdueDays,
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// 发送采购触发通知
    /// </summary>
    public async Task SendProcurementTrigger(string projectId, string taskId, string skuCode, decimal quantity)
    {
        await Clients.Group("role_SupplyChain").SendAsync("ProcurementTrigger", new
        {
            ProjectId = projectId,
            TaskId = taskId,
            SkuCode = skuCode,
            Quantity = quantity,
            Timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// 发送项目进度更新
    /// </summary>
    public async Task SendProjectProgressUpdate(string projectId, double progressPercent, int completedTasks, int totalTasks)
    {
        await Clients.Group($"project_{projectId}").SendAsync("ProjectProgressUpdated", new
        {
            ProjectId = projectId,
            ProgressPercent = progressPercent,
            CompletedTasks = completedTasks,
            TotalTasks = totalTasks,
            Timestamp = DateTime.UtcNow
        });
    }
}
