import { ref } from 'vue'
import { get, post, uploadFile } from '@/utils/request'
import { useLocation } from './useLocation'
import { useOffline } from './useOffline'
import { useAuth } from './useAuth'
import { generateInspectionWatermark, addWatermark, compressImage } from '@/utils/watermark'
import type { InspectionTask, InspectionRecord, InspectionImage, LocationInfo, PaginationParams, PaginationResult } from '@/types'

const inspectionTasks = ref<InspectionTask[]>([])
const currentRecord = ref<InspectionRecord | null>(null)
const isLoading = ref(false)

export const useInspection = () => {
  const { getCurrentLocation } = useLocation()
  const { saveOfflineData, isOnline } = useOffline()
  const { getUserInfo } = useAuth()
  
  // 获取巡检任务列表
  const fetchInspectionTasks = async (params?: PaginationParams & { status?: string }): Promise<PaginationResult<InspectionTask>> => {
    try {
      isLoading.value = true
      const result = await get<PaginationResult<InspectionTask>>('/api/inspection/tasks', params as Record<string, unknown>)
      inspectionTasks.value = result.list
      return result
    } catch (error) {
      console.error('Fetch inspection tasks failed:', error)
      throw error
    } finally {
      isLoading.value = false
    }
  }
  
  // 获取任务详情
  const fetchTaskDetail = async (taskId: string): Promise<InspectionTask> => {
    return get<InspectionTask>(`/api/inspection/tasks/${taskId}`)
  }
  
  // 拍照（调用原生相机，禁止相册选择）
  const takePhoto = async (): Promise<string | null> => {
    return new Promise((resolve, reject) => {
      uni.chooseImage({
        count: 1,
        sizeType: ['compressed'],
        sourceType: ['camera'], // 只允许相机，禁止相册
        success: async (res) => {
          try {
            const tempFilePath = res.tempFilePaths[0]
            
            // 压缩图片
            const compressedPath = await compressImage(tempFilePath)
            resolve(compressedPath)
          } catch (error) {
            reject(error)
          }
        },
        fail: (err) => {
          if (err.errMsg?.includes('cancel')) {
            resolve(null)
          } else {
            uni.showToast({ title: '拍照失败', icon: 'none' })
            reject(err)
          }
        }
      })
    })
  }
  
  // 创建巡检记录
  const createInspectionRecord = async (
    taskId: string,
    projectId: string
  ): Promise<InspectionRecord> => {
    const userInfo = getUserInfo()
    const location = await getCurrentLocation()
    
    if (!location) {
      throw new Error('无法获取位置信息')
    }
    
    const record: InspectionRecord = {
      id: generateId(),
      taskId,
      projectId,
      images: [],
      location,
      operatorId: userInfo?.id || '',
      operatorName: userInfo?.name || '',
      serverTime: new Date().toISOString(),
      createTime: new Date().toISOString(),
      isSynced: false
    }
    
    currentRecord.value = record
    return record
  }
  
  // 添加照片到巡检记录
  const addPhotoToRecord = async (photoPath: string): Promise<InspectionImage> => {
    if (!currentRecord.value) {
      throw new Error('请先创建巡检记录')
    }
    
    const userInfo = getUserInfo()
    const location = await getCurrentLocation()
    
    if (!location) {
      throw new Error('无法获取位置信息')
    }
    
    // 生成水印文本
    const watermarkText = generateInspectionWatermark(
      location,
      new Date().toISOString(),
      userInfo?.id || ''
    )
    
    // 添加水印
    const watermarkedPath = await addWatermark(photoPath, watermarkText)
    
    const image: InspectionImage = {
      id: generateId(),
      url: watermarkedPath,
      localPath: watermarkedPath,
      location,
      timestamp: Date.now()
    }
    
    currentRecord.value.images.push(image)
    return image
  }
  
  // 保存巡检记录
  const saveInspectionRecord = async (remark?: string): Promise<void> => {
    if (!currentRecord.value) {
      throw new Error('没有可保存的巡检记录')
    }
    
    if (currentRecord.value.images.length === 0) {
      throw new Error('请至少拍摄一张照片')
    }
    
    currentRecord.value.remark = remark
    
    if (isOnline.value) {
      // 在线状态，直接上传
      await uploadInspectionRecord(currentRecord.value)
    } else {
      // 离线状态，保存到本地
      saveOfflineData('inspection', currentRecord.value)
      uni.showToast({ title: '已保存至本地，联网后自动同步', icon: 'none' })
    }
    
    // 清除当前记录
    currentRecord.value = null
  }
  
  // 上传巡检记录
  const uploadInspectionRecord = async (record: InspectionRecord): Promise<void> => {
    try {
      uni.showLoading({ title: '上传中...' })
      
      // 先上传所有图片
      const uploadedImages: { id: string; url: string }[] = []
      
      for (const image of record.images) {
        const result = await uploadFile<{ url: string; id: string }>(
          '/api/inspection/upload-image',
          image.localPath || image.url,
          {
            taskId: record.taskId,
            projectId: record.projectId,
            latitude: String(image.location.latitude),
            longitude: String(image.location.longitude),
            timestamp: String(image.timestamp)
          }
        )
        uploadedImages.push(result)
      }
      
      // 上传巡检记录
      await post('/api/inspection/records', {
        taskId: record.taskId,
        projectId: record.projectId,
        images: uploadedImages,
        remark: record.remark,
        location: record.location,
        operatorId: record.operatorId,
        createTime: record.createTime
      })
      
      uni.hideLoading()
      uni.showToast({ title: '上传成功', icon: 'success' })
    } catch (error) {
      uni.hideLoading()
      console.error('Upload inspection record failed:', error)
      throw error
    }
  }
  
  // 获取历史巡检记录
  const fetchInspectionHistory = async (
    params: PaginationParams & { taskId?: string; projectId?: string }
  ): Promise<PaginationResult<InspectionRecord>> => {
    return get<PaginationResult<InspectionRecord>>('/api/inspection/records', params as Record<string, unknown>)
  }
  
  // 获取巡检记录详情
  const fetchRecordDetail = async (recordId: string): Promise<InspectionRecord> => {
    return get<InspectionRecord>(`/api/inspection/records/${recordId}`)
  }
  
  // 删除照片
  const removePhoto = (imageId: string): void => {
    if (!currentRecord.value) return
    
    const index = currentRecord.value.images.findIndex(img => img.id === imageId)
    if (index > -1) {
      currentRecord.value.images.splice(index, 1)
    }
  }
  
  // 清空当前记录
  const clearCurrentRecord = (): void => {
    currentRecord.value = null
  }
  
  // 生成唯一ID
  const generateId = (): string => {
    return `${Date.now()}-${Math.random().toString(36).substr(2, 9)}`
  }
  
  return {
    inspectionTasks,
    currentRecord,
    isLoading,
    fetchInspectionTasks,
    fetchTaskDetail,
    takePhoto,
    createInspectionRecord,
    addPhotoToRecord,
    saveInspectionRecord,
    uploadInspectionRecord,
    fetchInspectionHistory,
    fetchRecordDetail,
    removePhoto,
    clearCurrentRecord
  }
}
