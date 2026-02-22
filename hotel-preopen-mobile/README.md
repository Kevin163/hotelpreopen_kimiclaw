# Hotel Pre-open Mobile

酒店筹开管理系统 - 移动端 (Uni-app)

## 技术栈

- **框架**: Vue 3 + TypeScript
- **跨端**: Uni-app (支持微信小程序、H5、App)
- **构建**: Vite
- **状态**: 组合式函数 (Composables)

## 功能模块

### 1. 登录认证
- 手机号 + 验证码登录
- Token 持久化存储

### 2. 工作台
- 待办任务统计
- 快捷入口导航
- 网络状态监控

### 3. 巡检管理
- 任务列表
- 离线与防伪拍照
  - 调用原生相机（禁止相册选择）
  - 自动添加水印: GPS经纬度 + 服务器时间 + 操作人ID
- 离线模式支持
- 历史记录查看
- 地图位置展示

### 4. 任务管理
- 任务列表与筛选
- 任务详情查看
- 前置任务检查
- 任务完成确认

### 5. 物资签收
- 扫码功能 (二维码/条形码)
- 物资列表
- 签收确认

## 离线功能

- 使用 `uni.getStorageSync/uni.setStorageSync` 进行本地存储
- 网络状态监听，自动同步离线数据
- 支持最大 100 条离线数据缓存

## 项目结构

```
hotel-preopen-mobile/
├── src/
│   ├── composables/      # 组合式函数
│   │   ├── useAuth.ts    # 登录认证
│   │   ├── useInspection.ts  # 巡检逻辑
│   │   ├── useLocation.ts    # GPS定位
│   │   └── useOffline.ts     # 离线存储管理
│   ├── pages/            # 页面
│   │   ├── login/        # 登录页
│   │   ├── dashboard/    # 工作台
│   │   ├── inspection/   # 巡检
│   │   ├── task/         # 任务
│   │   └── material/     # 物资
│   ├── types/            # TypeScript 类型
│   ├── utils/            # 工具函数
│   └── static/           # 静态资源
├── manifest.json         # 应用配置
├── pages.json            # 页面配置
└── package.json          # 依赖管理
```

## 运行与构建

```bash
# 安装依赖
npm install

# 运行到微信小程序
npm run dev:mp-weixin

# 运行到 H5
npm run dev:h5

# 构建微信小程序
npm run build:mp-weixin

# 构建 H5
npm run build:h5
```

## 微信小程序配置

在 `manifest.json` 中已配置:
- 定位权限: `scope.userLocation`
- 相机权限
- 网络状态监听

## 注意事项

1. **拍照功能**: 使用 `sourceType: ['camera']` 禁止相册选择
2. **水印功能**: 使用 Canvas 绘制，支持 GPS 和时间水印
3. **离线存储**: 巡检数据在无网络时自动保存到本地
4. **网络同步**: 网络恢复时自动同步离线数据
