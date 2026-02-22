<template>
  <view class="material-page">
    <!-- 顶部扫码区域 -->
    <view class="scan-section">
      <view class="scan-card" @click="handleScan">
        <view class="scan-icon">
          <text class="iconfont">&#xe60c;</text>
        </view>
        <text class="scan-title">扫码签收</text>
        <text class="scan-desc">扫描二维码或条形码进行物资签收</text>
      </view>
    </view>
    
    <!-- 筛选标签 -->
    <view class="filter-section">
      <view 
        v-for="tab in statusTabs" 
        :key="tab.value"
        class="filter-tab"
        :class="{ active: currentTab === tab.value }"
        @click="currentTab = tab.value"
      >
        {{ tab.label }}
        <text v-if="tab.count > 0" class="badge">{{ tab.count }}</text>
      </view>
    </view>
    
    <!-- 物资列表 -->
    <scroll-view 
      class="material-list" 
      scroll-y
      refresher-enabled
      :refresher-triggered="isRefreshing"
      @refresherrefresh="onRefresh"
      @scrolltolower="onLoadMore"
    >
      <view 
        v-for="item in filteredMaterials" 
        :key="item.id"
        class="material-card"
        :class="item.status"
        @click="handleItemClick(item)"
      >
        <view class="card-header">
          <view class="code-wrapper">
            <text class="code-label">物资编码:</text>
            <text class="code-value">{{ item.code }}</text>
          </view>
          <text class="status-badge" :class="item.status">
            {{ statusText[item.status] }}
          </text>
        </view>
        
        <view class="card-body">
          <text class="material-name">{{ item.name }}</text>
          <text class="material-spec">{{ item.specification }}</text>
          
          <view class="quantity-row">
            <text class="quantity">
              <text class="label">数量:</text>
              <text class="value">{{ item.quantity }} {{ item.unit }}</text>
            </text>
            <text class="supplier">{{ item.supplier }}</text>
          </view>
        </view>
        
        <view class="card-footer">
          <view class="project-info">
            <text class="iconfont">&#xe604;</text>
            <text class="project-name">{{ item.projectName }}</text>
          </view>
          
          <button 
            v-if="item.status === 'shipped'"
            class="receive-btn"
            @click.stop="handleReceive(item)"
          >
            确认签收
          </button>
          <text v-else-if="item.status === 'received'" class="receive-time">
            签收于 {{ formatDate(item.receiveTime || '') }}
          </text>
        </view>
        
        <!-- 二维码预览 -->
        <view class="qr-preview" @click.stop="showQRCode(item.qrCode)">
          <image src="/static/qrcode.png" mode="aspectFit" />
        </view>
      </view>
      
      <view v-if="filteredMaterials.length === 0" class="empty-state">
        <image src="/static/empty.png" mode="aspectFit" />
        <text>暂无{{ currentTab === 'all' ? '' : statusText[currentTab] }}物资</text>
      </view>
      
      <uni-load-more v-if="filteredMaterials.length > 0" :status="loadMoreStatus" />
    </scroll-view>
    
    <!-- 签收确认弹窗 -->
    <uni-popup ref="receivePopup" type="center">
      <view class="receive-modal">
        <view class="modal-header">
          <text class="title">确认签收</text>
          <text class="close" @click="closeModal">&#xe607;</text>
        </view>
        
        <view v-if="selectedMaterial" class="modal-body">
          <view class="material-info">
            <text class="name">{{ selectedMaterial.name }}</text>
            <text class="spec">{{ selectedMaterial.specification }}</text>
            <view class="info-row">
              <text class="label">数量:</text>
              <text class="value">{{ selectedMaterial.quantity }} {{ selectedMaterial.unit }}</text>
            </view>
            <view class="info-row">
              <text class="label">供应商:</text>
              <text class="value">{{ selectedMaterial.supplier }}</text>
            </view>
          </view>
          
          <view class="confirm-section">
            <text class="confirm-text">请确认物资数量和质量无误后再签收</text>
            <checkbox-group @change="handleConfirmChange">
              <label class="checkbox-label">
                <checkbox :checked="isConfirmed" />
                <text>我已确认物资信息无误</text>
              </label>
            </checkbox-group>
          </view>
        </view>
        
        <view class="modal-footer">
          <button class="cancel-btn" @click="closeModal">取消</button>
          <button 
            class="confirm-btn" 
            :disabled="!isConfirmed"
            :loading="isSubmitting"
            @click="submitReceive"
          >
            确认签收
          </button>
        </view>
      </view>
    </uni-popup>
  </view>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { get, post } from '@/utils/request'
