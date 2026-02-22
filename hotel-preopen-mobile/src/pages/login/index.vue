<template>
  <view class="login-page">
    <view class="login-header">
      <image class="logo" src="/static/logo.png" mode="aspectFit" />
      <text class="title">酒店筹开管理系统</text>
      <text class="subtitle">移动端工作台</text>
    </view>
    
    <view class="login-form">
      <view class="form-item">
        <text class="label">手机号</text>
        <input
          v-model="form.phone"
          type="number"
          maxlength="11"
          placeholder="请输入手机号"
          class="input"
        />
      </view>
      
      <view class="form-item">
        <text class="label">验证码</text>
        <view class="code-input-wrapper">
          <input
            v-model="form.code"
            type="number"
            maxlength="6"
            placeholder="请输入验证码"
            class="input code-input"
          />
          <button 
            class="code-btn" 
            :disabled="countdown > 0 || !isPhoneValid"
            @click="handleSendCode"
          >
            {{ countdown > 0 ? `${countdown}s后重试` : '获取验证码' }}
          </button>
        </view>
      </view>
      
      <button 
        class="login-btn" 
        :disabled="!isFormValid || isLoading"
        :loading="isLoading"
        @click="handleLogin"
      >
        登录
      </button>
    </view>
    
    <view class="login-footer">
      <text class="tips">登录即表示您同意我们的服务条款和隐私政策</text>
    </view>
  </view>
</template>

<script setup lang="ts">
import { ref, computed } from 'vue'
import { useAuth } from '@/composables/useAuth'

const { login, sendVerifyCode } = useAuth()

// 表单数据
const form = ref({
  phone: '',
  code: ''
})

const isLoading = ref(false)
const countdown = ref(0)

// 计算属性
const isPhoneValid = computed(() => {
  return /^1[3-9]\d{9}$/.test(form.value.phone)
})

const isFormValid = computed(() => {
  return isPhoneValid.value && /^\d{6}$/.test(form.value.code)
})

// 发送验证码
const handleSendCode = async () => {
  if (countdown.value > 0) return
  
  const success = await sendVerifyCode(form.value.phone)
  if (success) {
    startCountdown()
  }
}

// 开始倒计时
const startCountdown = () => {
  countdown.value = 60
  const timer = setInterval(() => {
    countdown.value--
    if (countdown.value <= 0) {
      clearInterval(timer)
    }
  }, 1000)
}

// 登录
const handleLogin = async () => {
  if (!isFormValid.value) return
  
  isLoading.value = true
  const success = await login({
    phone: form.value.phone,
    code: form.value.code
  })
  isLoading.value = false
  
  if (!success) {
    form.value.code = ''
  }
}
</script>

<style lang="scss" scoped>
.login-page {
  min-height: 100vh;
  background: linear-gradient(135deg, #2979ff 0%, #1565c0 100%);
  padding: 80rpx 40rpx;
  box-sizing: border-box;
}

.login-header {
  display: flex;
  flex-direction: column;
  align-items: center;
  margin-bottom: 80rpx;
  
  .logo {
    width: 160rpx;
    height: 160rpx;
    margin-bottom: 30rpx;
    background: #fff;
    border-radius: 40rpx;
  }
  
  .title {
    font-size: 48rpx;
    font-weight: bold;
    color: #fff;
    margin-bottom: 16rpx;
  }
  
  .subtitle {
    font-size: 28rpx;
    color: rgba(255, 255, 255, 0.8);
  }
}

.login-form {
  background: #fff;
  border-radius: 24rpx;
  padding: 60rpx 40rpx;
  box-shadow: 0 8rpx 32rpx rgba(0, 0, 0, 0.1);
}

.form-item {
  margin-bottom: 40rpx;
  
  .label {
    display: block;
    font-size: 28rpx;
    color: #333;
    margin-bottom: 16rpx;
    font-weight: 500;
  }
  
  .input {
    height: 96rpx;
    background: #f5f5f5;
    border-radius: 16rpx;
    padding: 0 32rpx;
    font-size: 32rpx;
    color: #333;
  }
}

.code-input-wrapper {
  display: flex;
  align-items: center;
  
  .code-input {
    flex: 1;
    margin-right: 20rpx;
  }
  
  .code-btn {
    width: 200rpx;
    height: 96rpx;
    line-height: 96rpx;
    background: #2979ff;
    color: #fff;
    font-size: 26rpx;
    border-radius: 16rpx;
    padding: 0;
    margin: 0;
    
    &[disabled] {
      background: #ccc;
    }
    
    &::after {
      border: none;
    }
  }
}

.login-btn {
  margin-top: 60rpx;
  height: 100rpx;
  line-height: 100rpx;
  background: linear-gradient(135deg, #2979ff 0%, #1565c0 100%);
  color: #fff;
  font-size: 34rpx;
  font-weight: 500;
  border-radius: 50rpx;
  
  &[disabled] {
    opacity: 0.6;
  }
  
  &::after {
    border: none;
  }
}

.login-footer {
  margin-top: 60rpx;
  text-align: center;
  
  .tips {
    font-size: 24rpx;
    color: rgba(255, 255, 255, 0.6);
  }
}
</style>
