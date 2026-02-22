import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import { projectApi } from '@/utils/api';
import type { Project, ProjectStatus } from '@/types';

export const useProjectStore = defineStore('project', () => {
  // State
  const projects = ref<Project[]>([]);
  const currentProject = ref<Project | null>(null);
  const loading = ref(false);
  const total = ref(0);

  // Getters
  const projectList = computed(() => projects.value);
  const projectCount = computed(() => projects.value.length);
  
  const projectsByStatus = computed(() => {
    const result: Record<ProjectStatus, number> = {
      green: 0,
      yellow: 0,
      red: 0
    };
    projects.value.forEach(p => {
      result[p.status]++;
    });
    return result;
  });

  const greenProjects = computed(() => projects.value.filter(p => p.status === 'green'));
  const yellowProjects = computed(() => projects.value.filter(p => p.status === 'yellow'));
  const redProjects = computed(() => projects.value.filter(p => p.status === 'red'));

  // Actions
  const fetchProjects = async (params?: { page?: number; pageSize?: number; keyword?: string }) => {
    loading.value = true;
    try {
      const res = await projectApi.getList(params as any);
      // 处理后端返回的数组格式
      if (Array.isArray(res)) {
        projects.value = res;
        total.value = res.length;
      } else {
        projects.value = res.list || [];
        total.value = res.total || 0;
      }
    } finally {
      loading.value = false;
    }
  };

  const fetchProjectById = async (id: string) => {
    loading.value = true;
    try {
      const res = await projectApi.getById(id);
      currentProject.value = res;
      return res;
    } finally {
      loading.value = false;
    }
  };

  const createProject = async (data: Omit<Project, 'id' | 'createdAt' | 'updatedAt'>) => {
    const res = await projectApi.create(data);
    if (!projects.value) {
      projects.value = [];
    }
    projects.value.push(res);
    total.value++;
    return res;
  };

  const updateProject = async (id: string, data: Partial<Project>) => {
    const res = await projectApi.update(id, data);
    const index = projects.value.findIndex(p => p.id === id);
    if (index !== -1) {
      projects.value[index] = { ...projects.value[index], ...res };
    }
    if (currentProject.value?.id === id) {
      currentProject.value = { ...currentProject.value, ...res };
    }
    return res;
  };

  const deleteProject = async (id: string) => {
    await projectApi.delete(id);
    projects.value = projects.value.filter(p => p.id !== id);
    total.value--;
    if (currentProject.value?.id === id) {
      currentProject.value = null;
    }
  };

  const setCurrentProject = (project: Project | null) => {
    currentProject.value = project;
  };

  return {
    projects,
    currentProject,
    loading,
    total,
    projectList,
    projectCount,
    projectsByStatus,
    greenProjects,
    yellowProjects,
    redProjects,
    fetchProjects,
    fetchProjectById,
    createProject,
    updateProject,
    deleteProject,
    setCurrentProject
  };
});