import { useOffline } from '@/composables/useOffline'
import type { MaterialItem, PaginationResult } from '@/types'

const { saveOfflineData, isOnline } = useOffline()

const materials = ref<MaterialItem[]>([])
const currentTab = ref('all')
const isRefreshing = ref(false)
const loadMoreStatus = ref('more')
const page = ref(1)
const pageSize = 10
const receivePopup = ref<any>(null)
const selectedMaterial = ref<MaterialItem | null>(null)
const isConfirmed = ref(false)
const isSubmitting = ref(false)

const statusTabs = computed(() => [
  { label: '全部', value: 'all', count: 0 },
  { label: '待签收', value: 'shipped', count: materials.value.filter(m => m.status === 'shipped').length },
  { label: '已签收', value: 'received', count: materials.value.filter(m => m.status === 'received').length }
])

const statusText: Record<string, string> = {
  pending: '待发货',
  shipped: '待签收',
  received: '已签收',
  rejected: '已拒收'
}

const filteredMaterials = computed(() => {
  if (currentTab.value === 'all') {
    return materials.value
  }
  return materials.value.filter(item => item.status === currentTab.value)
})

// 加载物资列表
const loadMaterials = async (isRefresh = false) => {
  try {
    if (isRefresh) {
      page.value = 1
    }
    
    const result = await get<PaginationResult<MaterialItem>>('/api/materials', {
      page: page.value,
      pageSize,
      status: currentTab.value === 'all' ? undefined : currentTab.value
    })
    
    if (isRefresh) {
      materials.value = result.list
    } else {
      materials.value.push(...result.list)
    }
    
    loadMoreStatus.value = result.list.length < pageSize ? 'noMore' : 'more'
  } catch (error) {
    console.error('Load materials failed:', error)
    
    // 模拟数据
    materials.value = [
      {
        id: '1',
        code: 'MAT-2025-001',
        name: '卫生间瓷砖',
        specification: '300x600mm 白色',
        quantity: 200,
        unit: '箱',
        supplier: '马可波罗瓷砖',
        projectId: 'p1',
        projectName: '上海虹桥项目',
        status: 'shipped',
        shipTime: '2025-02-20',
        qrCode: 'QR001'
      },
      {
        id: '2',
        code: 'MAT-2025-002',
        name: '客房灯具套装',
        specification: '吸顶灯+床头灯+镜前灯',
        quantity: 150,
        unit: '套',
        supplier: '欧普照明',
        projectId: 'p1',
        projectName: '上海虹桥项目',
        status: 'received',
        shipTime: '2025-02-18',
        receiveTime: '2025-02-19',
        receiverId: 'u1',
        receiverName: '张工',
        qrCode: 'QR002'
      },
      {
        id: '3',
        code: 'MAT-2025-003',
        name: '防火门',
        specification: '甲级防火门 2100x900mm',
        quantity: 50,
        unit: '樘',
        supplier: '盼盼安全门',
        projectId: 'p2',
        projectName: '杭州西湖项目',
        status: 'shipped',
        shipTime: '2025-02-21',
        qrCode: 'QR003'
      }
    ]
  }
}

// 下拉刷新
const onRefresh = async () => {
  isRefreshing.value = true
  await loadMaterials(true)
  isRefreshing.value = false
}

// 加载更多
const onLoadMore = async () => {
  if (loadMoreStatus.value === 'noMore') return
  
  page.value++
  loadMoreStatus.value = 'loading'
  await loadMaterials()
}

// 格式化日期
const formatDate = (dateStr: string) => {
  if (!dateStr) return '-'
  const date = new Date(dateStr)
  return `${date.getMonth() + 1}/${date.getDate()}`
}

// 处理扫码
const handleScan = () => {
  uni.scanCode({
    scanType: ['qrCode', 'barCode'],
    success: (res) => {
      console.log('扫码结果:', res.result)
      // 根据扫码结果查找物资
      const material = materials.value.find(m => m.qrCode === res.result || m.code === res.result)
      if (material) {
        handleReceive(material)
      } else {
        uni.showToast({ title: '未找到对应物资', icon: 'none' })
      }
    },
    fail: () => {
      uni.showToast({ title: '扫码失败', icon: 'none' })
    }
  })
}

