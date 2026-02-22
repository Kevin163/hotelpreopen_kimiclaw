<template>
  <view class="task-page">
    <!-- 搜索栏 -->
    <view class="search-bar">
      <view class="search-input-wrapper">
        <text class="iconfont search-icon">&#xe608;</text>
        <input
          v-model="searchKeyword"
          type="text"
          placeholder="搜索任务名称"
          class="search-input"
          confirm-type="search"
          @confirm="handleSearch"
        />
        <text v-if="searchKeyword" class="clear-icon" @click="clearSearch">&#xe607;</text>
      </view>
    </view>
    
    <!-- 筛选标签 -->
    <view class="filter-section">
      <scroll-view class="filter-scroll" scroll-x>
        <view class="filter-list">
          <view 
            v-for="filter in statusFilters" 
            :key="filter.value"
            class="filter-tag"
            :class="{ active: currentFilter === filter.value }"
            @click="currentFilter = filter.value"
          >
            {{ filter.label }}
          </view>
        </view>
      </scroll-view>
    </view>
    
    <!-- 任务列表 -->
    <scroll-view 
      class="task-list" 
      scroll-y
      refresher-enabled
      :refresher-triggered="isRefreshing"
      @refresherrefresh="onRefresh"
      @scrolltolower="onLoadMore"
    >
      <view 
        v-for="task in filteredTasks" 
        :key="task.id"
        class="task-card"
        :class="{ 'critical-path': task.isCriticalPath }"
        @click="handleTaskClick(task)"
      >
        <!-- 关键路径标记 -->
        <view v-if="task.isCriticalPath" class="critical-badge">关键路径</view>
        
        <view class="task-header">
          <view class="task-title-row">
            <text class="task-title">{{ task.name }}</text>
            <text class="task-priority" :class="task.priority">
              {{ priorityText[task.priority] }}
            </text>
          </view>
          <view class="project-tag">{{ task.projectName }}</view>
        </view>
        
        <view class="task-body">
          <text class="task-desc">{{ task.description }}</text>
          
          <!-- 前置任务提示 -->
          <view v-if="task.predecessors && task.predecessors.length > 0" class="predecessor-info">
            <text class="predecessor-title">前置任务:</text>
            <view class="predecessor-list">
              <text 
                v-for="pred in task.predecessors" 
                :key="pred.id"
                class="predecessor-item"
                :class="pred.status"
              >
                {{ pred.name }} ({{ statusText[pred.status] }})
              </text>
            </view>
          </view>
        </view>
        
        <view class="task-footer">
          <view class="time-info">
            <view class="time-item">
              <text class="label">计划开始:</text>
              <text class="value">{{ formatDate(task.plannedStart) }}</text>
            </view>
            <view class="time-item">
              <text class="label">计划结束:</text>
              <text class="value" :class="{ 'overdue': isOverdue(task) }">
                {{ formatDate(task.plannedEnd) }}
              </text>
            </view>
          </view>
          
          <view class="task-status" :class="task.status">
            {{ statusText[task.status] }}
          </view>
        </view>
        
        <!-- 进度条 -->
        <view class="progress-bar">
          <view class="progress-track">
            <view class="progress-fill" :style="{ width: `${task.progress}%` }" />
          </view>
          <text class="progress-text">{{ task.progress }}%</text>
        </view>
      </view>
      
      <view v-if="filteredTasks.length === 0" class="empty-state">
        <image src="/static/empty.png" mode="aspectFit" />
        <text>{{ searchKeyword ? '未找到匹配的任务' : '暂无任务' }}</text>
      </view>
      
      <uni-load-more v-if="filteredTasks.length > 0" :status="loadMoreStatus" />
    </scroll-view>
  </view>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { get } from '@/utils/request'
import type { ProjectTask, PaginationResult } from '@/types'

const tasks = ref<ProjectTask[]>([])
const searchKeyword = ref('')
const currentFilter = ref('all')
const isRefreshing = ref(false)
const loadMoreStatus = ref('more')
const page = ref(1)
const pageSize = 10

const statusFilters = [
  { label: '全部', value: 'all' },
  { label: '未开始', value: 'not_started' },
  { label: '进行中', value: 'in_progress' },
  { label: '已完成', value: 'completed' },
  { label: '已逾期', value: 'overdue' }
]

const statusText: Record<string, string> = {
  not_started: '未开始',
  in_progress: '进行中',
  completed: '已完成',
  overdue: '已逾期'
}

const priorityText: Record<string, string> = {
  low: '低',
  medium: '中',
  high: '高',
  urgent: '紧急'
}

const filteredTasks = computed(() => {
  let result = tasks.value
  
  // 状态筛选
  if (currentFilter.value !== 'all') {
    result = result.filter(task => task.status === currentFilter.value)
  }
  
  // 关键词搜索
  if (searchKeyword.value) {
    const keyword = searchKeyword.value.toLowerCase()
    result = result.filter(task => 
      task.name.toLowerCase().includes(keyword) ||
      task.description.toLowerCase().includes(keyword) ||
      task.projectName.toLowerCase().includes(keyword)
    )
  }
  
  return result
})

