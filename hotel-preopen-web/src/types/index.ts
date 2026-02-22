// 项目状态
export type ProjectStatus = 'green' | 'yellow' | 'red';

// 项目类型
export type ProjectType = 'new' | 'renovation' | 'takeover';

// 项目 - 与后端数据结构匹配
export interface Project {
  id: string;
  name: string;
  description?: string;
  brand?: string;  // 从前端 name 解析
  city?: string;   // 从前端 address 解析
  province?: string;
  address?: string;
  latitude?: number;
  longitude?: number;
  type?: ProjectType;
  roomCount?: number;
  area?: number;
  startDate?: string;
  plannedOpeningDate?: string;
  targetOpeningDate?: string;  // 后端字段
  status: ProjectStatus | number;  // 后端返回数字枚举
  progress?: number;
  progressPercent?: number;  // 后端字段
  singleRoomCost?: number;
  plannedSingleRoomCost?: number;
  totalBudget?: number;  // 后端字段
  totalTasks?: number;   // 后端字段
  completedTasks?: number;  // 后端字段
  overdueTasks?: number;    // 后端字段
  createdAt?: string;
  updatedAt?: string;
}

// 任务状态
export type TaskStatus = 'pending' | 'in_progress' | 'completed' | 'overdue';

// 任务
export interface Task {
  id: string;
  projectId: string;
  name: string;
  category: string;
  startDate: string;
  endDate: string;
  duration: number; // 天数
  progress: number; // 0-100
  status: TaskStatus;
  parentId?: string;
  dependencies: string[];
  isCriticalPath: boolean;
  responsible: string;
  description?: string;
  isMilestone: boolean;
  actualStartDate?: string;
  actualEndDate?: string;
}

// KPI 数据
export interface KPIData {
  avgPreparationCycle: number; // 平均筹建周期（天）
  singleRoomCostDeviation: number; // 单房造价偏差率（%）
  licenseProcessTime: number; // 证照办理耗时（天）
  overdueTaskCount: number; // 逾期任务数
}

// 地图标记
export interface MapMarker {
  id: string;
  name: string;
  longitude: number;
  latitude: number;
  status: ProjectStatus;
  value: [number, number, number]; // [经度, 纬度, 大小]
}

// 用户
export interface User {
  id: string;
  username: string;
  name: string;
  role: string;
  avatar?: string;
}

// API 响应
export interface ApiResponse<T> {
  code: number;
  message: string;
  data: T;
}

// 分页参数
export interface PaginationParams {
  page: number;
  pageSize: number;
}

// 分页结果
export interface PaginationResult<T> {
  list: T[];
  total: number;
  page: number;
  pageSize: number;
}
