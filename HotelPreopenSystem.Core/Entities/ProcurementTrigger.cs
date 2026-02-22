using System.ComponentModel.DataAnnotations;

namespace HotelPreopenSystem.Core.Entities;

public class ProcurementTrigger
{
    public Guid Id { get; set; }
    
    // 关联的任务
    public Guid TaskId { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string SkuCode { get; set; } = string.Empty;
    
    [MaxLength(200)]
    public string? SkuName { get; set; }
    
    // 数量计算规则 (如: 按房量 * 1.1)
    [MaxLength(500)]
    public string QuantityRule { get; set; } = string.Empty;
    
    // 预估数量
    public decimal EstimatedQuantity { get; set; }
    
    // 触发条件
    public bool TriggerOnComplete { get; set; } = true; // 任务完成时触发
    public bool TriggerOnStart { get; set; } = false;   // 任务开始时触发
    
    // 提前天数（在任务完成/开始前几天触发）
    public int LeadDays { get; set; }
    
    // 状态
    public bool IsTriggered { get; set; }
    public DateTime? TriggeredAt { get; set; }
    public string? TriggeredBy { get; set; }
    
    // 导航属性
    public ProjectTask Task { get; set; } = null!;
}
