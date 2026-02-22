<template>
  <view class="inspection-detail-page">
    <!-- 顶部任务信息 -->
    <view class="task-info-section" v-if="taskInfo">
      <view class="task-header">
        <text class="task-title">{{ taskInfo.title }}</text>
        <text class="task-status" :class="taskInfo.status">
          {{ statusText[taskInfo.status] }}
        </text>
      </view>
      <text class="task-desc">{{ taskInfo.description }}</text>
      <view class="task-meta">
        <text class="meta-item">
          <text class="iconfont">&#xe604;</text>
          {{ taskInfo.projectName }}
        </text>
        <text class="meta-item">
          <text class="iconfont">&#xe605;</text>
          截止: {{ formatDate(taskInfo.deadline) }}
        </text>
      </view>
    </view>
    
    <!-- 照片拍摄区域 -->
    <view v-if="isEditMode" class="photo-section">
      <view class="section-title">
        <text>现场照片</text>
        <text class="subtitle">已拍摄 {{ photos.length }} 张</text>
      </view>
      
      <view class="photo-grid">
        <view 
          v-for="(photo, index) in photos" 
          :key="photo.id"
          class="photo-item"
        >
          <image 
            :src="photo.localPath || photo.url" 
            mode="aspectFill"
            @click="previewPhoto(index)"
          />
          <view class="photo-watermark">
            <text>{{ formatWatermark(photo) }}</text>
          </view>
          <view class="delete-btn" @click="deletePhoto(photo.id)">
            <text class="iconfont">&#xe607;</text>
          </view>
        </view>
        
        <view class="photo-add" @click="handleTakePhoto">
          <text class="iconfont">&#xe606;</text>
          <text class="add-text">拍照</text>
        </view>
      </view>
    </view>
    
    <!-- 历史照片展示（查看模式） -->
    <view v-else-if="historyRecord" class="history-section">
      <view class="section-title">巡检照片</view>
      <view class="photo-grid">
        <view 
          v-for="(photo, index) in historyRecord.images" 
          :key="photo.id"
          class="photo-item"
        >
          <image 
            :src="photo.url" 
            mode="aspectFill"
            @click="previewHistoryPhoto(index)"
          />
          <view class="photo-watermark">
            <text>{{ formatWatermark(photo) }}</text>
          </view>
        </view>
      </view>
    </view>
    
    <!-- 地图位置 -->
    <view class="location-section" v-if="currentLocation || historyRecord?.location">
      <view class="section-title">
        <text>位置信息</text>
        <text v-if="isEditMode" class="location-status" :class="{ 'has-location': !!currentLocation }">
          {{ currentLocation ? '已定位' : '定位中...' }}
        </text>
      </view>
      
      <view class="location-card">
        <map 
          v-if="mapLocation"
          class="location-map"
          :latitude="mapLocation.latitude"
          :longitude="mapLocation.longitude"
          :markers="mapMarkers"
          :scale="16"
          :enable-zoom="false"
          :enable-scroll="false"
        />
        <view class="location-info">
          <text class="coords">
            经纬度: {{ mapLocation?.latitude.toFixed(6) }}, {{ mapLocation?.longitude.toFixed(6) }}
          </text>
          <text v-if="mapLocation?.address" class="address">{{ mapLocation.address }}</text>
        </view>
      </view>
    </view>
    
    <!-- 备注输入 -->
    <view v-if="isEditMode" class="remark-section">
      <view class="section-title">备注说明</view>
      <textarea
        v-model="remark"
        class="remark-input"
        placeholder="请输入巡检备注（可选）"
        maxlength="500"
      />
      <text class="char-count">{{ remark.length }}/500</text>
    </view>
    
    <!-- 历史记录信息 -->
    <view v-if="historyRecord" class="record-info">
      <view class="info-row">
        <text class="label">巡检人:</text>
        <text class="value">{{ historyRecord.operatorName }}</text>
      </view>
      <view class="info-row">
        <text class="label">巡检时间:</text>
        <text class="value">{{ formatDateTime(historyRecord.createTime) }}</text>
      </view>
      <view v-if="historyRecord.remark" class="info-row">
        <text class="label">备注:</text>
        <text class="value">{{ historyRecord.remark }}</text>
      </view>
    </view>
    
    <!-- 底部操作栏 -->
    <view v-if="isEditMode" class="action-bar">
      <button 
        class="save-btn" 
        :disabled="photos.length === 0 || isSubmitting"
        :loading="isSubmitting"
        @click="handleSubmit"
      >
        {{ isOnline ? '提交巡检记录' : '保存到本地' }}
      </button>
    </view>
    
    <!-- 隐藏的 canvas 用于水印处理 -->
    <canvas canvas-id="watermarkCanvas" class="hidden-canvas" />
    <canvas canvas-id="compressCanvas" class="hidden-canvas" />
  </view>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue'