// 处理签收
const handleReceive = (item: MaterialItem) => {
  if (item.status !== 'shipped') {
    uni.showToast({ title: '该物资不可签收', icon: 'none' })
    return
  }
  
  selectedMaterial.value = item
  isConfirmed.value = false
  receivePopup.value?.open()
}

// 关闭弹窗
const closeModal = () => {
  receivePopup.value?.close()
  selectedMaterial.value = null
  isConfirmed.value = false
}

// 确认状态变化
const handleConfirmChange = (e: any) => {
  isConfirmed.value = e.detail.value.length > 0
}

// 提交签收
const submitReceive = async () => {
  if (!selectedMaterial.value || !isConfirmed.value) return
  
  try {
    isSubmitting.value = true
    
    const data = {
      materialId: selectedMaterial.value.id,
      receiveTime: new Date().toISOString()
    }
    
    if (isOnline.value) {
      await post('/api/materials/receive', data)
    } else {
      saveOfflineData('material', data)
    }
    
    uni.showToast({
      title: isOnline.value ? '签收成功' : '已保存到本地',
      icon: 'success'
    })
    
    closeModal()
    
    // 刷新列表
    setTimeout(() => {
      loadMaterials(true)
    }, 1000)
  } catch (error) {
    console.error('Receive material failed:', error)
    uni.showToast({ title: '签收失败', icon: 'none' })
  } finally {
    isSubmitting.value = false
  }
}

// 处理物资项点击
const handleItemClick = (item: MaterialItem) => {
  // 可以跳转到详情页
  console.log('Material clicked:', item)
}

// 显示二维码
const showQRCode = (qrCode: string) => {
  uni.previewImage({
    urls: [`https://api.qrserver.com/v1/create-qr-code/?size=300x300&data=${qrCode}`]
  })
}

onMounted(() => {
  loadMaterials()
  
  // 检查是否有扫码传入的参数
  const pages = getCurrentPages()
  const currentPage = pages[pages.length - 1]
  const query = currentPage.$page?.options || {}
  
  if (query.code) {
    const material = materials.value.find(m => m.qrCode === query.code || m.code === query.code)
    if (material) {
      handleReceive(material)
    }
  }
})
</script>

<style lang="scss" scoped>
.material-page {
  min-height: 100vh;
  background: #f5f5f5;
}

