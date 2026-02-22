// 存储键名常量
export const STORAGE_KEYS = {
  TOKEN: 'hotel_preopen_token',
  USER_INFO: 'hotel_preopen_user_info',
  OFFLINE_DATA: 'hotel_preopen_offline_data',
  LOCATION_CACHE: 'hotel_preopen_location_cache',
  INSPECTION_DRAFT: 'hotel_preopen_inspection_draft'
} as const

// 缓存时间（毫秒）
export const CACHE_TIME = {
  TOKEN: 7 * 24 * 60 * 60 * 1000, // 7天
  USER_INFO: 7 * 24 * 60 * 60 * 1000,
  LOCATION: 5 * 60 * 1000 // 5分钟
} as const

// 分页默认值
export const PAGINATION = {
  DEFAULT_PAGE: 1,
  DEFAULT_PAGE_SIZE: 10,
  MAX_PAGE_SIZE: 100
} as const

// 状态颜色映射
export const STATUS_COLORS = {
  // 任务状态
  task: {
    not_started: '#999999',
    in_progress: '#2979ff',
    completed: '#07c160',
    overdue: '#ff4d4f'
  },
  // 巡检状态
  inspection: {
    pending: '#faad14',
    in_progress: '#2979ff',
    completed: '#07c160'
  },
  // 物资状态
  material: {
    pending: '#999999',
    shipped: '#2979ff',
    received: '#07c160',
    rejected: '#ff4d4f'
  },
  // 优先级
  priority: {
    low: '#52c41a',
    medium: '#faad14',
    high: '#fa8c16',
    urgent: '#ff4d4f'
  }
} as const

// 状态文本映射
export const STATUS_TEXT = {
  task: {
    not_started: '未开始',
    in_progress: '进行中',
    completed: '已完成',
    overdue: '已逾期'
  },
  inspection: {
    pending: '待巡检',
    in_progress: '巡检中',
    completed: '已完成'
  },
  material: {
    pending: '待发货',
    shipped: '运输中',
    received: '已签收',
    rejected: '已拒收'
  },
  priority: {
    low: '低',
    medium: '中',
    high: '高',
    urgent: '紧急'
  }
} as const

// 图片配置
export const IMAGE_CONFIG = {
  MAX_SIZE: 10 * 1024 * 1024, // 10MB
  COMPRESS_QUALITY: 80,
  MAX_WIDTH: 1920,
  MAX_HEIGHT: 1080,
  WATERMARK_FONT_SIZE: 24,
  WATERMARK_COLOR: '#FFFFFF'
} as const

// 离线配置
export const OFFLINE_CONFIG = {
  MAX_RETRY_COUNT: 3,
  SYNC_INTERVAL: 30 * 1000, // 30秒
  MAX_OFFLINE_ITEMS: 100
} as const
