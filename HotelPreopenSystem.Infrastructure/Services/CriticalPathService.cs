using HotelPreopenSystem.Core.Entities;
using HotelPreopenSystem.Core.Enums;
using HotelPreopenSystem.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using HotelPreopenSystem.Infrastructure.Data;

namespace HotelPreopenSystem.Infrastructure.Services;

/// <summary>
/// 关键路径服务 - 使用拓扑排序算法计算关键路径
/// </summary>
public class CriticalPathService : ICriticalPathService
{
    private readonly ApplicationDbContext _context;

    public CriticalPathService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// 计算项目的关键路径
    /// </summary>
    public async Task<CriticalPathResult> CalculateCriticalPathAsync(Guid projectId)
    {
        var tasks = await _context.Tasks
            .Where(t => t.ProjectId == projectId)
            .Include(t => t.Predecessors)
                .ThenInclude(d => d.PredecessorTask)
            .Include(t => t.Successors)
            .ToListAsync();

        if (!tasks.Any())
        {
            return new CriticalPathResult 
            { 
                ProjectId = projectId,
                CriticalTaskIds = new List<Guid>(),
                TaskSchedules = new List<TaskSchedule>()
            };
        }

        // 计算任务调度
        var schedules = await CalculateTaskSchedulesAsync(projectId);
        
        // 找出关键路径上的任务（总浮动时间为0的任务）
        var criticalTaskIds = schedules
            .Where(s => s.Value.TotalFloat == 0)
            .Select(s => s.Key)
            .ToList();

        // 更新任务的 IsCriticalPath 标志
        foreach (var task in tasks)
        {
            var wasCritical = task.IsCriticalPath;
            task.IsCriticalPath = criticalTaskIds.Contains(task.Id);
            
            if (task.IsCriticalPath)
            {
                var schedule = schedules[task.Id];
                task.EarliestStart = schedule.EarliestStart;
                task.EarliestFinish = schedule.EarliestFinish;
                task.LatestStart = schedule.LatestStart;
                task.LatestFinish = schedule.LatestFinish;
                task.TotalFloat = schedule.TotalFloat;
                task.FreeFloat = schedule.FreeFloat;
            }
        }

        await _context.SaveChangesAsync();

        // 计算项目总工期
        var projectStart = schedules.Min(s => s.Value.EarliestStart);
        var projectEnd = schedules.Max(s => s.Value.EarliestFinish);
        var projectDuration = projectStart.HasValue && projectEnd.HasValue
            ? (int)(projectEnd.Value - projectStart.Value).TotalDays
            : 0;

        return new CriticalPathResult
        {
            ProjectId = projectId,
            CriticalTaskIds = criticalTaskIds,
            ProjectDuration = projectDuration,
            ProjectStartDate = projectStart,
            ProjectEndDate = projectEnd,
            TaskSchedules = schedules.Select(s => s.Value).ToList()
        };
    }

