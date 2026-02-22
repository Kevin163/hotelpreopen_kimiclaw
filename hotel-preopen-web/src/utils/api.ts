import axios, { type AxiosInstance } from 'axios';
import type { 
  Project, Task, KPIData, MapMarker, 
  PaginationParams, PaginationResult 
} from '@/types';

// 创建 axios 实例 - 使用 HTTP 避免证书问题
const apiClient: AxiosInstance = axios.create({
  baseURL: 'http://localhost:5000/api',
  timeout: 30000,
  headers: {
    'Content-Type': 'application/json'
  }
});

// 请求拦截器
apiClient.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// 响应拦截器
apiClient.interceptors.response.use(
  (response) => {
    // 直接返回响应数据中的 data 字段
    return response.data?.data ?? response.data;
  },
  (error) => {
    if (error.response?.status === 401) {
      // 处理未授权
      localStorage.removeItem('token');
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);

// 项目 API
export const projectApi = {
  getList: async (params?: PaginationParams & { keyword?: string }) => {
    const res = await apiClient.get('/projects', { params });
    // 后端直接返回数组，包装成分页格式
    const list = Array.isArray(res) ? res : (res?.list || res || []);
    return {
      list,
      total: list.length,
      page: params?.page || 1,
      pageSize: params?.pageSize || 10
    } as unknown as PaginationResult<Project>;
  },
  
  getById: async (id: string) => {
    const res = await apiClient.get(`/projects/${id}`);
    return res as unknown as Project;
  },
  
  create: async (data: Omit<Project, 'id' | 'createdAt' | 'updatedAt'>) => {
    const res = await apiClient.post('/projects', data);
    // 处理 CreatedAtAction 返回的格式
    return (res?.value ?? res) as unknown as Project;
  },
  
  update: async (id: string, data: Partial<Project>) => {
    const res = await apiClient.put(`/projects/${id}`, data);
    return res as unknown as Project;
  },
  
  delete: async (id: string) => {
    await apiClient.delete(`/projects/${id}`);
  }
};

// 任务 API
export const taskApi = {
  getList: async (projectId?: string) => {
    const res = await apiClient.get(`/tasks${projectId ? `?projectId=${projectId}` : ''}`);
    return res as unknown as Task[];
  },
  
  getById: async (id: string) => {
    const res = await apiClient.get(`/tasks/${id}`);
    return res as unknown as Task;
  },
  
  create: async (data: Omit<Task, 'id'>) => {
    const res = await apiClient.post('/tasks', data);
    return res as unknown as Task;
  },
  
  update: async (id: string, data: Partial<Task>) => {
    const res = await apiClient.put(`/tasks/${id}`, data);
    return res as unknown as Task;
  },
  
  delete: async (id: string) => {
    await apiClient.delete(`/tasks/${id}`);
  },
  
  complete: async (id: string) => {
    const res = await apiClient.post(`/tasks/${id}/complete`);
    return res as unknown as Task;
  }
};

// 驾驶舱 API
export const dashboardApi = {
  getKPI: async () => {
    const res = await apiClient.get('/dashboard/kpi');
    return res as unknown as KPIData;
  },
  
  getMapMarkers: async () => {
    const res = await apiClient.get('/dashboard/map-markers');
    return res as unknown as MapMarker[];
  },
  
  getTrendData: async (days: number = 30) => {
    const res = await apiClient.get(`/dashboard/trend?days=${days}`);
    return res as unknown as { date: string; count: number }[];
  }
};

export default apiClient;
