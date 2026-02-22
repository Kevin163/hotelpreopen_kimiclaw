using HotelPreopenSystem.API.Hubs;
using HotelPreopenSystem.Core.Entities;
using HotelPreopenSystem.Core.Enums;
using HotelPreopenSystem.Core.Interfaces;
using HotelPreopenSystem.Infrastructure.Data;
using HotelPreopenSystem.Infrastructure.Repositories;
using HotelPreopenSystem.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using ProjectStatusEnum = HotelPreopenSystem.Core.Enums.ProjectStatus;
using TaskStatusEnum = HotelPreopenSystem.Core.Enums.TaskStatus;

var builder = WebApplication.CreateBuilder(args);

// 添加服务到容器
builder.Services.AddControllers();

// 配置 Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Hotel Pre-opening System API",
        Version = "v1",
        Description = "酒店筹开管理系统 API - 基于 .NET 8 和 Clean Architecture"
    });
});

// 配置 CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// 配置内存数据库 (用于演示，生产环境请使用 PostgreSQL)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseInMemoryDatabase("HotelPreopenDB"));

// 配置 SignalR
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = true;
    options.MaximumReceiveMessageSize = 1024 * 1024; // 1MB
});

// 注册 Repository 和 Unit of Work
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// 注册 Services
builder.Services.AddScoped<ICriticalPathService, CriticalPathService>();

// 配置 JSON 序列化
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.WriteIndented = true;
    });

var app = builder.Build();

// 配置 HTTP 请求管道
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors("AllowAll");
}
else
{
    app.UseCors("Production");
}

// 注意：生产环境建议启用 HTTPS
// app.UseHttpsRedirection();

app.UseAuthorization();

app.UseStaticFiles();

app.MapControllers();

// 配置 SignalR Hub
app.MapHub<NotificationHub>("/hubs/notifications");

// 初始化种子数据
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    SeedData(dbContext);
    app.Logger.LogInformation("Database seeded successfully.");
}

app.Run();

/// <summary>
/// 初始化种子数据
/// </summary>
void SeedData(ApplicationDbContext context)
{
    if (!context.Projects.Any())
    {
        // 添加示例项目
        var project1 = new Project
        {
            Id = Guid.NewGuid(),
            Name = "锦江之星上海浦东店",
            Description = "经济型酒店筹建项目",
            Status = ProjectStatusEnum.Preparing,
            TotalBudget = 5000000,
            TargetOpeningDate = DateTime.Now.AddMonths(6),
            Latitude = 31.2304,
            Longitude = 121.4737,
            Address = "上海市浦东新区",
            CreatedAt = DateTime.UtcNow
        };

        var project2 = new Project
        {
            Id = Guid.NewGuid(),
            Name = "全季酒店北京朝阳店",
            Description = "中端酒店筹建项目",
            Status = ProjectStatusEnum.Preparing,
            TotalBudget = 8000000,
            TargetOpeningDate = DateTime.Now.AddMonths(8),
            Latitude = 39.9042,
            Longitude = 116.4074,
            Address = "北京市朝阳区",
            CreatedAt = DateTime.UtcNow
        };

        var project3 = new Project
        {
            Id = Guid.NewGuid(),
            Name = "希尔顿欢朋广州天河店",
            Description = "高端酒店筹建项目",
            Status = ProjectStatusEnum.Preparing,
            TotalBudget = 15000000,
            TargetOpeningDate = DateTime.Now.AddMonths(4),
            Latitude = 23.1291,
            Longitude = 113.2644,
            Address = "广州市天河区",
            CreatedAt = DateTime.UtcNow
        };

        context.Projects.AddRange(project1, project2, project3);

        // 添加示例任务
        var task1 = new ProjectTask
        {
            Id = Guid.NewGuid(),
            ProjectId = project1.Id,
            Name = "设计图纸确认",
            PlannedStart = DateTime.Now.AddDays(-30),
            PlannedEnd = DateTime.Now.AddDays(-15),
            ActualEnd = DateTime.Now.AddDays(-16),
            Duration = 15,
            Status = TaskStatusEnum.Completed,
            ProgressPercent = 100,
            IsCriticalPath = true,
            AssignedTo = null
        };

        var task2 = new ProjectTask
        {
            Id = Guid.NewGuid(),
            ProjectId = project1.Id,
            Name = "消防审批",
            PlannedStart = DateTime.Now.AddDays(-10),
            PlannedEnd = DateTime.Now.AddDays(5),
            Duration = 15,
            Status = TaskStatusEnum.InProgress,
            ProgressPercent = 60,
            IsCriticalPath = true,
            AssignedTo = null
        };

        var task3 = new ProjectTask
        {
            Id = Guid.NewGuid(),
            ProjectId = project1.Id,
            Name = "装修施工",
            PlannedStart = DateTime.Now.AddDays(5),
            PlannedEnd = DateTime.Now.AddDays(90),
            Duration = 85,
            Status = TaskStatusEnum.Pending,
            ProgressPercent = 0,
            IsCriticalPath = true,
            AssignedTo = null
        };

        context.Tasks.AddRange(task1, task2, task3);

        context.SaveChanges();
    }
}
