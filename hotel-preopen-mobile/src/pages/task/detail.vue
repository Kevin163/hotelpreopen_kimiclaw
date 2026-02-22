<template>
  <view class="task-detail-page">
    <!-- 任务头部信息 -->
    <view class="task-header" :class="taskInfo?.status">
      <view class="header-content">
        <text class="task-status-badge">{{ statusText[taskInfo?.status || ''] }}</text>
        <text class="task-title">{{ taskInfo?.name }}</text>
        <view class="task-meta">
          <text class="project-name">{{ taskInfo?.projectName }}</text>
          <text v-if="taskInfo?.isCriticalPath" class="critical-tag">关键路径</text>
        </view>
      </view>
    </view>
    
    <!-- 任务详情内容 -->
    <view class="detail-content">
      <!-- 任务描述 -->
      <view class="info-section">
        <view class="section-title">任务描述</view>
        <text class="desc-text">{{ taskInfo?.description }}</text>
      </view>
      
      <!-- 时间信息 -->
      <view class="info-section">
        <view class="section-title">时间安排</view>
        <view class="time-grid">
          <view class="time-item">
            <text class="label">计划开始</text>
            <text class="value">{{ formatDate(taskInfo?.plannedStart || '') }}</text>
          </view>
          <view class="time-item">
            <text class="label">计划结束</text>
            <text class="value" :class="{ overdue: isOverdue }">
              {{ formatDate(taskInfo?.plannedEnd || '') }}
            </text>
          </view>
          <view v-if="taskInfo?.actualEnd" class="time-item">
            <text class="label">实际完成</text>
            <text class="value completed">{{ formatDate(taskInfo.actualEnd) }}</text>
          </view>
        </view>
      </view>
      
      <!-- 负责人信息 -->
      <view class="info-section">
        <view class="section-title">负责人</view>
        <view class="assignee-info">
          <image class="assignee-avatar" src="/static/avatar.png" mode="aspectFill" />
          <view class="assignee-detail">
            <text class="name">{{ taskInfo?.assigneeName }}</text>
            <text class="role">执行人</text>
          </view>
        </view>
      </view>
      
      <!-- 前置任务 -->
      <view v-if="taskInfo?.predecessors && taskInfo.predecessors.length > 0" class="info-section">
        <view class="section-title">
          前置任务
          <text class="subtitle">需完成以下任务后方可执行</text>
        </view>
        <view class="predecessor-list">
          <view 
            v-for="pred in taskInfo.predecessors" 
            :key="pred.id"
            class="predecessor-item"
            :class="pred.status"
          >
            <view class="pred-status-icon">
              <text v-if="pred.status === 'completed'" class="iconfont">&#xe609;</text>
              <text v-else class="iconfont">&#xe60a;</text>
            </view>
            <view class="pred-info">
              <text class="pred-name">{{ pred.name }}</text>
              <text class="pred-status">{{ statusText[pred.status] }}</text>
            </view>
          </view>
        </view>
      </view>
      
      <!-- 任务进度 -->
      <view class="info-section">
        <view class="section-title">完成进度</view>
        <view class="progress-section">
          <view class="progress-bar-large">
            <view class="progress-track">
              <view 
                class="progress-fill" 
                :style="{ width: `${taskInfo?.progress || 0}%` }"
              />
            </view>
            <text class="progress-value">{{ taskInfo?.progress || 0 }}%</text>
          </view>
        </view>
      </view>
      
      <!-- 完成备注 -->
      <view v-if="canComplete && taskInfo?.status !== 'completed'" class="info-section">
        <view class="section-title">完成备注</view>
        <textarea
          v-model="completeRemark"
          class="remark-input"
          placeholder="请输入任务完成备注（可选）"
          maxlength="500"
        />
      </view>
    </view>
    
    <!-- 底部操作栏 -->
    <view v-if="taskInfo?.status !== 'completed'" class="action-bar">
      <view v-if="!canComplete" class="blocking-tip">
        <text class="iconfont">&#xe60b;</text>
        <text>请先完成前置任务</text>
      </view>
      <button 
        class="complete-btn" 
        :disabled="!canComplete || isSubmitting"
        :loading="isSubmitting"
        @click="handleComplete"
      >
        {{ canComplete ? '完成任务' : '前置任务未完成' }}
      </button>
    </view>
  </view>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { get, post } from '@/utils/request'
import { useOffline } from '@/composables/useOffline'
import type { ProjectTask } from '@/types'

const props = defineProps<{
  id: string
}>()

const { saveOfflineData, isOnline } = useOffline()

const taskInfo = ref<ProjectTask | null>(null)
const completeRemark = ref('')
const isSubmitting = ref(false)

const statusText: Record<string, string> = {
  not_started: '未开始',
  in_progress: '进行中',
  completed: '已完成',
  overdue: '已逾期'
}

