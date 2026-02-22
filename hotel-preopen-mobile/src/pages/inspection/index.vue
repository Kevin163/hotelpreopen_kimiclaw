<template>
  <view class="inspection-page">
    <!-- 任务状态筛选 -->
    <view class="filter-bar">
      <view 
        v-for="tab in tabs" 
        :key="tab.value"
        class="filter-tab"
        :class="{ active: currentTab === tab.value }"
        @click="currentTab = tab.value"
      >
        <text>{{ tab.label }}</text>
        <text v-if="tab.count > 0" class="count">{{ tab.count }}</text>
      </view>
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
        @click="handleTaskClick(task)"
      >
        <view class="task-header">
          <view class="task-title-wrapper">
            <text class="task-title">{{ task.title }}</text>
            <text class="task-status" :class="task.status">
              {{ statusText[task.status] }}
            </text>
          </view>
          <text class="project-name">{{ task.projectName }}</text>
        </view>
        
        <view class="task-body">
          <text class="task-desc">{{ task.description }}</text>
          <view class="task-info">
            <text class="info-item">
              <text class="iconfont">&#xe604;</text>
              {{ task.location || '现场' }}
            </text>
            <text class="info-item">
              <text class="iconfont">&#xe605;</text>
              截止: {{ formatDate(task.deadline) }}
            </text>
          </view>
        </view>
        
        <view class="task-footer">
          <view class="assignee">
            <text class="label">负责人:</text>
            <text class="name">{{ task.assigneeName }}</text>
          </view>
          <button 
            v-if="task.status === 'pending'"
            class="action-btn"
            @click.stop="handleStartInspection(task)"
          >
            开始巡检
          </button>
          <button 
            v-else-if="task.status === 'in_progress'"
            class="action-btn continue"
            @click.stop="handleContinueInspection(task)"
          >
            继续巡检
          </button>
          <button 
            v-else
            class="action-btn view"
            @click.stop="handleViewDetail(task)"
          >
            查看详情
          </button>
        </view>
      </view>
      
      <view v-if="filteredTasks.length === 0" class="empty-state">
        <image src="/static/empty.png" mode="aspectFit" />
        <text>暂无{{ currentTab === 'all' ? '' : statusText[currentTab] }}任务</text>
      </view>
      
      <uni-load-more v-if="filteredTasks.length > 0" :status="loadMoreStatus" />
    </scroll-view>
    
    <!-- 添加巡检记录按钮 -->
    <view class="fab-btn" @click="handleAddRecord">
      <text class="iconfont">&#xe606;</text>
    </view>
  </view>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useInspection } from '@/composables/useInspection'
import type { InspectionTask } from '@/types'

const { inspectionTasks, fetchInspectionTasks, createInspectionRecord } = useInspection()

const currentTab = ref('all')
const isRefreshing = ref(false)
const loadMoreStatus = ref('more')
const page = ref(1)
const pageSize = 10

const tabs = computed(() => [
  { label: '全部', value: 'all', count: 0 },
  { label: '待巡检', value: 'pending', count: inspectionTasks.value.filter(t => t.status === 'pending').length },
  { label: '进行中', value: 'in_progress', count: inspectionTasks.value.filter(t => t.status === 'in_progress').length },
  { label: '已完成', value: 'completed', count: inspectionTasks.value.filter(t => t.status === 'completed').length }
])

const statusText: Record<string, string> = {
  all: '全部',
  pending: '待巡检',
  in_progress: '进行中',
  completed: '已完成'
}

const filteredTasks = computed(() => {
  if (currentTab.value === 'all') {
    return inspectionTasks.value
  }
  return inspectionTasks.value.filter(task => task.status === currentTab.value)
})