    /// <summary>
    /// 计算所有任务的最早/最晚开始和结束时间
    /// 使用拓扑排序和关键路径法（CPM）
    /// </summary>
    public async Task<Dictionary<Guid, TaskSchedule>> CalculateTaskSchedulesAsync(Guid projectId)
    {
        var tasks = await _context.Tasks
            .Where(t => t.ProjectId == projectId)
            .Include(t => t.Predecessors)
            .ToListAsync();

        var taskDict = tasks.ToDictionary(t => t.Id, t => t);
        var schedules = new Dictionary<Guid, TaskSchedule>();

        if (!tasks.Any())
            return schedules;

        // 构建邻接表和入度表
        var adjacencyList = new Dictionary<Guid, List<Guid>>();
        var inDegree = new Dictionary<Guid, int>();
        
        foreach (var task in tasks)
        {
            adjacencyList[task.Id] = new List<Guid>();
            inDegree[task.Id] = 0;
        }

        foreach (var task in tasks)
        {
            foreach (var dep in task.Predecessors)
            {
                if (taskDict.ContainsKey(dep.PredecessorTaskId))
                {
                    adjacencyList[dep.PredecessorTaskId].Add(task.Id);
                    inDegree[task.Id]++;
                }
            }
        }

        // 初始化调度
        foreach (var task in tasks)
        {
            schedules[task.Id] = new TaskSchedule
            {
                TaskId = task.Id,
                TaskName = task.Name,
                EarliestStart = null,
                EarliestFinish = null,
                LatestStart = null,
                LatestFinish = null,
                TotalFloat = 0,
                FreeFloat = 0,
                IsOnCriticalPath = false
            };
        }

        // 找到起始任务（入度为0的任务）
        var startTasks = tasks.Where(t => inDegree[t.Id] == 0).ToList();
        var projectStartDate = tasks.Min(t => t.PlannedStart);

        // 正向遍历：计算最早开始/结束时间
        var queue = new Queue<Guid>();
        foreach (var startTask in startTasks)
        {
            var schedule = schedules[startTask.Id];
            schedule.EarliestStart = startTask.PlannedStart;
            schedule.EarliestFinish = startTask.PlannedStart.AddDays(startTask.Duration);
            queue.Enqueue(startTask.Id);
        }

        while (queue.Count > 0)
        {
            var currentId = queue.Dequeue();
            var currentTask = taskDict[currentId];
            var currentSchedule = schedules[currentId];

            foreach (var successorId in adjacencyList[currentId])
            {
                var successorTask = taskDict[successorId];
                var successorSchedule = schedules[successorId];

                // 计算最早开始时间（考虑滞后天数）
                var dependency = successorTask.Predecessors
                    .FirstOrDefault(d => d.PredecessorTaskId == currentId);
                var lagDays = dependency?.LagDays ?? 0;

                var earliestStart = currentSchedule.EarliestFinish?.AddDays(lagDays);
                
                if (successorSchedule.EarliestStart == null || earliestStart > successorSchedule.EarliestStart)
                {
                    successorSchedule.EarliestStart = earliestStart;
                    successorSchedule.EarliestFinish = earliestStart?.AddDays(successorTask.Duration);
                }

                inDegree[successorId]--;
                if (inDegree[successorId] == 0)
                {
                    queue.Enqueue(successorId);
                }
            }
        }

        // 找到结束任务（没有后继的任务）
        var endTasks = tasks.Where(t => !adjacencyList[t.Id].Any()).ToList();
        var projectEndDate = schedules.Values.Max(s => s.EarliestFinish);

        // 反向遍历：计算最晚开始/结束时间
        // 重置入度表用于反向遍历
        var reverseInDegree = new Dictionary<Guid, int>();
        foreach (var task in tasks)
        {
            reverseInDegree[task.Id] = adjacencyList[task.Id].Count;
        }

        // 初始化结束任务的最晚时间
        foreach (var endTask in endTasks)
        {
            var schedule = schedules[endTask.Id];
            schedule.LatestFinish = projectEndDate;
            schedule.LatestStart = projectEndDate?.AddDays(-endTask.Duration);
        }

        // 反向BFS队列
        var reverseQueue = new Queue<Guid>(endTasks.Select(t => t.Id));

        while (reverseQueue.Count > 0)
        {
            var currentId = reverseQueue.Dequeue();
            var currentTask = taskDict[currentId];
            var currentSchedule = schedules[currentId];

            // 遍历前驱任务
            foreach (var predDep in currentTask.Predecessors)
            {
                if (!taskDict.ContainsKey(predDep.PredecessorTaskId))
                    continue;

                var predecessorId = predDep.PredecessorTaskId;
                var predecessorTask = taskDict[predecessorId];
                var predecessorSchedule = schedules[predecessorId];

                // 计算最晚结束时间
                var latestFinish = currentSchedule.LatestStart?.AddDays(-predDep.LagDays);
                
                if (predecessorSchedule.LatestFinish == null || latestFinish < predecessorSchedule.LatestFinish)
                {
                    predecessorSchedule.LatestFinish = latestFinish;
                    predecessorSchedule.LatestStart = latestFinish?.AddDays(-predecessorTask.Duration);
                }

                reverseInDegree[predecessorId]--;
                if (reverseInDegree[predecessorId] == 0)
                {
                    reverseQueue.Enqueue(predecessorId);
                }
            }
        }

        // 计算浮动时间
        foreach (var task in tasks)
        {
            var schedule = schedules[task.Id];
            
            if (schedule.EarliestStart.HasValue && schedule.LatestStart.HasValue)
            {
                schedule.TotalFloat = (int)(schedule.LatestStart.Value - schedule.EarliestStart.Value).TotalDays;
            }

            // 计算自由浮动时间
            var successorIds = adjacencyList[task.Id];
            if (successorIds.Any())
            {
                var minSuccessorEs = successorIds
                    .Select(id => schedules[id].EarliestStart)
                    .Where(es => es.HasValue)
                    .Min();
                
                if (minSuccessorEs.HasValue && schedule.EarliestFinish.HasValue)
                {
                    schedule.FreeFloat = (int)(minSuccessorEs.Value - schedule.EarliestFinish.Value).TotalDays;
                    if (schedule.FreeFloat < 0) schedule.FreeFloat = 0;
                }
            }
            else
            {
                // 结束任务的自由浮动时间等于总浮动时间
                schedule.FreeFloat = schedule.TotalFloat;
            }

            // 标记关键路径
            schedule.IsOnCriticalPath = schedule.TotalFloat == 0;
        }

        return schedules;
    }

    /// <summary>
    /// 重新计算整个项目的关键路径
    /// </summary>
    public async Task RecalculateProjectAsync(Guid projectId)
    {
        await CalculateCriticalPathAsync(projectId);
    }
}
