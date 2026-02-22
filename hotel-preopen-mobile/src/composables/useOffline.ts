import { ref } from 'vue'
import { STORAGE_KEYS, OFFLINE_CONFIG } from '@/utils/constants'
import type { OfflineDataItem, OfflineDataType, NetworkStatus } from '@/types'

const isOnline = ref(true)
const networkType = ref<NetworkStatus['networkType']>('unknown')
const pendingSyncCount = ref(0)
const isSyncing = ref(false)

export const useOffline = () => {
  // 初始化网络监听
  const initNetworkListener = () => {
    // 获取初始网络状态
    uni.getNetworkType({
      success: (res) => {
        networkType.value = res.networkType as NetworkStatus['networkType']
        isOnline.value = res.networkType !== 'none'
      }
    })
    
    // 监听网络状态变化
    uni.onNetworkStatusChange((res) => {
      isOnline.value = res.isConnected
      networkType.value = res.networkType as NetworkStatus['networkType']
      
      if (res.isConnected) {
        // 网络恢复，自动同步
        console.log('Network recovered, starting auto sync...')
        autoSync()
      }
    })
    
    // 更新待同步数量
    updatePendingCount()
  }
  
  // 保存离线数据
  const saveOfflineData = (type: OfflineDataType, data: unknown): string => {
    try {
      const id = generateId()
      const item: OfflineDataItem = {
        id,
        type,
        data,
        createTime: Date.now(),
        retryCount: 0
      }
      
      const offlineData = getOfflineDataList()
      
      // 检查是否超过最大数量
      if (offlineData.length >= OFFLINE_CONFIG.MAX_OFFLINE_ITEMS) {
        // 删除最旧的数据
        offlineData.shift()
      }
      
      offlineData.push(item)
      uni.setStorageSync(STORAGE_KEYS.OFFLINE_DATA, offlineData)
      
      updatePendingCount()
      
      return id
    } catch (error) {
      console.error('Save offline data failed:', error)
      throw error
    }
  }
  
  // 获取离线数据列表
  const getOfflineDataList = (): OfflineDataItem[] => {
    try {
      return uni.getStorageSync(STORAGE_KEYS.OFFLINE_DATA) as OfflineDataItem[] || []
    } catch (error) {
      return []
    }
  }
  
  // 删除离线数据
  const removeOfflineData = (id: string): void => {
    try {
      const offlineData = getOfflineDataList()
      const index = offlineData.findIndex(item => item.id === id)
      if (index > -1) {
        offlineData.splice(index, 1)
        uni.setStorageSync(STORAGE_KEYS.OFFLINE_DATA, offlineData)
        updatePendingCount()
      }
    } catch (error) {
      console.error('Remove offline data failed:', error)
    }
  }
  
  // 更新重试次数
  const updateRetryCount = (id: string): void => {
    try {
      const offlineData = getOfflineDataList()
      const item = offlineData.find(item => item.id === id)
      if (item) {
        item.retryCount++
        uni.setStorageSync(STORAGE_KEYS.OFFLINE_DATA, offlineData)
      }
    } catch (error) {
      console.error('Update retry count failed:', error)
    }
  }
  
  // 更新待同步数量
  const updatePendingCount = () => {
    const offlineData = getOfflineDataList()
    pendingSyncCount.value = offlineData.length
  }
  
  // 自动同步
  const autoSync = async (): Promise<void> => {
    if (isSyncing.value || !isOnline.value) return
    
    const offlineData = getOfflineDataList()
    if (offlineData.length === 0) return
    
    isSyncing.value = true
    
    try {
      for (const item of offlineData) {
        // 超过最大重试次数的数据跳过
        if (item.retryCount >= OFFLINE_CONFIG.MAX_RETRY_COUNT) {
          console.warn(`Item ${item.id} exceeded max retry count`)
          continue
        }
        
        try {
          await syncItem(item)
          removeOfflineData(item.id)
        } catch (error) {
          updateRetryCount(item.id)
          console.error(`Sync item ${item.id} failed:`, error)
        }
      }
    } finally {
      isSyncing.value = false
      updatePendingCount()
    }
  }
  
  // 同步单个项目
  const syncItem = async (item: OfflineDataItem): Promise<void> => {
    switch (item.type) {
      case 'inspection':
        await syncInspection(item.data)
        break
      case 'task':
        await syncTask(item.data)
        break
      case 'material':
        await syncMaterial(item.data)
        break
      default:
        throw new Error(`Unknown offline data type: ${item.type}`)
    }
  }
  
  // 同步巡检数据
  const syncInspection = async (data: unknown): Promise<void> => {
    const { uploadInspectionRecord } = await import('./useInspection')
    await uploadInspectionRecord(data as Parameters<typeof uploadInspectionRecord>[0])
  }
  
  // 同步任务数据
  const syncTask = async (data: unknown): Promise<void> => {
    // 动态导入避免循环依赖
    const { completeTask } = await import('@/utils/request')
    await completeTask(data as { taskId: string; remark?: string })
  }
  
  // 同步物资数据
  const syncMaterial = async (data: unknown): Promise<void> => {
    const { receiveMaterial } = await import('@/utils/request')
    await receiveMaterial(data as { materialId: string; receiverId: string })
  }
  
  // 手动触发同步
  const manualSync = async (): Promise<{ success: boolean; message: string }> => {
    if (!isOnline.value) {
      return { success: false, message: '当前处于离线状态' }
    }
    
    const offlineData = getOfflineDataList()
    if (offlineData.length === 0) {
      return { success: true, message: '没有待同步的数据' }
    }
    
    uni.showLoading({ title: '同步中...' })
    
    try {
      await autoSync()
      uni.hideLoading()
      return { success: true, message: '同步完成' }
    } catch (error) {
      uni.hideLoading()
      return { success: false, message: '同步失败，请重试' }
    }
  }
  
  // 生成唯一ID
  const generateId = (): string => {
    return `${Date.now()}-${Math.random().toString(36).substr(2, 9)}`
  }
  
  // 清除所有离线数据
  const clearAllOfflineData = (): void => {
    uni.removeStorageSync(STORAGE_KEYS.OFFLINE_DATA)
    updatePendingCount()
  }
  
  // 获取同步状态
  const getSyncStatus = () => {
    return {
      isOnline: isOnline.value,
      networkType: networkType.value,
      pendingCount: pendingSyncCount.value,
      isSyncing: isSyncing.value
    }
  }
  
  return {
    isOnline,
    networkType,
    pendingSyncCount,
    isSyncing,
    initNetworkListener,
    saveOfflineData,
    getOfflineDataList,
    removeOfflineData,
    autoSync,
    manualSync,
    clearAllOfflineData,
    getSyncStatus
  }
}
