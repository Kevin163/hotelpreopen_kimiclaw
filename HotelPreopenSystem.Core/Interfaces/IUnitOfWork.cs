using HotelPreopenSystem.Core.Entities;

namespace HotelPreopenSystem.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IProjectRepository Projects { get; }
    ITaskRepository Tasks { get; }
    IRepository<ApplicationUser> Users { get; }
    IRepository<TaskDependency> TaskDependencies { get; }
    IRepository<InspectionRecord> Inspections { get; }
    IRepository<ProcurementTrigger> ProcurementTriggers { get; }
    
    Task<int> SaveChangesAsync();
}
