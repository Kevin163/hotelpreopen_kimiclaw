import { ref } from 'vue'
import { STORAGE_KEYS, CACHE_TIME } from '@/utils/constants'
import type { LocationInfo } from '@/types'

const currentLocation = ref<LocationInfo | null>(null)
const isLocating = ref(false)

export const useLocation = () => {
  // 获取当前位置
  const getCurrentLocation = async (): Promise<LocationInfo | null> => {
    try {
      isLocating.value = true
      
      // 检查定位权限
      const authSetting = await getSetting()
      if (!authSetting['scope.userLocation']) {
        // 请求权限
        await authorize('scope.userLocation')
      }
      
      const location = await new Promise<UniApp.GetLocationSuccess>((resolve, reject) => {
        uni.getLocation({
          type: 'gcj02', // 国测局坐标系
          isHighAccuracy: true,
          highAccuracyExpireTime: 5000,
          success: resolve,
          fail: reject
        })
      })
      
      // 获取地址信息
      const address = await getAddress(location.latitude, location.longitude)
      
      const locationInfo: LocationInfo = {
        latitude: location.latitude,
        longitude: location.longitude,
        accuracy: location.accuracy,
        address,
        timestamp: Date.now()
      }
      
      currentLocation.value = locationInfo
      
      // 缓存位置信息
      uni.setStorageSync(STORAGE_KEYS.LOCATION_CACHE, {
        data: locationInfo,
        expireTime: Date.now() + CACHE_TIME.LOCATION
      })
      
      return locationInfo
    } catch (error) {
      console.error('Get location failed:', error)
      uni.showToast({ title: '定位失败', icon: 'none' })
      
      // 尝试读取缓存
      return getCachedLocation()
    } finally {
      isLocating.value = false
    }
  }
  
  // 获取设置
  const getSetting = (): Promise<UniAuthSetting> => {
    return new Promise((resolve) => {
      uni.getSetting({
        success: (res) => resolve(res.authSetting)
      })
    })
  }
  
  // 授权
  const authorize = (scope: string): Promise<void> => {
    return new Promise((resolve, reject) => {
      uni.authorize({
        scope,
        success: () => resolve(),
        fail: () => {
          // 引导用户去设置页面开启权限
          uni.showModal({
            title: '需要定位权限',
            content: '请允许使用定位功能以获取准确位置',
            success: (res) => {
              if (res.confirm) {
                uni.openSetting()
              }
              reject(new Error('Location permission denied'))
            }
          })
        }
      })
    })
  }
  
  // 获取地址名称
  const getAddress = async (latitude: number, longitude: number): Promise<string> => {
    try {
      const res = await new Promise<UniApp.GetLocationSuccess & { address?: UniApp.Address }>((resolve, reject) => {
        uni.getLocation({
          type: 'gcj02',
          altitude: false,
          geocode: true,
          success: resolve,
          fail: reject
        })
      })
      
      if (res.address) {
        const { province, city, district, street, streetNum } = res.address
        return `${province}${city}${district}${street}${streetNum || ''}`
      }
      return ''
    } catch (error) {
      return ''
    }
  }
  
  // 获取缓存的位置
  const getCachedLocation = (): LocationInfo | null => {
    try {
      const cached = uni.getStorageSync(STORAGE_KEYS.LOCATION_CACHE) as {
        data: LocationInfo
        expireTime: number
      } | undefined
      
      if (cached && cached.expireTime > Date.now()) {
        return cached.data
      }
      return null
    } catch (error) {
      return null
    }
  }
  
  // 开始持续定位
  const startLocationUpdate = (callback?: (location: LocationInfo) => void): void => {
    uni.startLocationUpdate({
      type: 'gcj02',
      success: () => {
        uni.onLocationChange((res) => {
          const locationInfo: LocationInfo = {
            latitude: res.latitude,
            longitude: res.longitude,
            accuracy: res.accuracy,
            timestamp: Date.now()
          }
          currentLocation.value = locationInfo
          callback?.(locationInfo)
        })
      },
      fail: (err) => {
        console.error('Start location update failed:', err)
      }
    })
  }
  
  // 停止持续定位
  const stopLocationUpdate = (): void => {
    uni.stopLocationUpdate()
    uni.offLocationChange()
  }
  
  // 监听位置变化
  const onLocationChange = (callback: (location: LocationInfo) => void): void => {
    uni.onLocationChange((res) => {
      const locationInfo: LocationInfo = {
        latitude: res.latitude,
        longitude: res.longitude,
        accuracy: res.accuracy,
        timestamp: Date.now()
      }
      currentLocation.value = locationInfo
      callback(locationInfo)
    })
  }
  
  // 计算两点距离（米）
  const calculateDistance = (
    lat1: number, 
    lng1: number, 
    lat2: number, 
    lng2: number
  ): number => {
    const radLat1 = (lat1 * Math.PI) / 180
    const radLat2 = (lat2 * Math.PI) / 180
    const a = radLat1 - radLat2
    const b = ((lng1 * Math.PI) / 180) - ((lng2 * Math.PI) / 180)
    
    const s = 2 * Math.asin(
      Math.sqrt(
        Math.pow(Math.sin(a / 2), 2) +
        Math.cos(radLat1) * Math.cos(radLat2) * Math.pow(Math.sin(b / 2), 2)
      )
    )
    
    return s * 6378137 // 地球半径（米）
  }
  
  // 检查是否在指定范围内
  const isInRange = (
    currentLat: number,
    currentLng: number,
    targetLat: number,
    targetLng: number,
    range: number = 500 // 默认500米
  ): boolean => {
    const distance = calculateDistance(currentLat, currentLng, targetLat, targetLng)
    return distance <= range
  }
  
  return {
    currentLocation,
    isLocating,
    getCurrentLocation,
    getCachedLocation,
    startLocationUpdate,
    stopLocationUpdate,
    onLocationChange,
    calculateDistance,
    isInRange
  }
}
