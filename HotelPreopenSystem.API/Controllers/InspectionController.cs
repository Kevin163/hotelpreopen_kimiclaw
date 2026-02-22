using HotelPreopenSystem.Core.Entities;
using HotelPreopenSystem.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using HotelPreopenSystem.API.Hubs;
using System.Text.Json;

namespace HotelPreopenSystem.API.Controllers;

/// <summary>
/// 巡检控制器 - 管理现场巡检记录
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class InspectionController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<InspectionController> _logger;
    private readonly IWebHostEnvironment _environment;

    public InspectionController(
        IUnitOfWork unitOfWork,
        IHubContext<NotificationHub> hubContext,
        ILogger<InspectionController> logger,
        IWebHostEnvironment environment)
    {
        _unitOfWork = unitOfWork;
        _hubContext = hubContext;
        _logger = logger;
        _environment = environment;
    }

    /// <summary>
    /// 获取所有巡检记录
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<InspectionRecord>>> GetAll()
    {
        var records = await _unitOfWork.Inspections.GetAllAsync();
        return Ok(records);
    }

    /// <summary>
    /// 根据ID获取巡检记录
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InspectionRecord>> GetById(Guid id)
    {
        var record = await _unitOfWork.Inspections.GetByIdAsync(id);
        if (record == null)
            return NotFound();

        return Ok(record);
    }

    /// <summary>
    /// 获取任务的巡检记录
    /// </summary>
    [HttpGet("by-task/{taskId:guid}")]
    public async Task<ActionResult<IEnumerable<InspectionRecord>>> GetByTask(Guid taskId)
    {
        var records = await _unitOfWork.Inspections
            .FindAsync(r => r.TaskId == taskId);
        return Ok(records);
    }

    /// <summary>
    /// 上传巡检记录（支持图片）
    /// </summary>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<InspectionRecord>> Upload([FromForm] UploadInspectionRequest request)
    {
        // 验证任务是否存在
        var task = await _unitOfWork.Tasks.GetByIdWithDetailsAsync(request.TaskId);
        if (task == null)
            return BadRequest("任务不存在");

        // 验证用户是否存在
        var user = await _unitOfWork.Users.GetByIdAsync(request.InspectorId);
        if (user == null)
            return BadRequest("巡检人不存在");

        // 验证 GPS 是否在项目围栏范围内（500米）
        if (request.GpsLat.HasValue && request.GpsLng.HasValue && 
            task.Project?.Latitude.HasValue == true && task.Project?.Longitude.HasValue == true)
        {
            var distance = CalculateDistance(
                request.GpsLat.Value, request.GpsLng.Value,
                task.Project.Latitude.Value, task.Project.Longitude.Value);
            
            if (distance > 500)
            {
                return BadRequest($"GPS位置超出项目围栏范围（距离: {distance:F0}米，限制: 500米）");
            }
        }

        // 保存图片
        string imageUrl = string.Empty;
        string thumbnailUrl = string.Empty;
        
        if (request.Image != null && request.Image.Length > 0)
        {
            var uploadsFolder = Path.Combine(_environment.WebRootPath ?? "wwwroot", "inspections");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid()}_{request.Image.FileName}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await request.Image.CopyToAsync(fileStream);
            }

            imageUrl = $"/inspections/{uniqueFileName}";
        }

        // 构建水印数据
        var watermarkData = new
        {
            GPS = request.GpsLat.HasValue && request.GpsLng.HasValue 
                ? $"{request.GpsLat:F6}, {request.GpsLng:F6}" 
                : "N/A",
            Timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
            Inspector = user.UserName,
            InspectorId = user.Id,
            TaskName = task.Name,
            ProjectName = task.Project?.Name
        };

        var record = new InspectionRecord
        {
            Id = Guid.NewGuid(),
            TaskId = request.TaskId,
            ImageUrl = imageUrl,
            ThumbnailUrl = thumbnailUrl,
            GpsLat = request.GpsLat,
            GpsLng = request.GpsLng,
            Timestamp = DateTime.UtcNow,
            InspectorId = request.InspectorId,
            Notes = request.Notes,
            IsApproved = false,
            WatermarkData = JsonSerializer.Serialize(watermarkData)
        };

        await _unitOfWork.Inspections.AddAsync(record);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("上传巡检记录: {RecordId} 任务: {TaskId} 巡检人: {InspectorId}", 
            record.Id, request.TaskId, request.InspectorId);

        // 发送通知给项目经理
        await _hubContext.Clients.Group($"project_{task.ProjectId}")
            .SendAsync("InspectionUploaded", new
            {
                RecordId = record.Id,
                TaskId = request.TaskId,
                TaskName = task.Name,
                InspectorId = request.InspectorId,
                InspectorName = user.UserName,
                Timestamp = record.Timestamp
            });

        return CreatedAtAction(nameof(GetById), new { id = record.Id }, record);
    }

    /// <summary>
    /// 审核巡检记录
    /// </summary>
    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, [FromBody] ApproveInspectionRequest request)
    {
        var record = await _unitOfWork.Inspections.GetByIdAsync(id);
        if (record == null)
            return NotFound();

        record.IsApproved = request.IsApproved;
        record.ApprovedAt = DateTime.UtcNow;
        record.ApprovedBy = request.ApprovedBy;

        await _unitOfWork.Inspections.UpdateAsync(record);
        await _unitOfWork.SaveChangesAsync();

        var task = await _unitOfWork.Tasks.GetByIdAsync(record.TaskId);
        
        // 如果审核通过且是隐蔽工程验收，触发下一阶段物资发货
        if (request.IsApproved && request.IsHiddenWork)
        {
            await _hubContext.Clients.Group("role_SupplyChain")
                .SendAsync("HiddenWorkApproved", new
                {
                    TaskId = record.TaskId,
                    TaskName = task?.Name,
                    ApprovedAt = record.ApprovedAt
                });
        }

        // 发送审核结果通知
        await _hubContext.Clients.User(record.InspectorId.ToString())
            .SendAsync("InspectionApproved", new
            {
                RecordId = id,
                TaskId = record.TaskId,
                IsApproved = request.IsApproved,
                ApprovedBy = request.ApprovedBy,
                ApprovedAt = record.ApprovedAt
            });

        return NoContent();
    }

    /// <summary>
    /// 获取待审核的巡检记录
    /// </summary>
    [HttpGet("pending-approval")]
    public async Task<ActionResult<IEnumerable<InspectionRecord>>> GetPendingApproval()
    {
        var records = await _unitOfWork.Inspections
            .FindAsync(r => !r.IsApproved);
        return Ok(records);
    }

    /// <summary>
    /// 删除巡检记录
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var record = await _unitOfWork.Inspections.GetByIdAsync(id);
        if (record == null)
            return NotFound();

        // 删除图片文件
        if (!string.IsNullOrEmpty(record.ImageUrl))
        {
            var filePath = Path.Combine(_environment.WebRootPath ?? "wwwroot", 
                record.ImageUrl.TrimStart('/'));
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }

        await _unitOfWork.Inspections.DeleteAsync(record);
        await _unitOfWork.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// 计算两点之间的距离（米）
    /// </summary>
    private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000; // 地球半径（米）
        
        var lat1Rad = lat1 * Math.PI / 180;
        var lat2Rad = lat2 * Math.PI / 180;
        var deltaLat = (lat2 - lat1) * Math.PI / 180;
        var deltaLon = (lon2 - lon1) * Math.PI / 180;

        var a = Math.Sin(deltaLat / 2) * Math.Sin(deltaLat / 2) +
                Math.Cos(lat1Rad) * Math.Cos(lat2Rad) *
                Math.Sin(deltaLon / 2) * Math.Sin(deltaLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return R * c;
    }
}

// DTOs
public class UploadInspectionRequest
{
    public Guid TaskId { get; set; }
    public IFormFile Image { get; set; } = null!;
    public double? GpsLat { get; set; }
    public double? GpsLng { get; set; }
    public Guid InspectorId { get; set; }
    public string? Notes { get; set; }
}

public class ApproveInspectionRequest
{
    public bool IsApproved { get; set; }
    public Guid ApprovedBy { get; set; }
    public bool IsHiddenWork { get; set; } // 是否为隐蔽工程
}