// 加载任务列表
const loadTasks = async (isRefresh = false) => {
  try {
    if (isRefresh) {
      page.value = 1
    }
    
    const result = await get<PaginationResult<ProjectTask>>('/api/tasks', {
      page: page.value,
      pageSize,
      keyword: searchKeyword.value || undefined,
      status: currentFilter.value === 'all' ? undefined : currentFilter.value
    })
    
    if (isRefresh) {
      tasks.value = result.list
    } else {
      tasks.value.push(...result.list)
    }
    
    loadMoreStatus.value = result.list.length < pageSize ? 'noMore' : 'more'
  } catch (error) {
    console.error('Load tasks failed:', error)
    
    // 模拟数据
    tasks.value = [
      {
        id: '1',
        projectId: 'p1',
        projectName: '上海虹桥项目',
        name: '隐蔽工程验收',
        description: '客房区水电隐蔽工程验收，包括水管打压测试、电路绝缘测试',
        status: 'in_progress',
        priority: 'high',
        plannedStart: '2025-02-20',
        plannedEnd: '2025-02-25',
        assigneeId: 'u1',
        assigneeName: '张工',
        predecessorIds: [],
        predecessors: [],
        isCriticalPath: true,
        progress: 60,
        canComplete: true
      },
      {
        id: '2',
        projectId: 'p1',
        projectName: '上海虹桥项目',
        name: '消防验收申请',
        description: '向消防部门提交验收申请，准备相关图纸和资料',
        status: 'not_started',
        priority: 'urgent',
        plannedStart: '2025-02-26',
        plannedEnd: '2025-03-05',
        assigneeId: 'u2',
        assigneeName: '李经理',
        predecessorIds: ['1'],
        predecessors: [
          { id: '1', name: '隐蔽工程验收', status: 'in_progress', description: '', plannedStart: '', plannedEnd: '', projectId: '', projectName: '', priority: 'high', assigneeId: '', assigneeName: '', predecessorIds: [], isCriticalPath: true, progress: 60, canComplete: false, status: 'in_progress' } as ProjectTask
        ],
        isCriticalPath: true,
        progress: 0,
        canComplete: false
      },
      {
        id: '3',
        projectId: 'p2',
        projectName: '杭州西湖项目',
        name: '瓷砖铺贴',
        description: '公共区域及客房瓷砖铺贴施工',
        status: 'completed',
        priority: 'medium',
        plannedStart: '2025-02-15',
        plannedEnd: '2025-02-20',
        actualEnd: '2025-02-19',
        assigneeId: 'u3',
        assigneeName: '王师傅',
        predecessorIds: [],
        predecessors: [],
        isCriticalPath: false,
        progress: 100,
        canComplete: true
      }
    ]
  }
}

// 下拉刷新
const onRefresh = async () => {
  isRefreshing.value = true
  await loadTasks(true)
  isRefreshing.value = false
}

// 加载更多
const onLoadMore = async () => {
  if (loadMoreStatus.value === 'noMore') return
  
  page.value++
  loadMoreStatus.value = 'loading'
  await loadTasks()
}

// 搜索
const handleSearch = () => {
  loadTasks(true)
}

// 清除搜索
const clearSearch = () => {
  searchKeyword.value = ''
  loadTasks(true)
}

// 格式化日期
const formatDate = (dateStr: string) => {
  const date = new Date(dateStr)
  return `${date.getMonth() + 1}/${date.getDate()}`
}

// 判断是否逾期
const isOverdue = (task: ProjectTask) => {
  if (task.status === 'completed') return false
  return new Date(task.plannedEnd) < new Date()
}

// 处理任务点击
const handleTaskClick = (task: ProjectTask) => {
  uni.navigateTo({
    url: `/pages/task/detail?id=${task.id}`
  })
}

onMounted(() => {
  loadTasks()
})
</script>

<style lang="scss" scoped>
.task-page {
  min-height: 100vh;
  background: #f5f5f5;
}

.search-bar {
  background: #fff;
  padding: 20rpx 40rpx;
  border-bottom: 1rpx solid #f0f0f0;
  
  .search-input-wrapper {
    display: flex;
    align-items: center;
    background: #f5f5f5;
    border-radius: 40rpx;
    padding: 16rpx 30rpx;
    
    .search-icon {
      font-size: 32rpx;
      color: #999;
      margin-right: 16rpx;
    }
    
    .search-input {
      flex: 1;
      font-size: 28rpx;
      color: #333;
    }
    
    .clear-icon {
      font-size: 32rpx;
      color: #999;
      padding: 8rpx;
    }
  }
}