import { useInspection } from '@/composables/useInspection'
import { useLocation } from '@/composables/useLocation'
import { useOffline } from '@/composables/useOffline'
import type { InspectionTask, InspectionRecord, InspectionImage, LocationInfo } from '@/types'

const props = defineProps<{
  taskId?: string
  mode?: 'view' | 'edit' | 'create'
}>()

const {
  currentRecord,
  fetchTaskDetail,
  fetchRecordDetail,
  takePhoto,
  addPhotoToRecord,
  saveInspectionRecord,
  removePhoto,
  createInspectionRecord
} = useInspection()

const { currentLocation, getCurrentLocation, startLocationUpdate, stopLocationUpdate } = useLocation()
const { isOnline } = useOffline()

const taskInfo = ref<InspectionTask | null>(null)
const historyRecord = ref<InspectionRecord | null>(null)
const photos = computed(() => currentRecord.value?.images || [])
const remark = ref('')
const isSubmitting = ref(false)

const isEditMode = computed(() => props.mode === 'edit' || props.mode === 'create')

const statusText: Record<string, string> = {
  pending: '待巡检',
  in_progress: '进行中',
  completed: '已完成'
}

const mapLocation = computed(() => {
  if (isEditMode.value) {
    return currentLocation.value
  }
  return historyRecord.value?.location || null
})

const mapMarkers = computed(() => {
  if (!mapLocation.value) return []
  return [{
    id: 1,
    latitude: mapLocation.value.latitude,
    longitude: mapLocation.value.longitude,
    iconPath: '/static/location.png',
    width: 30,
    height: 30
  }]
})

