using HotelPreopenSystem.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace HotelPreopenSystem.Core.Entities;

public class Project
{
    public Guid Id { get; set; }
    
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(500)]
    public string? Description { get; set; }
    
    public ProjectStatus Status { get; set; } = ProjectStatus.Preparing;
    
    [Required]
    public decimal TotalBudget { get; set; }
    
    [Required]
    public DateTime TargetOpeningDate { get; set; }
    
    // 地理位置 - 经纬度
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    
    [MaxLength(200)]
    public string? Address { get; set; }
    
    // 项目统计
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int OverdueTasks { get; set; }
    
    // 时间戳
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    // 导航属性
    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
}