.filter-section {
  background: #fff;
  padding: 20rpx 0;
  border-bottom: 1rpx solid #f0f0f0;
  
  .filter-scroll {
    white-space: nowrap;
  }
  
  .filter-list {
    display: inline-flex;
    padding: 0 30rpx;
  }
  
  .filter-tag {
    display: inline-block;
    padding: 12rpx 32rpx;
    margin-right: 16rpx;
    background: #f5f5f5;
    border-radius: 32rpx;
    font-size: 26rpx;
    color: #666;
    
    &.active {
      background: #2979ff;
      color: #fff;
    }
  }
}

.task-list {
  height: calc(100vh - 200rpx);
  padding: 20rpx;
  box-sizing: border-box;
}

.task-card {
  background: #fff;
  border-radius: 20rpx;
  padding: 30rpx;
  margin-bottom: 20rpx;
  box-shadow: 0 2rpx 12rpx rgba(0, 0, 0, 0.06);
  position: relative;
  
  &.critical-path {
    border-left: 6rpx solid #ff4d4f;
  }
  
  .critical-badge {
    position: absolute;
    top: 0;
    right: 0;
    background: #ff4d4f;
    color: #fff;
    font-size: 22rpx;
    padding: 8rpx 20rpx;
    border-radius: 0 20rpx 0 20rpx;
  }
}

.task-header {
  margin-bottom: 20rpx;
  
  .task-title-row {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 12rpx;
    
    .task-title {
      font-size: 32rpx;
      font-weight: 500;
      color: #333;
    }
    
    .task-priority {
      font-size: 22rpx;
      padding: 6rpx 16rpx;
      border-radius: 8rpx;
      
      &.low {
        background: #e6f7ed;
        color: #07c160;
      }
      
      &.medium {
        background: #fff7e6;
        color: #faad14;
      }
      
      &.high {
        background: #fff1e6;
        color: #fa8c16;
      }
      
      &.urgent {
        background: #fff1f0;
        color: #ff4d4f;
      }
    }
  }
  
  .project-tag {
    display: inline-block;
    font-size: 24rpx;
    color: #2979ff;
    background: #e6f7ff;
    padding: 8rpx 20rpx;
    border-radius: 8rpx;
  }
}

.task-body {
  margin-bottom: 24rpx;
  
  .task-desc {
    font-size: 28rpx;
    color: #666;
    line-height: 1.6;
    margin-bottom: 16rpx;
    display: block;
  }
  
  .predecessor-info {
    background: #f5f5f5;
    padding: 20rpx;
    border-radius: 12rpx;
    
    .predecessor-title {
      font-size: 24rpx;
      color: #999;
      margin-bottom: 12rpx;
      display: block;
    }
    
    .predecessor-list {
      display: flex;
      flex-wrap: wrap;
    }
    
    .predecessor-item {
      font-size: 24rpx;
      padding: 8rpx 16rpx;
      border-radius: 8rpx;
      margin-right: 12rpx;
      margin-bottom: 12rpx;
      
      &.completed {
        background: #e6f7ed;
        color: #07c160;
      }
      
      &.not_started,
      &.in_progress {
        background: #fff7e6;
        color: #faad14;
      }
    }
  }
}

.task-footer {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 20rpx;
  
  .time-info {
    .time-item {
      font-size: 24rpx;
      color: #999;
      margin-bottom: 8rpx;
      
      .label {
        margin-right: 12rpx;
      }
      
      .value {
        &.overdue {
          color: #ff4d4f;
        }
      }
    }
  }
  
  .task-status {
    font-size: 24rpx;
    padding: 8rpx 20rpx;
    border-radius: 8rpx;
    
    &.not_started {
      background: #f5f5f5;
      color: #999;
    }
    
    &.in_progress {
      background: #e6f7ff;
      color: #2979ff;
    }
    
    &.completed {
      background: #e6f7ed;
      color: #07c160;
    }
    
    &.overdue {
      background: #fff1f0;
      color: #ff4d4f;
    }
  }
}

.progress-bar {
  display: flex;
  align-items: center;
  
  .progress-track {
    flex: 1;
    height: 12rpx;
    background: #f0f0f0;
    border-radius: 6rpx;
    overflow: hidden;
    margin-right: 20rpx;
    
    .progress-fill {
      height: 100%;
      background: linear-gradient(90deg, #2979ff 0%, #1565c0 100%);
      border-radius: 6rpx;
      transition: width 0.3s;
    }
  }
  
  .progress-text {
    font-size: 24rpx;
    color: #666;
    min-width: 60rpx;
    text-align: right;
  }
}

.empty-state {
  text-align: center;
  padding: 100rpx 0;
  
  image {
    width: 240rpx;
    height: 240rpx;
    margin-bottom: 30rpx;
  }
  
  text {
    font-size: 28rpx;
    color: #999;
  }
}
</style>
