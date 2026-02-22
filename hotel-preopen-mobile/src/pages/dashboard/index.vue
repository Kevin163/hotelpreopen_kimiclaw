<template>
  <view class="dashboard-page">
    <!-- 顶部用户信息 -->
    <view class="header-section">
      <view class="user-info">
        <image class="avatar" src="/static/avatar.png" mode="aspectFill" />
        <view class="user-detail">
          <text class="name">{{ userInfo?.name || '未登录' }}</text>
          <text class="role">{{ roleText }}</text>
        </view>
      </view>
      <view class="network-status" :class="{ offline: !isOnline }">
        <text class="status-dot"></text>
        <text class="status-text">{{ isOnline ? '在线' : '离线' }}</text>
        <text v-if="pendingCount > 0" class="pending-badge">{{ pendingCount }}</text>
      </view>
    </view>
    
    <!-- 统计卡片 -->
    <view class="stats-section">
      <view class="stats-card">
        <view class="stat-item">
          <text class="stat-value">{{ todoCount }}</text>
          <text class="stat-label">待办任务</text>
        </view>
        <view class="stat-item">
          <text class="stat-value">{{ inspectionCount }}</text>
          <text class="stat-label">待巡检</text>
        </view>
        <view class="stat-item">
          <text class="stat-value">{{ materialCount }}</text>
          <text class="stat-label">待签收</text>
        </view>
      </view>
    </view>
    
    <!-- 快捷入口 -->
    <view class="quick-actions">
      <text class="section-title">快捷入口</text>
      <view class="actions-grid">
        <view class="action-item" @click="navigateTo('/pages/inspection/index')">
          <view class="action-icon inspection">
            <text class="iconfont">&#xe600;</text>
          </view>
          <text class="action-text">现场巡检</text>
        </view>
        <view class="action-item" @click="navigateTo('/pages/task/index')">
          <view class="action-icon task">
            <text class="iconfont">&#xe601;</text>
          </view>
          <text class="action-text">任务管理</text>
        </view>
        <view class="action-item" @click="navigateTo('/pages/material/index')">
          <view class="action-icon material">
            <text class="iconfont">&#xe602;</text>
          </view>
          <text class="action-text">物资签收</text>
        </view>
        <view class="action-item" @click="handleScan">
          <view class="action-icon scan">
            <text class="iconfont">&#xe603;</text>
          </view>
          <text class="action-text">扫一扫</text>
        </view>
      </view>
    </view>
    
    <!-- 待办任务列表 -->
    <view class="todo-section">
      <view class="section-header">
        <text class="section-title">待办任务</text>
        <text class="more" @click="navigateTo('/pages/task/index')">查看全部</text>
      </view>
      
      <view class="todo-list">
        <view 
          v-for="item in todoList" 
          :key="item.id"
          class="todo-item"
          @click="handleTodoClick(item)"
        >
          <view class="todo-icon" :class="item.type">
            <text class="iconfont">{{ getTodoIcon(item.type) }}</text>
          </view>
          <view class="todo-content">
            <view class="todo-header">
              <text class="todo-title">{{ item.title }}</text>
              <text class="todo-priority" :class="item.priority">
                {{ priorityText[item.priority] }}
              </text>
            </view>
            <text class="todo-desc">{{ item.description }}</text>
            <view class="todo-footer">
              <text class="project-name">{{ item.projectName }}</text>
              <text class="deadline">截止: {{ formatDate(item.deadline) }}</text>
            </view>
          </view>
        </view>
        
        <view v-if="todoList.length === 0" class="empty-state">
          <image src="/static/empty.png" mode="aspectFit" />
          <text>暂无待办任务</text>
        </view>
      </view>
    </view>
    
    <!-- 离线同步提示 -->
    <view v-if="!isOnline || pendingCount > 0" class="sync-bar" @click="handleSync">
      <text class="sync-text">
        {{ !isOnline ? '当前处于离线模式' : `有 ${pendingCount} 条数据待同步` }}
      </text>
      <text v-if="isOnline" class="sync-btn">立即同步</text>
    </view>
  </view>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useAuth } from '@/composables/useAuth'
import { useOffline } from '@/composables/useOffline'
import type { TodoItem } from '@/types'

const { userInfo } = useAuth()
const { isOnline, pendingSyncCount, manualSync } = useOffline()

// 统计数据
const todoCount = ref(0)
const inspectionCount = ref(0)
const materialCount = ref(0)
const todoList = ref<TodoItem[]>([])

const pendingCount = computed(() => pendingSyncCount.value)

const roleText = computed(() => {
  const roleMap: Record<string, string> = {
    pm: '项目经理',
    engineer: '工程总监',
    designer: '设计总监',
    gm: '总经理',
    supplier: '供应链专员'
  }
  return roleMap[userInfo.value?.role || ''] || '未知角色'
})

