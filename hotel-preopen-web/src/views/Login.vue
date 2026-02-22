<template>
  <div class="login-container">
    <div class="login-box">
      <div class="login-header">
        <el-icon :size="48" class="logo-icon"><OfficeBuilding /></el-icon>
        <h1 class="title">酒店筹建系统</h1>
        <p class="subtitle">Hotel Pre-opening Management System</p>
      </div>

      <el-form
        ref="loginFormRef"
        :model="loginForm"
        :rules="loginRules"
        class="login-form"
        @keyup.enter="handleLogin"
      >
        <el-form-item prop="username">
          <el-input
            v-model="loginForm.username"
            placeholder="用户名"
            size="large"
            :prefix-icon="User"
          />
        </el-form-item>

        <el-form-item prop="password">
          <el-input
            v-model="loginForm.password"
            type="password"
            placeholder="密码"
            size="large"
            :prefix-icon="Lock"
            show-password
          />
        </el-form-item>

        <el-form-item>
          <el-button
            type="primary"
            size="large"
            class="login-btn"
            :loading="loading"
            @click="handleLogin"
          >
            登 录
          </el-button>
        </el-form-item>
      </el-form>

      <div class="login-footer">
        <p>默认账号: admin / 密码: 123456</p>
      </div>
    </div>

    <div class="copyright">
      <p>© 2024 酒店筹建系统 版权所有</p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { OfficeBuilding, User, Lock } from '@element-plus/icons-vue';

const router = useRouter();
const loading = ref(false);
const loginFormRef = ref<any>(null);

const loginForm = reactive({
  username: 'admin',
  password: '123456'
});

const loginRules = {
  username: [
    { required: true, message: '请输入用户名', trigger: 'blur' }
  ],
  password: [
    { required: true, message: '请输入密码', trigger: 'blur' },
    { min: 6, message: '密码长度至少6位', trigger: 'blur' }
  ]
};

const handleLogin = async () => {
  if (!loginFormRef.value) return;

  await loginFormRef.value.validate(async (valid: boolean) => {
    if (valid) {
      loading.value = true;
      try {
        // 模拟登录
        await new Promise(resolve => setTimeout(resolve, 1000));
        
        // 验证账号密码
        if (loginForm.username === 'admin' && loginForm.password === '123456') {
          localStorage.setItem('token', 'mock-token-' + Date.now());
          ElMessage.success('登录成功');
          router.push('/');
        } else {
          ElMessage.error('用户名或密码错误');
        }
      } finally {
        loading.value = false;
      }
    }
  });
};
</script>

<style scoped lang="scss">
.login-container {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  background: linear-gradient(135deg, #1890ff 0%, #36cfc9 100%);
  padding: 20px;
}

.login-box {
  width: 100%;
  max-width: 420px;
  background: #fff;
  border-radius: 8px;
  padding: 40px;
  box-shadow: 0 4px 20px rgba(0, 0, 0, 0.1);
}

.login-header {
  text-align: center;
  margin-bottom: 32px;
  
  .logo-icon {
    color: #1890ff;
    margin-bottom: 16px;
  }
  
  .title {
    font-size: 28px;
    font-weight: 600;
    color: #1890ff;
    margin: 0 0 8px 0;
  }
  
  .subtitle {
    font-size: 14px;
    color: #999;
    margin: 0;
  }
}

.login-form {
  .login-btn {
    width: 100%;
  }
  
  :deep(.el-input__wrapper) {
    padding: 4px 11px;
  }
}

.login-footer {
  margin-top: 24px;
  text-align: center;
  
  p {
    font-size: 12px;
    color: #999;
    margin: 0;
  }
}

.copyright {
  position: absolute;
  bottom: 24px;
  left: 0;
  right: 0;
  text-align: center;
  
  p {
    font-size: 12px;
    color: rgba(255, 255, 255, 0.8);
    margin: 0;
  }
}

@media (max-width: 480px) {
  .login-box {
    padding: 32px 24px;
  }
  
  .login-header {
    .title {
      font-size: 24px;
    }
  }
}
</style>