// 是否可以完成任务（前置任务都已完成）
const canComplete = computed(() => {
  if (!taskInfo.value) return false
  if (taskInfo.value.status === 'completed') return false
  
  // 检查前置任务
  if (taskInfo.value.predecessors && taskInfo.value.predecessors.length > 0) {
    return taskInfo.value.predecessors.every(p => p.status === 'completed')
  }
  
  return true
})

// 是否逾期
const isOverdue = computed(() => {
  if (!taskInfo.value || taskInfo.value.status === 'completed') return false
  return new Date(taskInfo.value.plannedEnd) < new Date()
})

// 格式化日期
const formatDate = (dateStr: string) => {
  if (!dateStr) return '-'
  const date = new Date(dateStr)
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`
}

// 加载任务详情
const loadTaskDetail = async () => {
  try {
    uni.showLoading({ title: '加载中...' })
    
    const result = await get<ProjectTask>(`/api/tasks/${props.id}`)
    taskInfo.value = result
    
    uni.hideLoading()
  } catch (error) {
    uni.hideLoading()
    console.error('Load task detail failed:', error)
    
    // 模拟数据
    taskInfo.value = {
      id: props.id,
      projectId: 'p1',
      projectName: '上海虹桥项目',
      name: '消防验收申请',
      description: '向消防部门提交验收申请，准备相关图纸和资料，包括建筑平面图、消防设施布置图、消防设备清单等。确保所有材料齐全并符合要求。',
      status: 'not_started',
      priority: 'urgent',
      plannedStart: '2025-02-26',
      plannedEnd: '2025-03-05',
      assigneeId: 'u2',
      assigneeName: '李经理',
      predecessorIds: ['1'],
      predecessors: [
        {
          id: '1',
          name: '隐蔽工程验收',
          status: 'in_progress',
          description: '',
          plannedStart: '',
          plannedEnd: '',
          projectId: '',
          projectName: '',
          priority: 'high',
          assigneeId: '',
          assigneeName: '',
          predecessorIds: [],
          isCriticalPath: false,
          progress: 60,
          canComplete: false
        }
      ],
      isCriticalPath: true,
      progress: 0,
      canComplete: false
    }
  }
}

// 完成任务
const handleComplete = async () => {
  if (!canComplete.value) {
    uni.showToast({ title: '前置任务未完成', icon: 'none' })
    return
  }
  
  uni.showModal({
    title: '确认完成',
    content: '确定要标记此任务为已完成吗？',
    success: async (res) => {
      if (res.confirm) {
        await submitComplete()
      }
    }
  })
}

const submitComplete = async () => {
  try {
    isSubmitting.value = true
    
    const data = {
      taskId: props.id,
      remark: completeRemark.value,
      completeTime: new Date().toISOString()
    }
    
    if (isOnline.value) {
      await post('/api/tasks/complete', data)
    } else {
      // 离线保存
      saveOfflineData('task', data)
    }
    
    uni.showToast({
      title: isOnline.value ? '任务已完成' : '已保存到本地',
      icon: 'success'
    })
    
    // 刷新任务状态
    setTimeout(() => {
      loadTaskDetail()
    }, 1000)
  } catch (error) {
    console.error('Complete task failed:', error)
    uni.showToast({ title: '操作失败', icon: 'none' })
  } finally {
    isSubmitting.value = false
  }
}

onMounted(() => {
  loadTaskDetail()
})
</script>

<style lang="scss" scoped>
.task-detail-page {
  min-height: 100vh;
  background: #f5f5f5;
  padding-bottom: 180rpx;
}

.task-header {
  padding: 60rpx 40rpx;
  
  &.not_started {
    background: linear-gradient(135deg, #f5f5f5 0%, #e0e0e0 100%);
  }
  
  &.in_progress {
    background: linear-gradient(135deg, #e6f7ff 0%, #bae7ff 100%);
  }
  
  &.completed {
    background: linear-gradient(135deg, #e6f7ed 0%, #b7eb8f 100%);
  }
  
  &.overdue {
    background: linear-gradient(135deg, #fff1f0 0%, #ffccc7 100%);
  }
  
  .header-content {
    .task-status-badge {
      display: inline-block;
      font-size: 24rpx;
      padding: 8rpx 24rpx;
      border-radius: 8rpx;
      background: rgba(255, 255, 255, 0.9);
      margin-bottom: 24rpx;
    }
    
    .task-title {
      font-size: 44rpx;
      font-weight: bold;
      color: #333;
      display: block;
      margin-bottom: 20rpx;
    }
    
    .task-meta {
      display: flex;
      align-items: center;
      
      .project-name {
        font-size: 28rpx;
        color: #666;
        margin-right: 20rpx;
      }
      
      .critical-tag {
        font-size: 22rpx;
        color: #ff4d4f;
        background: #fff1f0;
        padding: 6rpx 16rpx;
        border-radius: 8rpx;
      }
    }
  }
}

.detail-content {
  padding: 20rpx;
}

.info-section {
  background: #fff;
  border-radius: 20rpx;
  padding: 40rpx;
  margin-bottom: 20rpx;
  
  .section-title {
    font-size: 32rpx;
    font-weight: bold;
    color: #333;
    margin-bottom: 24rpx;
    display: block;
    
    .subtitle {
      font-size: 24rpx;
      color: #999;
      font-weight: normal;
      margin-left: 16rpx;
    }
  }
  
  .desc-text {
    font-size: 28rpx;
    color: #666;
    line-height: 1.8;
  }
}

.time-grid {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 30rpx;
  
  .time-item {
    .label {
      font-size: 26rpx;
      color: #999;
      display: block;
      margin-bottom: 12rpx;
    }
    
    .value {
      font-size: 32rpx;
      color: #333;
      font-weight: 500;
      
      &.overdue {
        color: #ff4d4f;
      }
      
      &.completed {
        color: #07c160;
      }
    }
  }
}

.assignee-info {
  display: flex;
  align-items: center;
  
  .assignee-avatar {
    width: 100rpx;
    height: 100rpx;
    border-radius: 50rpx;
    background: #f5f5f5;
    margin-right: 24rpx;
  }
  
  .assignee-detail {
    .name {
      font-size: 32rpx;
      font-weight: 500;
      color: #333;
      display: block;
      margin-bottom: 8rpx;
    }
    
    .role {
      font-size: 26rpx;
      color: #999;
    }
  }
}

.predecessor-list {
  .predecessor-item {
    display: flex;
    align-items: center;
    padding: 24rpx;
    background: #f5f5f5;
    border-radius: 16rpx;
    margin-bottom: 16rpx;
    
    &.completed {
      background: #e6f7ed;
      
      .pred-status-icon {
        background: #07c160;
      }
    }
    
    &.not_started,
    &.in_progress {
      background: #fff7e6;
      
      .pred-status-icon {
        background: #faad14;
      }
    }
    
    .pred-status-icon {
      width: 60rpx;
      height: 60rpx;
      border-radius: 30rpx;
      display: flex;
      align-items: center;
      justify-content: center;
      margin-right: 24rpx;
      
      .iconfont {
        font-size: 32rpx;
        color: #fff;
      }
    }
    
    .pred-info {
      .pred-name {
        font-size: 30rpx;
        color: #333;
        display: block;
        margin-bottom: 8rpx;
      }
      
      .pred-status {
        font-size: 24rpx;
        color: #666;
      }
    }
  }
}

.progress-section {
  .progress-bar-large {
    .progress-track {
      height: 20rpx;
      background: #f0f0f0;
      border-radius: 10rpx;
      overflow: hidden;
      margin-bottom: 20rpx;
      
      .progress-fill {
        height: 100%;
        background: linear-gradient(90deg, #2979ff 0%, #1565c0 100%);
        border-radius: 10rpx;
        transition: width 0.3s;
      }
    }
    
    .progress-value {
      font-size: 48rpx;
      font-weight: bold;
      color: #2979ff;
    }
  }
}

.remark-input {
  width: 100%;
  height: 200rpx;
  background: #f5f5f5;
  border-radius: 16rpx;
  padding: 24rpx;
  font-size: 28rpx;
  box-sizing: border-box;
}

.action-bar {
  position: fixed;
  bottom: 0;
  left: 0;
  right: 0;
  background: #fff;
  padding: 24rpx 40rpx;
  padding-bottom: calc(24rpx + constant(safe-area-inset-bottom));
  padding-bottom: calc(24rpx + env(safe-area-inset-bottom));
  box-shadow: 0 -4rpx 20rpx rgba(0, 0, 0, 0.06);
  
  .blocking-tip {
    display: flex;
    align-items: center;
    justify-content: center;
    margin-bottom: 20rpx;
    padding: 16rpx;
    background: #fff7e6;
    border-radius: 12rpx;
    
    .iconfont {
      font-size: 32rpx;
      color: #faad14;
      margin-right: 12rpx;
    }
    
    text {
      font-size: 28rpx;
      color: #d48806;
    }
  }
  
  .complete-btn {
    width: 100%;
    height: 96rpx;
    line-height: 96rpx;
    background: linear-gradient(135deg, #07c160 0%, #059334 100%);
    color: #fff;
    font-size: 32rpx;
    font-weight: 500;
    border-radius: 48rpx;
    
    &[disabled] {
      background: #ccc;
    }
    
    &::after {
      border: none;
    }
  }
}
</style>
