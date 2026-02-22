import { ref, computed } from 'vue'
import { post } from '@/utils/request'
import { STORAGE_KEYS, CACHE_TIME } from '@/utils/constants'
import type { UserInfo, LoginParams, LoginResult } from '@/types'

// 创建响应式状态
const userInfo = ref<UserInfo | null>(null)
const isLogin = computed(() => !!userInfo.value?.token)

export const useAuth = () => {
  // 初始化时从缓存读取
  const initAuth = () => {
    try {
      const cachedUser = uni.getStorageSync(STORAGE_KEYS.USER_INFO) as UserInfo | undefined
      const cachedToken = uni.getStorageSync(STORAGE_KEYS.TOKEN) as string | undefined
      
      if (cachedUser && cachedToken) {
        userInfo.value = { ...cachedUser, token: cachedToken }
      }
    } catch (error) {
      console.error('Init auth failed:', error)
    }
  }

  // 发送验证码
  const sendVerifyCode = async (phone: string): Promise<boolean> => {
    try {
      // 手机号验证
      if (!/^1[3-9]\d{9}$/.test(phone)) {
        uni.showToast({ title: '请输入正确的手机号', icon: 'none' })
        return false
      }
      
      await post('/api/auth/send-code', { phone })
      uni.showToast({ title: '验证码已发送', icon: 'success' })
      return true
    } catch (error) {
      console.error('Send code failed:', error)
      return false
    }
  }

  // 登录
  const login = async (params: LoginParams): Promise<boolean> => {
    try {
      // 参数校验
      if (!/^1[3-9]\d{9}$/.test(params.phone)) {
        uni.showToast({ title: '请输入正确的手机号', icon: 'none' })
        return false
      }
      
      if (!/^\d{6}$/.test(params.code)) {
        uni.showToast({ title: '请输入6位验证码', icon: 'none' })
        return false
      }
      
      uni.showLoading({ title: '登录中...' })
      
      const result = await post<LoginResult>('/api/auth/login', params)
      
      // 保存用户信息
      userInfo.value = result.userInfo
      
      // 持久化存储
      uni.setStorageSync(STORAGE_KEYS.TOKEN, result.token)
      uni.setStorageSync(STORAGE_KEYS.USER_INFO, result.userInfo)
      
      uni.hideLoading()
      uni.showToast({ title: '登录成功', icon: 'success' })
      
      // 跳转到工作台
      setTimeout(() => {
        uni.switchTab({ url: '/pages/dashboard/index' })
      }, 500)
      
      return true
    } catch (error) {
      uni.hideLoading()
      console.error('Login failed:', error)
      return false
    }
  }

  // 登出
  const logout = async (): Promise<void> => {
    try {
      await post('/api/auth/logout')
    } catch (error) {
      console.error('Logout api failed:', error)
    } finally {
      // 清除本地数据
      userInfo.value = null
      uni.removeStorageSync(STORAGE_KEYS.TOKEN)
      uni.removeStorageSync(STORAGE_KEYS.USER_INFO)
      
      // 跳转到登录页
      uni.navigateTo({ url: '/pages/login/index' })
    }
  }

  // 获取token
  const getToken = (): string | null => {
    return userInfo.value?.token || uni.getStorageSync(STORAGE_KEYS.TOKEN) || null
  }

  // 获取用户信息
  const getUserInfo = (): UserInfo | null => {
    return userInfo.value
  }

  // 检查登录状态
  const checkLogin = (): boolean => {
    if (!isLogin.value) {
      const token = uni.getStorageSync(STORAGE_KEYS.TOKEN)
      if (token) {
        initAuth()
        return true
      }
      return false
    }
    return true
  }

  // 更新用户信息
  const updateUserInfo = (newInfo: Partial<UserInfo>): void => {
    if (userInfo.value) {
      userInfo.value = { ...userInfo.value, ...newInfo }
      uni.setStorageSync(STORAGE_KEYS.USER_INFO, userInfo.value)
    }
  }

  // 刷新token
  const refreshToken = async (): Promise<boolean> => {
    try {
      const currentToken = getToken()
      if (!currentToken) return false
      
      const result = await post<{ token: string }>('/api/auth/refresh-token')
      
      if (userInfo.value) {
        userInfo.value.token = result.token
      }
      uni.setStorageSync(STORAGE_KEYS.TOKEN, result.token)
      
      return true
    } catch (error) {
      console.error('Refresh token failed:', error)
      logout()
      return false
    }
  }

  return {
    userInfo,
    isLogin,
    initAuth,
    login,
    logout,
    sendVerifyCode,
    getToken,
    getUserInfo,
    checkLogin,
    updateUserInfo,
    refreshToken
  }
}
