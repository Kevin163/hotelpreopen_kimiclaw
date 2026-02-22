// 用户相关类型
export interface UserInfo {
  id: string
  phone: string
  name: string
  role: 'pm' | 'engineer' | 'designer' | 'gm' | 'supplier'
  avatar?: string
  token: string
  projectId?: string
}

// 登录相关类型
export interface LoginParams {
  phone: string
  code: string
}

export interface LoginResult {
  userInfo: UserInfo
  token: string
}

// 位置信息类型
export interface LocationInfo {
  latitude: number
  longitude: number
  accuracy?: number
  address?: string
  timestamp: number
}

// 巡检相关类型
export interface InspectionTask {
  id: string
  title: string
  description: string
  status: 'pending' | 'in_progress' | 'completed'
  projectId: string
  projectName: string
  location?: string
  deadline: string
  createTime: string
  assigneeId: string
  assigneeName: string
}

export interface InspectionRecord {
  id: string
  taskId: string
  projectId: string
  images: InspectionImage[]
  remark?: string
  location: LocationInfo
  operatorId: string
  operatorName: string
  serverTime: string
  createTime: string
  isSynced: boolean
}

export interface InspectionImage {
  id: string
  url: string
  localPath?: string
  watermarkedUrl?: string
  location: LocationInfo
  timestamp: number
}

// 离线存储数据类型
export type OfflineDataType = 'inspection' | 'task' | 'material'

export interface OfflineDataItem {
  id: string
  type: OfflineDataType
  data: unknown
  createTime: number
  retryCount: number
}

// 任务相关类型
export interface ProjectTask {
  id: string
  projectId: string
  projectName: string
  name: string
  description: string
  status: 'not_started' | 'in_progress' | 'completed' | 'overdue'
  priority: 'low' | 'medium' | 'high' | 'urgent'
  plannedStart: string
  plannedEnd: string
  actualEnd?: string
  assigneeId: string
  assigneeName: string
  predecessorIds: string[]
  predecessors?: ProjectTask[]
  isCriticalPath: boolean
  progress: number
  canComplete: boolean
}

// 物资相关类型
export interface MaterialItem {
  id: string
  code: string
  name: string
  specification: string
  quantity: number
  unit: string
  supplier: string
  projectId: string
  projectName: string
  status: 'pending' | 'shipped' | 'received' | 'rejected'
  shipTime?: string
  receiveTime?: string
  receiverId?: string
  receiverName?: string
  qrCode: string
}

// 网络状态类型
export interface NetworkStatus {
  isConnected: boolean
  networkType: 'wifi' | '2g' | '3g' | '4g' | '5g' | 'unknown' | 'none'
}

// 待办任务类型
export interface TodoItem {
  id: string
  type: 'inspection' | 'task' | 'material'
  title: string
  description: string
  deadline: string
  priority: 'low' | 'medium' | 'high' | 'urgent'
  projectName: string
}

// API 响应类型
export interface ApiResponse<T = unknown> {
  code: number
  message: string
  data: T
  success: boolean
}

// 分页类型
export interface PaginationParams {
  page: number
  pageSize: number
}

export interface PaginationResult<T> {
  list: T[]
  total: number
  page: number
  pageSize: number
  totalPages: number
}
