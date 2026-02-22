using System.ComponentModel.DataAnnotations;

namespace HotelPreopenSystem.Core.Entities;

public class InspectionRecord
{
    public Guid Id { get; set; }
    
    // 关联的任务
    public Guid TaskId { get; set; }
    
    // 图片URL
    [MaxLength(500)]
    public string ImageUrl { get; set; } = string.Empty;
    
    // 缩略图URL
    [MaxLength(500)]
    public string? ThumbnailUrl { get; set; }
    
    // GPS位置
    public double? GpsLat { get; set; }
    public double? GpsLng { get; set; }
    
    // 时间戳
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    // 巡检人
    public Guid InspectorId { get; set; }
    
    [MaxLength(500)]
    public string? Notes { get; set; }
    
    // 状态
    public bool IsApproved { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public Guid? ApprovedBy { get; set; }
    
    // 水印信息（存储为JSON）
    [MaxLength(1000)]
    public string? WatermarkData { get; set; }
    
    // 导航属性
    public ProjectTask Task { get; set; } = null!;
    public ApplicationUser Inspector { get; set; } = null!;
}