const priorityText: Record<string, string> = {
  low: '低',
  medium: '中',
  high: '高',
  urgent: '紧急'
}

// 获取待办图标
const getTodoIcon = (type: string) => {
  const iconMap: Record<string, string> = {
    inspection: '\ue600',
    task: '\ue601',
    material: '\ue602'
  }
  return iconMap[type] || '\ue601'
}

// 格式化日期
const formatDate = (dateStr: string) => {
  const date = new Date(dateStr)
  return `${date.getMonth() + 1}/${date.getDate()}`
}

// 页面导航
const navigateTo = (url: string) => {
  if (url.startsWith('/pages')) {
    uni.switchTab({ url })
  } else {
    uni.navigateTo({ url })
  }
}

// 处理扫码
const handleScan = () => {
  uni.scanCode({
    success: (res) => {
      console.log('扫码结果:', res.result)
      // 根据扫码结果跳转到对应页面
      uni.navigateTo({
        url: `/pages/material/index?code=${res.result}`
      })
    },
    fail: () => {
      uni.showToast({ title: '扫码失败', icon: 'none' })
    }
  })
}

// 处理待办点击
const handleTodoClick = (item: TodoItem) => {
  const urlMap: Record<string, string> = {
    inspection: '/pages/inspection/index',
    task: '/pages/task/detail?id=' + item.id,
    material: '/pages/material/index'
  }
  
  const url = urlMap[item.type]
  if (url) {
    if (item.type === 'task') {
      uni.navigateTo({ url })
    } else {
      uni.switchTab({ url })
    }
  }
}

// 处理同步
const handleSync = async () => {
  if (!isOnline.value) {
    uni.showToast({ title: '当前无网络连接', icon: 'none' })
    return
  }
  
  const result = await manualSync()
  uni.showToast({ title: result.message, icon: result.success ? 'success' : 'none' })
}

// 加载数据
const loadData = async () => {
  // 模拟加载待办数据
  todoList.value = [
    {
      id: '1',
      type: 'inspection',
      title: '隐蔽工程验收',
      description: '客房区水电隐蔽工程验收拍照',
      deadline: '2025-03-01',
      priority: 'high',
      projectName: '上海虹桥项目'
    },
    {
      id: '2',
      type: 'task',
      title: '消防验收申请',
      description: '提交消防验收申请材料',
      deadline: '2025-03-05',
      priority: 'urgent',
      projectName: '杭州西湖项目'
    },
    {
      id: '3',
      type: 'material',
      title: '瓷砖签收确认',
      description: '卫生间瓷砖200箱到货待签收',
      deadline: '2025-02-28',
      priority: 'medium',
      projectName: '上海虹桥项目'
    }
  ]
  
  todoCount.value = todoList.value.length
  inspectionCount.value = todoList.value.filter(i => i.type === 'inspection').length
  materialCount.value = todoList.value.filter(i => i.type === 'material').length
}

onMounted(() => {
  loadData()
})
</script>

<style lang="scss" scoped>
.dashboard-page {
  min-height: 100vh;
  background: #f5f5f5;
  padding-bottom: 40rpx;
}

