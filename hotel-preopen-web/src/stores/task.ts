import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import { taskApi } from '@/utils/api';
import type { Task, TaskStatus } from '@/types';

export const useTaskStore = defineStore('task', () => {
  // State
  const tasks = ref<Task[]>([]);
  const currentTask = ref<Task | null>(null);
  const loading = ref(false);

  // Getters
  const taskList = computed(() => tasks.value);
  
  const tasksByProject = computed(() => {
    const result: Record<string, Task[]> = {};
    tasks.value.forEach(task => {
      if (!result[task.projectId]) {
        result[task.projectId] = [];
      }
      result[task.projectId].push(task);
    });
    return result;
  });

  const overdueTasks = computed(() => 
    tasks.value.filter(t => t.status === 'overdue' || 
      (t.status !== 'completed' && new Date(t.endDate) < new Date()))
  );

  const criticalPathTasks = computed(() => 
    tasks.value.filter(t => t.isCriticalPath)
  );

  const tasksByStatus = computed(() => {
    const result: Record<TaskStatus, number> = {
      pending: 0,
      in_progress: 0,
      completed: 0,
      overdue: 0
    };
    tasks.value.forEach(t => {
      result[t.status]++;
    });
    return result;
  });

  // Actions
  const fetchTasks = async (projectId?: string) => {
    loading.value = true;
    try {
      const res = await taskApi.getList(projectId);
      tasks.value = res;
    } finally {
      loading.value = false;
    }
  };

  const fetchTaskById = async (id: string) => {
    loading.value = true;
    try {
      const res = await taskApi.getById(id);
      currentTask.value = res;
      return res;
    } finally {
      loading.value = false;
    }
  };

  const createTask = async (data: Omit<Task, 'id'>) => {
    const res = await taskApi.create(data);
    tasks.value.push(res);
    return res;
  };

  const updateTask = async (id: string, data: Partial<Task>) => {
    const res = await taskApi.update(id, data);
    const index = tasks.value.findIndex(t => t.id === id);
    if (index !== -1) {
      tasks.value[index] = { ...tasks.value[index], ...res };
    }
    if (currentTask.value?.id === id) {
      currentTask.value = { ...currentTask.value, ...res };
    }
    return res;
  };

  const deleteTask = async (id: string) => {
    await taskApi.delete(id);
    tasks.value = tasks.value.filter(t => t.id !== id);
    if (currentTask.value?.id === id) {
      currentTask.value = null;
    }
  };

  const completeTask = async (id: string) => {
    const res = await taskApi.complete(id);
    const index = tasks.value.findIndex(t => t.id === id);
    if (index !== -1) {
      tasks.value[index] = { ...tasks.value[index], ...res };
    }
    if (currentTask.value?.id === id) {
      currentTask.value = { ...currentTask.value, ...res };
    }
    return res;
  };

  const setCurrentTask = (task: Task | null) => {
    currentTask.value = task;
  };

  const getTaskById = (id: string) => {
    return tasks.value.find(t => t.id === id);
  };

  const getTasksByProjectId = (projectId: string) => {
    return tasks.value.filter(t => t.projectId === projectId);
  };

  return {
    tasks,
    currentTask,
    loading,
    taskList,
    tasksByProject,
    overdueTasks,
    criticalPathTasks,
    tasksByStatus,
    fetchTasks,
    fetchTaskById,
    createTask,
    updateTask,
    deleteTask,
    completeTask,
    setCurrentTask,
    getTaskById,
    getTasksByProjectId
  };
});
