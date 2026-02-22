using HotelPreopenSystem.Core.Enums;

namespace HotelPreopenSystem.Core.Entities;

public class TaskDependency
{
    public Guid Id { get; set; }
    
    // 当前任务
    public Guid TaskId { get; set; }
    
    // 前置任务
    public Guid PredecessorTaskId { get; set; }
    
    // 依赖类型
    public DependencyType DependencyType { get; set; } = DependencyType.FinishToStart;
    
    // 滞后时间（天）
    public int LagDays { get; set; }
    
    // 导航属性
    public ProjectTask Task { get; set; } = null!;
    public ProjectTask PredecessorTask { get; set; } = null!;
}