// 格式化日期
const formatDate = (dateStr: string) => {
  const date = new Date(dateStr)
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`
}

const formatDateTime = (dateStr: string) => {
  const date = new Date(dateStr)
  return `${formatDate(dateStr)} ${String(date.getHours()).padStart(2, '0')}:${String(date.getMinutes()).padStart(2, '0')}`
}

// 格式化水印信息
const formatWatermark = (photo: InspectionImage) => {
  const date = new Date(photo.timestamp)
  const time = `${String(date.getHours()).padStart(2, '0')}:${String(date.getMinutes()).padStart(2, '0')}`
  return `${time}`
}

// 拍照
const handleTakePhoto = async () => {
  try {
    // 确保有定位
    if (!currentLocation.value) {
      uni.showLoading({ title: '定位中...' })
      await getCurrentLocation()
      uni.hideLoading()
    }
    
    if (!currentRecord.value && props.taskId) {
      await createInspectionRecord(props.taskId, taskInfo.value?.projectId || '')
    }
    
    const photoPath = await takePhoto()
    if (photoPath) {
      await addPhotoToRecord(photoPath)
    }
  } catch (error) {
    console.error('Take photo failed:', error)
    uni.showToast({ title: '拍照失败', icon: 'none' })
  }
}

// 删除照片
const deletePhoto = (photoId: string) => {
  uni.showModal({
    title: '确认删除',
    content: '确定要删除这张照片吗？',
    success: (res) => {
      if (res.confirm) {
        removePhoto(photoId)
      }
    }
  })
}

// 预览照片
const previewPhoto = (index: number) => {
  const urls = photos.value.map(p => p.localPath || p.url)
  uni.previewImage({
    urls,
    current: urls[index]
  })
}

const previewHistoryPhoto = (index: number) => {
  if (!historyRecord.value) return
  const urls = historyRecord.value.images.map(p => p.url)
  uni.previewImage({
    urls,
    current: urls[index]
  })
}

// 提交
const handleSubmit = async () => {
  if (photos.value.length === 0) {
    uni.showToast({ title: '请至少拍摄一张照片', icon: 'none' })
    return
  }
  
  try {
    isSubmitting.value = true
    await saveInspectionRecord(remark.value)
    
    uni.showToast({
      title: isOnline.value ? '提交成功' : '已保存到本地',
      icon: 'success'
    })
    
    setTimeout(() => {
      uni.navigateBack()
    }, 1000)
  } catch (error) {
    console.error('Submit failed:', error)
    uni.showToast({ title: '提交失败', icon: 'none' })
  } finally {
    isSubmitting.value = false
  }
}

// 加载数据
const loadData = async () => {
  if (!props.taskId) return
  
  try {
    uni.showLoading({ title: '加载中...' })
    
    // 加载任务详情
    taskInfo.value = await fetchTaskDetail(props.taskId)
    
    // 如果是查看模式，加载历史记录
    if (props.mode === 'view') {
      // 这里简化处理，实际应该根据recordId获取
      // historyRecord.value = await fetchRecordDetail(recordId)
    }
    
    uni.hideLoading()
  } catch (error) {
    uni.hideLoading()
    uni.showToast({ title: '加载失败', icon: 'none' })
  }
}

onMounted(() => {
  loadData()
  
  // 编辑模式下开启定位
  if (isEditMode.value) {
    getCurrentLocation()
    startLocationUpdate()
  }
})

onUnmounted(() => {
  stopLocationUpdate()
})
</script>

<style lang="scss" scoped>
.inspection-detail-page {
  min-height: 100vh;
  background: #f5f5f5;
  padding-bottom: 160rpx;
}

.task-info-section {
  background: #fff;
  padding: 40rpx;
  margin-bottom: 20rpx;
  
  .task-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 20rpx;
    
    .task-title {
      font-size: 36rpx;
      font-weight: bold;
      color: #333;
    }
    
    .task-status {
      font-size: 24rpx;
      padding: 8rpx 20rpx;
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
  
  .task-desc {
    font-size: 28rpx;
    color: #666;
    line-height: 1.6;
    margin-bottom: 24rpx;
    display: block;
  }
  
  .task-meta {
    display: flex;
    flex-wrap: wrap;
    
    .meta-item {
      font-size: 26rpx;
      color: #999;
      margin-right: 40rpx;
      display: flex;
      align-items: center;
      
      .iconfont {
        margin-right: 8rpx;
      }
    }
  }
}

.section-title {
  font-size: 32rpx;
  font-weight: bold;
  color: #333;
  margin-bottom: 24rpx;
  display: flex;
  justify-content: space-between;
  align-items: center;
  
  .subtitle {
    font-size: 26rpx;
    color: #999;
    font-weight: normal;
  }
  
  .location-status {
    font-size: 26rpx;
    color: #999;
    font-weight: normal;
    
    &.has-location {
      color: #07c160;
    }
  }
}

.photo-section,
.history-section,
.location-section,
.remark-section,
.record-info {
  background: #fff;
  padding: 40rpx;
  margin-bottom: 20rpx;
}

.photo-grid {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 20rpx;
  
  .photo-item {
    position: relative;
    aspect-ratio: 1;
    border-radius: 12rpx;
    overflow: hidden;
    
    image {
      width: 100%;
      height: 100%;
    }
    
    .photo-watermark {
      position: absolute;
      bottom: 0;
      left: 0;
      right: 0;
      background: rgba(0, 0, 0, 0.5);
      padding: 8rpx 12rpx;
      
      text {
        font-size: 20rpx;
        color: #fff;
      }
    }
    
    .delete-btn {
      position: absolute;
      top: 8rpx;
      right: 8rpx;
      width: 44rpx;
      height: 44rpx;
      background: rgba(255, 77, 79, 0.9);
      border-radius: 22rpx;
      display: flex;
      align-items: center;
      justify-content: center;
      
      .iconfont {
        font-size: 24rpx;
        color: #fff;
      }
    }
  }
  
  .photo-add {
    aspect-ratio: 1;
    border: 2rpx dashed #ddd;
    border-radius: 12rpx;
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    
    .iconfont {
      font-size: 60rpx;
      color: #999;
      margin-bottom: 12rpx;
    }
    
    .add-text {
      font-size: 26rpx;
      color: #999;
    }
  }
}

.location-card {
  .location-map {
    width: 100%;
    height: 400rpx;
    border-radius: 16rpx;
    margin-bottom: 20rpx;
  }
  
  .location-info {
    .coords {
      font-size: 28rpx;
      color: #333;
      display: block;
      margin-bottom: 12rpx;
    }
    
    .address {
      font-size: 26rpx;
      color: #666;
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

.char-count {
  display: block;
  text-align: right;
  font-size: 24rpx;
  color: #999;
  margin-top: 12rpx;
}

.record-info {
  .info-row {
    display: flex;
    margin-bottom: 20rpx;
    
    .label {
      font-size: 28rpx;
      color: #999;
      width: 140rpx;
      flex-shrink: 0;
    }
    
    .value {
      font-size: 28rpx;
      color: #333;
      flex: 1;
    }
  }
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
  
  .save-btn {
    width: 100%;
    height: 96rpx;
    line-height: 96rpx;
    background: linear-gradient(135deg, #2979ff 0%, #1565c0 100%);
    color: #fff;
    font-size: 32rpx;
    font-weight: 500;
    border-radius: 48rpx;
    
    &[disabled] {
      opacity: 0.5;
    }
    
    &::after {
      border: none;
    }
  }
}

.hidden-canvas {
  position: absolute;
  left: -9999px;
  top: -9999px;
  width: 1px;
  height: 1px;
  opacity: 0;
}
</style>