// 加载任务列表
const loadTasks = async (isRefresh = false) => {
  try {
    if (isRefresh) {
      page.value = 1
    }
    
    const result = await fetchInspectionTasks({
      page: page.value,
      pageSize,
      status: currentTab.value === 'all' ? undefined : currentTab.value
    })
    
    loadMoreStatus.value = result.list.length < pageSize ? 'noMore' : 'more'
  } catch (error) {
    console.error('Load tasks failed:', error)
    uni.showToast({ title: '加载失败', icon: 'none' })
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

// 格式化日期
const formatDate = (dateStr: string) => {
  const date = new Date(dateStr)
  return `${date.getMonth() + 1}/${date.getDate()}`
}

// 处理任务点击
const handleTaskClick = (task: InspectionTask) => {
  uni.navigateTo({
    url: `/pages/inspection/detail?taskId=${task.id}`
  })
}

// 开始巡检
const handleStartInspection = async (task: InspectionTask) => {
  try {
    uni.showLoading({ title: '准备中...' })
    await createInspectionRecord(task.id, task.projectId)
    uni.hideLoading()
    
    uni.navigateTo({
      url: `/pages/inspection/detail?taskId=${task.id}&mode=edit`
    })
  } catch (error) {
    uni.hideLoading()
    uni.showToast({ title: '开始巡检失败', icon: 'none' })
  }
}

// 继续巡检
const handleContinueInspection = (task: InspectionTask) => {
  uni.navigateTo({
    url: `/pages/inspection/detail?taskId=${task.id}&mode=edit`
  })
}

// 查看详情
const handleViewDetail = (task: InspectionTask) => {
  uni.navigateTo({
    url: `/pages/inspection/detail?taskId=${task.id}&mode=view`
  })
}

// 添加记录
const handleAddRecord = () => {
  uni.navigateTo({
    url: '/pages/inspection/detail?mode=create'
  })
}

onMounted(() => {
  loadTasks()
})
</script>

<style lang="scss" scoped>
.inspection-page {
  min-height: 100vh;
  background: #f5f5f5;
}

.filter-bar {
  display: flex;
  background: #fff;
  padding: 20rpx 40rpx;
  border-bottom: 1rpx solid #f0f0f0;
  
  .filter-tab {
    flex: 1;
    display: flex;
    align-items: center;
    justify-content: center;
    padding: 16rpx 0;
    font-size: 28rpx;
    color: #666;
    position: relative;
    
    &.active {
      color: #2979ff;
      font-weight: 500;
      
      &::after {
        content: '';
        position: absolute;
        bottom: 0;
        left: 50%;
        transform: translateX(-50%);
        width: 40rpx;
        height: 4rpx;
        background: #2979ff;
        border-radius: 2rpx;
      }
    }
    
    .count {
      margin-left: 8rpx;
      background: #ff4d4f;
      color: #fff;
      font-size: 22rpx;
      padding: 2rpx 10rpx;
      border-radius: 20rpx;
      min-width: 32rpx;
      text-align: center;
    }
  }
}

.task-list {
  height: calc(100vh - 100rpx);
  padding: 20rpx;
  box-sizing: border-box;
}

.task-card {
  background: #fff;
  border-radius: 20rpx;
  padding: 30rpx;
  margin-bottom: 20rpx;
  box-shadow: 0 2rpx 12rpx rgba(0, 0, 0, 0.06);
}

.task-header {
  margin-bottom: 20rpx;
  
  .task-title-wrapper {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 12rpx;
    
    .task-title {
      font-size: 32rpx;
      font-weight: 500;
      color: #333;
    }
    
    .task-status {
      font-size: 24rpx;
      padding: 6rpx 16rpx;
      border-radius: 8rpx;
      
      &.pending {
        background: #fff7e6;
        color: #faad14;
      }
      
      &.in_progress {
        background: #e6f7ff;
        color: #2979ff;
      }
      
      &.completed {
        background: #e6f7ed;
        color: #07c160;
      }
    }
  }
  
  .project-name {
    font-size: 26rpx;
    color: #666;
  }
}

.task-body {
  margin-bottom: 24rpx;
  
  .task-desc {
    font-size: 28rpx;
    color: #333;
    line-height: 1.6;
    margin-bottom: 16rpx;
    display: block;
  }
  
  .task-info {
    display: flex;
    flex-wrap: wrap;
    
    .info-item {
      font-size: 24rpx;
      color: #999;
      margin-right: 30rpx;
      display: flex;
      align-items: center;
      
      .iconfont {
        margin-right: 8rpx;
      }
    }
  }
}

.task-footer {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding-top: 20rpx;
  border-top: 1rpx solid #f0f0f0;
  
  .assignee {
    .label {
      font-size: 26rpx;
      color: #999;
      margin-right: 12rpx;
    }
    
    .name {
      font-size: 26rpx;
      color: #333;
    }
  }
  
  .action-btn {
    margin: 0;
    padding: 12rpx 32rpx;
    font-size: 26rpx;
    border-radius: 30rpx;
    background: #2979ff;
    color: #fff;
    line-height: 1.5;
    
    &.continue {
      background: #07c160;
    }
    
    &.view {
      background: #f5f5f5;
      color: #666;
    }
    
    &::after {
      border: none;
    }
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

.fab-btn {
  position: fixed;
  right: 40rpx;
  bottom: 160rpx;
  width: 120rpx;
  height: 120rpx;
  background: linear-gradient(135deg, #2979ff 0%, #1565c0 100%);
  border-radius: 60rpx;
  display: flex;
  align-items: center;
  justify-content: center;
  box-shadow: 0 8rpx 24rpx rgba(41, 121, 255, 0.4);
  z-index: 100;
  
  .iconfont {
    font-size: 60rpx;
    color: #fff;
  }
}
</style>
