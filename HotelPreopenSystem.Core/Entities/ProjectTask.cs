using HotelPreopenSystem.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace HotelPreopenSystem.Core.Entities;

public class ProjectTask
{
    public Guid Id { get; set; }
    
    public Guid ProjectId { get; set; }
    
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    // 进度控制
    public DateTime PlannedStart { get; set; }
    public DateTime PlannedEnd { get; set; }
    public DateTime? ActualStart { get; set; }
    public DateTime? ActualEnd { get; set; }
    
    // 关键路径逻辑
    public bool IsCriticalPath { get; set; }
    public int LagDays { get; set; } // 滞后天数
    
    // 任务状态
    public Enums.TaskStatus Status { get; set; } = Enums.TaskStatus.Pending;
    public int ProgressPercent { get; set; } // 0-100
    
    // 负责人
    public Guid? AssignedTo { get; set; }
    
    // 工期（天数）
    public int Duration { get; set; }
    
    // CPM 计算字段
    public DateTime? EarliestStart { get; set; }
    public DateTime? EarliestFinish { get; set; }
    public DateTime? LatestStart { get; set; }
    public DateTime? LatestFinish { get; set; }
    public int? TotalFloat { get; set; } // 总浮动时间
    public int? FreeFloat { get; set; }  // 自由浮动时间
    
    // 时间戳
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // 导航属性
    public Project Project { get; set; } = null!;
    public ApplicationUser? Assignee { get; set; }
    public ICollection<TaskDependency> Predecessors { get; set; } = new List<TaskDependency>();
    public ICollection<TaskDependency> Successors { get; set; } = new List<TaskDependency>();
    public ICollection<InspectionRecord> Inspections { get; set; } = new List<InspectionRecord>();
    public ICollection<ProcurementTrigger> ProcurementTriggers { get; set; } = new List<ProcurementTrigger>();
}
