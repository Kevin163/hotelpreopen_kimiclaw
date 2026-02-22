using HotelPreopenSystem.Core.Entities;
using HotelPreopenSystem.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TaskStatusEnum = HotelPreopenSystem.Core.Enums.TaskStatus;

namespace HotelPreopenSystem.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Project> Projects { get; set; }
    public DbSet<ProjectTask> Tasks { get; set; }
    public DbSet<TaskDependency> TaskDependencies { get; set; }
    public DbSet<ApplicationUser> Users { get; set; }
    public DbSet<InspectionRecord> InspectionRecords { get; set; }
    public DbSet<ProcurementTrigger> ProcurementTriggers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 配置枚举转换
        var projectStatusConverter = new EnumToStringConverter<ProjectStatus>();
        var taskStatusConverter = new EnumToStringConverter<TaskStatusEnum>();
        var dependencyTypeConverter = new EnumToStringConverter<DependencyType>();
        var userRoleConverter = new EnumToStringConverter<UserRole>();

        // Project 配置
        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Address).HasMaxLength(200);
            entity.Property(e => e.Status)
                .HasConversion(projectStatusConverter)
                .HasMaxLength(50);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.TargetOpeningDate);
        });

        // ProjectTask 配置
        modelBuilder.Entity<ProjectTask>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Status)
                .HasConversion(taskStatusConverter)
                .HasMaxLength(50);
            
            entity.HasOne(e => e.Project)
                .WithMany(p => p.Tasks)
                .HasForeignKey(e => e.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.Assignee)
                .WithMany(u => u.AssignedTasks)
                .HasForeignKey(e => e.AssignedTo)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasIndex(e => e.ProjectId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.AssignedTo);
            entity.HasIndex(e => e.IsCriticalPath);
        });

        // TaskDependency 配置
        modelBuilder.Entity<TaskDependency>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DependencyType)
                .HasConversion(dependencyTypeConverter)
                .HasMaxLength(50);
            
            entity.HasOne(e => e.Task)
                .WithMany(t => t.Predecessors)
                .HasForeignKey(e => e.TaskId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.PredecessorTask)
                .WithMany(t => t.Successors)
                .HasForeignKey(e => e.PredecessorTaskId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasIndex(e => e.TaskId);
            entity.HasIndex(e => e.PredecessorTaskId);
        });

        // ApplicationUser 配置
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.Role)
                .HasConversion(userRoleConverter)
                .HasMaxLength(50);
            
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Role);
        });

        // InspectionRecord 配置
        modelBuilder.Entity<InspectionRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ImageUrl).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ThumbnailUrl).HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.WatermarkData).HasMaxLength(1000);
            
            entity.HasOne(e => e.Task)
                .WithMany(t => t.Inspections)
                .HasForeignKey(e => e.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.Inspector)
                .WithMany(u => u.Inspections)
                .HasForeignKey(e => e.InspectorId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasIndex(e => e.TaskId);
            entity.HasIndex(e => e.InspectorId);
            entity.HasIndex(e => e.Timestamp);
        });

        // ProcurementTrigger 配置
        modelBuilder.Entity<ProcurementTrigger>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SkuCode).IsRequired().HasMaxLength(100);
            entity.Property(e => e.SkuName).HasMaxLength(200);
            entity.Property(e => e.QuantityRule).HasMaxLength(500);
            entity.Property(e => e.TriggeredBy).HasMaxLength(100);
            
            entity.HasOne(e => e.Task)
                .WithMany(t => t.ProcurementTriggers)
                .HasForeignKey(e => e.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasIndex(e => e.TaskId);
            entity.HasIndex(e => e.SkuCode);
            entity.HasIndex(e => e.IsTriggered);
        });
    }
}