.header-section {
  background: linear-gradient(135deg, #2979ff 0%, #1565c0 100%);
  padding: 60rpx 40rpx 100rpx;
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.user-info {
  display: flex;
  align-items: center;
  
  .avatar {
    width: 120rpx;
    height: 120rpx;
    border-radius: 60rpx;
    background: #fff;
    margin-right: 24rpx;
  }
  
  .user-detail {
    display: flex;
    flex-direction: column;
    
    .name {
      font-size: 40rpx;
      font-weight: bold;
      color: #fff;
      margin-bottom: 8rpx;
    }
    
    .role {
      font-size: 26rpx;
      color: rgba(255, 255, 255, 0.8);
    }
  }
}

.network-status {
  display: flex;
  align-items: center;
  background: rgba(255, 255, 255, 0.2);
  padding: 12rpx 24rpx;
  border-radius: 30rpx;
  
  &.offline {
    background: rgba(255, 77, 79, 0.3);
  }
  
  .status-dot {
    width: 16rpx;
    height: 16rpx;
    border-radius: 8rpx;
    background: #07c160;
    margin-right: 12rpx;
    
    .offline & {
      background: #ff4d4f;
    }
  }
  
  .status-text {
    font-size: 24rpx;
    color: #fff;
  }
  
  .pending-badge {
    margin-left: 12rpx;
    background: #ff4d4f;
    color: #fff;
    font-size: 22rpx;
    padding: 4rpx 12rpx;
    border-radius: 20rpx;
    min-width: 32rpx;
    text-align: center;
  }
}

.stats-section {
  margin: -60rpx 40rpx 40rpx;
  
  .stats-card {
    background: #fff;
    border-radius: 24rpx;
    padding: 40rpx;
    display: flex;
    justify-content: space-around;
    box-shadow: 0 4rpx 20rpx rgba(0, 0, 0, 0.08);
    
    .stat-item {
      display: flex;
      flex-direction: column;
      align-items: center;
      
      .stat-value {
        font-size: 48rpx;
        font-weight: bold;
        color: #2979ff;
        margin-bottom: 12rpx;
      }
      
      .stat-label {
        font-size: 26rpx;
        color: #666;
      }
    }
  }
}

.section-title {
  font-size: 32rpx;
  font-weight: bold;
  color: #333;
  margin-bottom: 24rpx;
  display: block;
}

.quick-actions {
  margin: 0 40rpx 40rpx;
  
  .actions-grid {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 24rpx;
    background: #fff;
    padding: 40rpx 20rpx;
    border-radius: 24rpx;
    
    .action-item {
      display: flex;
      flex-direction: column;
      align-items: center;
      
      .action-icon {
        width: 100rpx;
        height: 100rpx;
        border-radius: 28rpx;
        display: flex;
        align-items: center;
        justify-content: center;
        margin-bottom: 16rpx;
        
        &.inspection {
          background: linear-gradient(135deg, #2979ff 0%, #1565c0 100%);
        }
        
        &.task {
          background: linear-gradient(135deg, #07c160 0%, #059334 100%);
        }
        
        &.material {
          background: linear-gradient(135deg, #faad14 0%, #d48806 100%);
        }
        
        &.scan {
          background: linear-gradient(135deg, #722ed1 0%, #531dab 100%);
        }
        
        .iconfont {
          font-size: 48rpx;
          color: #fff;
        }
      }
      
      .action-text {
        font-size: 26rpx;
        color: #333;
      }
    }
  }
}

.todo-section {
  margin: 0 40rpx;
  background: #fff;
  border-radius: 24rpx;
  padding: 40rpx;
  
  .section-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 24rpx;
    
    .section-title {
      margin: 0;
    }
    
    .more {
      font-size: 26rpx;
      color: #2979ff;
    }
  }
}

.todo-list {
  .todo-item {
    display: flex;
    padding: 30rpx 0;
    border-bottom: 1rpx solid #f0f0f0;
    
    &:last-child {
      border-bottom: none;
    }
    
    .todo-icon {
      width: 80rpx;
      height: 80rpx;
      border-radius: 20rpx;
      display: flex;
      align-items: center;
      justify-content: center;
      margin-right: 24rpx;
      flex-shrink: 0;
      
      &.inspection {
        background: #e6f7ff;
        color: #2979ff;
      }
      
      &.task {
        background: #e6f7ed;
        color: #07c160;
      }
      
      &.material {
        background: #fff7e6;
        color: #faad14;
      }
      
      .iconfont {
        font-size: 40rpx;
      }
    }
    
    .todo-content {
      flex: 1;
      min-width: 0;
      
      .todo-header {
        display: flex;
        justify-content: space-between;
        align-items: center;
        margin-bottom: 12rpx;
        
        .todo-title {
          font-size: 30rpx;
          font-weight: 500;
          color: #333;
        }
        
        .todo-priority {
          font-size: 22rpx;
          padding: 4rpx 16rpx;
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
      
      .todo-desc {
        font-size: 26rpx;
        color: #666;
        margin-bottom: 12rpx;
        display: block;
      }
      
      .todo-footer {
        display: flex;
        justify-content: space-between;
        
        .project-name {
          font-size: 24rpx;
          color: #999;
        }
        
        .deadline {
          font-size: 24rpx;
          color: #ff4d4f;
        }
      }
    }
  }
  
  .empty-state {
    text-align: center;
    padding: 60rpx 0;
    
    image {
      width: 200rpx;
      height: 200rpx;
      margin-bottom: 20rpx;
    }
    
    text {
      font-size: 28rpx;
      color: #999;
    }
  }
}

.sync-bar {
  position: fixed;
  bottom: 0;
  left: 0;
  right: 0;
  background: #fffbe6;
  border-top: 1rpx solid #ffe58f;
  padding: 24rpx 40rpx;
  padding-bottom: calc(24rpx + constant(safe-area-inset-bottom));
  padding-bottom: calc(24rpx + env(safe-area-inset-bottom));
  display: flex;
  justify-content: space-between;
  align-items: center;
  
  .sync-text {
    font-size: 28rpx;
    color: #d48806;
  }
  
  .sync-btn {
    font-size: 28rpx;
    color: #2979ff;
    font-weight: 500;
  }
}
</style>