.scan-section {
  background: linear-gradient(135deg, #2979ff 0%, #1565c0 100%);
  padding: 40rpx;
  
  .scan-card {
    background: rgba(255, 255, 255, 0.15);
    border: 2rpx dashed rgba(255, 255, 255, 0.5);
    border-radius: 24rpx;
    padding: 60rpx;
    text-align: center;
    
    .scan-icon {
      width: 120rpx;
      height: 120rpx;
      background: rgba(255, 255, 255, 0.2);
      border-radius: 60rpx;
      display: flex;
      align-items: center;
      justify-content: center;
      margin: 0 auto 30rpx;
      
      .iconfont {
        font-size: 60rpx;
        color: #fff;
      }
    }
    
    .scan-title {
      font-size: 36rpx;
      font-weight: bold;
      color: #fff;
      display: block;
      margin-bottom: 16rpx;
    }
    
    .scan-desc {
      font-size: 26rpx;
      color: rgba(255, 255, 255, 0.8);
    }
  }
}

.filter-section {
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
    
    .badge {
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

.material-list {
  height: calc(100vh - 400rpx);
  padding: 20rpx;
  box-sizing: border-box;
}

.material-card {
  background: #fff;
  border-radius: 20rpx;
  padding: 30rpx;
  margin-bottom: 20rpx;
  box-shadow: 0 2rpx 12rpx rgba(0, 0, 0, 0.06);
  position: relative;
  overflow: hidden;
  
  &.received {
    opacity: 0.7;
  }
  
  .card-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 20rpx;
    
    .code-wrapper {
      .code-label {
        font-size: 24rpx;
        color: #999;
        margin-right: 12rpx;
      }
      
      .code-value {
        font-size: 26rpx;
        color: #666;
        font-family: monospace;
      }
    }
    
    .status-badge {
      font-size: 24rpx;
      padding: 8rpx 20rpx;
      border-radius: 8rpx;
      
      &.shipped {
        background: #e6f7ff;
        color: #2979ff;
      }
      
      &.received {
        background: #e6f7ed;
        color: #07c160;
      }
      
      &.rejected {
        background: #fff1f0;
        color: #ff4d4f;
      }
    }
  }
  
  .card-body {
    margin-bottom: 24rpx;
    
    .material-name {
      font-size: 32rpx;
      font-weight: 500;
      color: #333;
      display: block;
      margin-bottom: 12rpx;
    }
    
    .material-spec {
      font-size: 26rpx;
      color: #666;
      display: block;
      margin-bottom: 16rpx;
    }
    
    .quantity-row {
      display: flex;
      justify-content: space-between;
      align-items: center;
      
      .quantity {
        .label {
          font-size: 26rpx;
          color: #999;
          margin-right: 12rpx;
        }
        
        .value {
          font-size: 32rpx;
          font-weight: bold;
          color: #2979ff;
        }
      }
      
      .supplier {
        font-size: 24rpx;
        color: #999;
      }
    }
  }
  
  .card-footer {
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding-top: 20rpx;
    border-top: 1rpx solid #f0f0f0;
    
    .project-info {
      display: flex;
      align-items: center;
      
      .iconfont {
        font-size: 28rpx;
        color: #999;
        margin-right: 8rpx;
      }
      
      .project-name {
        font-size: 26rpx;
        color: #666;
      }
    }
    
    .receive-btn {
      margin: 0;
      padding: 12rpx 32rpx;
      font-size: 26rpx;
      border-radius: 30rpx;
      background: #07c160;
      color: #fff;
      line-height: 1.5;
      
      &::after {
        border: none;
      }
    }
    
    .receive-time {
      font-size: 24rpx;
      color: #999;
    }
  }
  
  .qr-preview {
    position: absolute;
    top: 30rpx;
    right: 30rpx;
    width: 80rpx;
    height: 80rpx;
    opacity: 0.3;
    
    image {
      width: 100%;
      height: 100%;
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

.receive-modal {
  width: 640rpx;
  background: #fff;
  border-radius: 24rpx;
  overflow: hidden;
  
  .modal-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding: 40rpx;
    border-bottom: 1rpx solid #f0f0f0;
    
    .title {
      font-size: 36rpx;
      font-weight: bold;
      color: #333;
    }
    
    .close {
      font-size: 40rpx;
      color: #999;
    }
  }
  
  .modal-body {
    padding: 40rpx;
    
    .material-info {
      background: #f5f5f5;
      border-radius: 16rpx;
      padding: 30rpx;
      margin-bottom: 30rpx;
      
      .name {
        font-size: 32rpx;
        font-weight: 500;
        color: #333;
        display: block;
        margin-bottom: 12rpx;
      }
      
      .spec {
        font-size: 26rpx;
        color: #666;
        display: block;
        margin-bottom: 20rpx;
      }
      
      .info-row {
        display: flex;
        margin-bottom: 12rpx;
        
        .label {
          font-size: 26rpx;
          color: #999;
          width: 120rpx;
        }
        
        .value {
          font-size: 26rpx;
          color: #333;
          flex: 1;
        }
      }
    }
    
    .confirm-section {
      .confirm-text {
        font-size: 28rpx;
        color: #ff4d4f;
        margin-bottom: 20rpx;
        display: block;
      }
      
      .checkbox-label {
        display: flex;
        align-items: center;
        font-size: 28rpx;
        color: #333;
        
        checkbox {
          margin-right: 12rpx;
        }
      }
    }
  }
  
  .modal-footer {
    display: flex;
    padding: 30rpx 40rpx;
    border-top: 1rpx solid #f0f0f0;
    gap: 20rpx;
    
    button {
      flex: 1;
      height: 88rpx;
      line-height: 88rpx;
      font-size: 30rpx;
      border-radius: 44rpx;
      margin: 0;
      
      &::after {
        border: none;
      }
    }
    
    .cancel-btn {
      background: #f5f5f5;
      color: #666;
    }
    
    .confirm-btn {
      background: #07c160;
      color: #fff;
      
      &[disabled] {
        background: #ccc;
      }
    }
  }
}
</style>
