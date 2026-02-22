using HotelPreopenSystem.Core.Entities;
using HotelPreopenSystem.Core.Interfaces;
using HotelPreopenSystem.Infrastructure.Data;

namespace HotelPreopenSystem.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    
    public IProjectRepository Projects { get; }
    public ITaskRepository Tasks { get; }
    public IRepository<ApplicationUser> Users { get; }
    public IRepository<TaskDependency> TaskDependencies { get; }
    public IRepository<InspectionRecord> Inspections { get; }
    public IRepository<ProcurementTrigger> ProcurementTriggers { get; }

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
        Projects = new ProjectRepository(context);
        Tasks = new TaskRepository(context);
        Users = new Repository<ApplicationUser>(context);
        TaskDependencies = new Repository<TaskDependency>(context);
        Inspections = new Repository<InspectionRecord>(context);
        ProcurementTriggers = new Repository<ProcurementTrigger>(context);
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
