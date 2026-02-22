import { ref, computed } from 'vue';
import { useTaskStore } from '@/stores';
import type { Task } from '@/types';

// Gantt 任务项
export interface GanttItem {
  id: string;
  text: string;
  start_date: string;
  duration: number;
  progress: number;
  parent?: string;
  type?: 'task' | 'project' | 'milestone';
  responsible?: string;
  open?: boolean;
  color?: string;
  textColor?: string;
}

// Gantt 连接
export interface GanttLink {
  id: string;
  source: string;
  target: string;
  type: '0' | '1' | '2' | '3'; // 0=finish-to-start, 1=start-to-start, 2=finish-to-finish, 3=start-to-finish
}

export function useGantt() {
  const taskStore = useTaskStore();
  
  const ganttTasks = ref<GanttItem[]>([]);
  const ganttLinks = ref<GanttLink[]>([]);
  const selectedTaskId = ref<string | null>(null);

  // 转换任务为 Gantt 格式
  const convertTasksToGantt = (tasks: Task[]): { data: GanttItem[]; links: GanttLink[] } => {
    const data: GanttItem[] = tasks.map(task => {
      const isCritical = task.isCriticalPath;
      const isOverdue = task.status === 'overdue' || 
        (task.status !== 'completed' && new Date(task.endDate) < new Date());
      
      let color = '#409EFF';
      let textColor = '#FFFFFF';
      
      if (isCritical) {
        color = '#F56C6C'; // 关键路径红色
      } else if (isOverdue) {
        color = '#E6A23C'; // 逾期黄色
      } else if (task.status === 'completed') {
        color = '#67C23A'; // 已完成绿色
      }

      return {
        id: task.id,
        text: task.name,
        start_date: task.startDate.replace(/-/g, '.'),
        duration: task.duration,
        progress: task.progress / 100,
        parent: task.parentId || undefined,
        type: task.isMilestone ? 'milestone' : (task.parentId ? 'task' : 'project'),
        responsible: task.responsible,
        open: true,
        color,
        textColor
      };
    });

    // 转换依赖关系
    const links: GanttLink[] = [];
    let linkId = 1;
    tasks.forEach(task => {
      task.dependencies.forEach(depId => {
        links.push({
          id: String(linkId++),
          source: depId,
          target: task.id,
          type: '0' // finish-to-start
        });
      });
    });

    return { data, links };
  };

  // 加载任务
  const loadTasks = async (projectId: string) => {
    await taskStore.fetchTasks(projectId);
    const { data, links } = convertTasksToGantt(taskStore.tasks);
    ganttTasks.value = data;
    ganttLinks.value = links;
  };

  // 获取关键路径任务
  const criticalPathTasks = computed(() => 
    ganttTasks.value.filter(t => t.color === '#F56C6C')
  );

  // 选择任务
  const selectTask = (taskId: string) => {
    selectedTaskId.value = taskId;
  };

  // 获取选中任务
  const selectedTask = computed(() => {
    if (!selectedTaskId.value) return null;
    return taskStore.getTaskById(selectedTaskId.value);
  });

  // 更新任务进度
  const updateTaskProgress = async (taskId: string, progress: number) => {
    await taskStore.updateTask(taskId, { progress: Math.round(progress * 100) });
    // 刷新甘特图数据
    const task = ganttTasks.value.find(t => t.id === taskId);
    if (task) {
      task.progress = progress;
    }
  };

  // 更新任务日期
  const updateTaskDate = async (taskId: string, startDate: string, duration: number) => {
    const endDate = new Date(startDate);
    endDate.setDate(endDate.getDate() + duration);
    
    await taskStore.updateTask(taskId, {
      startDate: startDate.replace(/\./g, '-'),
      endDate: endDate.toISOString().split('T')[0],
      duration
    });
  };

  // 计算项目总工期
  const totalDuration = computed(() => {
    if (ganttTasks.value.length === 0) return 0;
    
    const dates = ganttTasks.value.map(t => ({
      start: new Date(t.start_date.replace(/\./g, '-')),
      end: new Date(t.start_date.replace(/\./g, '-'))
    }));
    
    dates.forEach((d, i) => {
      d.end.setDate(d.end.getDate() + ganttTasks.value[i].duration);
    });
    
    const minDate = new Date(Math.min(...dates.map(d => d.start.getTime())));
    const maxDate = new Date(Math.max(...dates.map(d => d.end.getTime())));
    
    return Math.ceil((maxDate.getTime() - minDate.getTime()) / (1000 * 60 * 60 * 24));
  });

  // 计算完成百分比
  const completionPercent = computed(() => {
    if (ganttTasks.value.length === 0) return 0;
    const totalProgress = ganttTasks.value.reduce((sum, t) => sum + t.progress, 0);
    return Math.round((totalProgress / ganttTasks.value.length) * 100);
  });

  // 添加依赖
  const addLink = async (sourceId: string, targetId: string) => {
    const targetTask = taskStore.getTaskById(targetId);
    if (targetTask) {
      const dependencies = [...targetTask.dependencies, sourceId];
      await taskStore.updateTask(targetId, { dependencies });
      
      // 更新本地链接
      const newLink: GanttLink = {
        id: String(Date.now()),
        source: sourceId,
        target: targetId,
        type: '0'
      };
      ganttLinks.value.push(newLink);
    }
  };

  // 删除依赖
  const deleteLink = async (linkId: string) => {
    const link = ganttLinks.value.find(l => l.id === linkId);
    if (link) {
      const targetTask = taskStore.getTaskById(link.target);
      if (targetTask) {
        const dependencies = targetTask.dependencies.filter(d => d !== link.source);
        await taskStore.updateTask(link.target, { dependencies });
        ganttLinks.value = ganttLinks.value.filter(l => l.id !== linkId);
      }
    }
  };

  return {
    // Refs
    ganttTasks,
    ganttLinks,
    selectedTaskId,
    
    // Computed
    criticalPathTasks,
    selectedTask,
    totalDuration,
    completionPercent,
    
    // Methods
    loadTasks,
    selectTask,
    updateTaskProgress,
    updateTaskDate,
    addLink,
    deleteLink,
    convertTasksToGantt
  };
}
