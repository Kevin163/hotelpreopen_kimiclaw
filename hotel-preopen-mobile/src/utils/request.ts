import { useAuth } from '@/composables/useAuth'
import type { ApiResponse } from '@/types'

const BASE_URL = 'https://api.hotel-preopen.example.com'
const TIMEOUT = 30000

// 请求拦截器
const requestInterceptor = (options: UniApp.RequestOptions): UniApp.RequestOptions => {
  const { getToken } = useAuth()
  const token = getToken()
  
  return {
    ...options,
    header: {
      ...options.header,
      'Content-Type': 'application/json',
      'Authorization': token ? `Bearer ${token}` : '',
      'X-Request-Id': generateRequestId()
    }
  }
}

// 响应拦截器
const responseInterceptor = <T>(response: UniApp.RequestSuccessCallbackResult): ApiResponse<T> => {
  const data = response.data as ApiResponse<T>
  
  if (response.statusCode === 401) {
    const { logout } = useAuth()
    logout()
    uni.navigateTo({ url: '/pages/login/index' })
    throw new Error('登录已过期，请重新登录')
  }
  
  if (response.statusCode !== 200) {
    throw new Error(`HTTP Error: ${response.statusCode}`)
  }
  
  if (!data.success) {
    uni.showToast({
      title: data.message || '请求失败',
      icon: 'none'
    })
    throw new Error(data.message)
  }
  
  return data
}

// 生成请求ID
const generateRequestId = (): string => {
  return `${Date.now()}-${Math.random().toString(36).substr(2, 9)}`
}

// 统一请求方法
export const request = <T = unknown>(options: UniApp.RequestOptions): Promise<T> => {
  return new Promise((resolve, reject) => {
    const config = requestInterceptor({
      ...options,
      url: `${BASE_URL}${options.url}`,
      timeout: TIMEOUT
    })
    
    uni.request({
      ...config,
      success: (res) => {
        try {
          const data = responseInterceptor<T>(res)
          resolve(data.data)
        } catch (error) {
          reject(error)
        }
      },
      fail: (err) => {
        console.error('Request failed:', err)
        uni.showToast({
          title: '网络请求失败',
          icon: 'none'
        })
        reject(err)
      }
    })
  })
}

// GET 请求
export const get = <T = unknown>(url: string, params?: Record<string, unknown>): Promise<T> => {
  return request<T>({
    url,
    method: 'GET',
    data: params
  })
}

// POST 请求
export const post = <T = unknown>(url: string, data?: unknown): Promise<T> => {
  return request<T>({
    url,
    method: 'POST',
    data
  })
}

// PUT 请求
export const put = <T = unknown>(url: string, data?: unknown): Promise<T> => {
  return request<T>({
    url,
    method: 'PUT',
    data
  })
}

// DELETE 请求
export const del = <T = unknown>(url: string, params?: Record<string, unknown>): Promise<T> => {
  return request<T>({
    url,
    method: 'DELETE',
    data: params
  })
}

// 上传文件
export const uploadFile = <T = unknown>(
  url: string, 
  filePath: string, 
  formData?: Record<string, string>
): Promise<T> => {
  return new Promise((resolve, reject) => {
    const { getToken } = useAuth()
    const token = getToken()
    
    uni.uploadFile({
      url: `${BASE_URL}${url}`,
      filePath,
      name: 'file',
      formData,
      header: {
        'Authorization': token ? `Bearer ${token}` : ''
      },
      success: (res) => {
        if (res.statusCode === 200) {
          const data = JSON.parse(res.data) as ApiResponse<T>
          resolve(data.data)
        } else {
          reject(new Error(`Upload failed: ${res.statusCode}`))
        }
      },
      fail: reject
    })
  })
}

// 完成任务
export const completeTask = async (data: { taskId: string; remark?: string }): Promise<void> => {
  await post('/api/tasks/complete', data)
}

// 签收物资
export const receiveMaterial = async (data: { materialId: string; receiverId: string }): Promise<void> => {
  await post('/api/materials/receive', data)
}
