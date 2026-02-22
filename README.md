# 酒店全生命周期筹开管理系统 (Hotel Pre-opening System)

基于 .NET 8 + Vue 3 + Uni-app 的酒店筹开管理系统，实现了 PRD V4.0 完整功能。

## 🏗️ 项目架构

```
HotelPreopenSystem/
├── HotelPreopenSystem.sln              # 解决方案文件
│
├── HotelPreopenSystem.Core/            # 核心层 (类库)
│   ├── Entities/                       # 领域实体
│   ├── Enums/                          # 枚举定义
│   └── Interfaces/                     # 接口定义
│
├── HotelPreopenSystem.Infrastructure/  # 基础设施层 (类库)
│   ├── Data/                           # EF Core DbContext
│   ├── Repositories/                   # 仓储实现
│   └── Services/                       # 关键路径服务
│
├── HotelPreopenSystem.API/             # API 层 (Web API)
│   ├── Controllers/                    # API 控制器
│   ├── Hubs/                           # SignalR Hub
│   └── Program.cs                      # 应用入口
│
├── hotel-preopen-web/                  # 前端项目 (Vue 3)
│   ├── src/
│   │   ├── views/                      # 页面组件
│   │   ├── stores/                     # Pinia 状态管理
│   │   ├── composables/                # 组合式函数
│   │   └── router/                     # 路由配置
│   └── package.json
│
└── hotel-preopen-mobile/               # 移动端项目 (Uni-app)
    ├── src/
    │   ├── pages/                      # 页面
    │   ├── composables/                # 组合式函数
    │   └── utils/                      # 工具函数
    └── manifest.json
```

## 🚀 快速开始

### 环境要求

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 18+](https://nodejs.org/)
- [PostgreSQL 14+](https://www.postgresql.org/)
- [Redis](https://redis.io/) (可选，用于缓存)

### 1. 启动后端服务

```bash
# 进入 API 项目目录
cd HotelPreopenSystem.API

# 还原依赖
dotnet restore

# 更新数据库连接字符串 (appsettings.json)
# 默认: Host=localhost;Database=HotelPreopenDB;Username=postgres;Password=your_password;Port=5432

# 运行迁移 (自动执行)
dotnet run
```

服务启动后：
- API 地址: http://localhost:5000
- Swagger UI: http://localhost:5000/swagger
- Hangfire Dashboard: http://localhost:5000/hangfire
- SignalR Hub: http://localhost:5000/hubs/notifications

### 2. 启动前端 Web

```bash
# 进入前端项目目录
cd hotel-preopen-web

# 安装依赖
npm install

# 启动开发服务器
npm run dev
```

前端访问地址: http://localhost:3000

### 3. 启动移动端 (微信小程序)

```bash
# 进入移动端项目目录
cd hotel-preopen-mobile

# 安装依赖
npm install

# 运行到微信小程序
npm run dev:mp-weixin
```

使用微信开发者工具打开 `dist/dev/mp-weixin` 目录。

## 📋 核心功能

### 总部指挥中心 (Dashboard)
- ✅ 中国地图项目分布可视化 (ECharts)
- ✅ KPI 卡片: 平均筹建周期、单房造价偏差率、证照办理耗时、逾期任务数
- ✅ 项目状态分布统计

### 智能项目管理 (Gantt)
- ✅ 甘特图任务管理 (dhtmlx-gantt)
- ✅ 关键路径计算 (CPM) 和高亮显示
- ✅ 任务依赖关系管理
- ✅ 任务完成触发采购流程

### 移动巡检 (Uni-app)
- ✅ 离线巡检与防伪拍照
- ✅ GPS 水印合成 (经纬度 + 时间 + 操作人)
- ✅ 离线数据存储和自动同步
- ✅ 地图位置展示

### 供应链协同
- ✅ 任务状态变更自动触发采购
- ✅ 物料签收扫码功能

### 实时通讯 (SignalR)
- ✅ 任务状态实时同步
- ✅ 红灯预警推送
- ✅ 多终端消息通知

### 定时任务 (Hangfire)
- ✅ 每日检查逾期任务
- ✅ 每小时更新项目进度
- ✅ 异常熔断机制 (关键任务逾期 T+3 天)

## 🛠️ 技术栈

### 后端
- **.NET 8** - Web API 框架
- **Entity Framework Core 8** - ORM
- **PostgreSQL** - 关系数据库
- **SignalR** - 实时通讯
- **Hangfire** - 定时任务调度
- **Redis** - 缓存与会话

### 前端 (Web)
- **Vue 3** - 渐进式框架
- **TypeScript** - 类型安全
- **Vite 5** - 构建工具
- **Element Plus** - UI 组件库
- **Pinia** - 状态管理
- **ECharts** - 数据可视化
- **dhtmlx-gantt** - 甘特图组件

### 移动端
- **Uni-app** - 跨平台框架
- **Vue 3** - 渐进式框架
- **微信小程序** - 目标平台

## 📁 项目文件说明

### 后端关键文件

| 文件 | 说明 |
|------|------|
| `Core/Entities/*.cs` | 领域实体定义 |
| `Core/Interfaces/*.cs` | 仓储和服务接口 |
| `Infrastructure/Data/ApplicationDbContext.cs` | EF Core 上下文 |
| `Infrastructure/Services/CriticalPathService.cs` | 关键路径算法实现 |
| `API/Controllers/*.cs` | RESTful API 控制器 |
| `API/Hubs/NotificationHub.cs` | SignalR 实时通讯 |

### 前端关键文件

| 文件 | 说明 |
|------|------|
| `src/views/Dashboard.vue` | 总部驾驶舱 |
| `src/views/GanttView.vue` | 甘特图视图 |
| `src/views/ProjectList.vue` | 项目列表管理 |
| `src/composables/useGantt.ts` | 甘特图逻辑 |
| `src/composables/useDashboard.ts` | 驾驶舱数据逻辑 |

### 移动端关键文件

| 文件 | 说明 |
|------|------|
| `src/composables/useInspection.ts` | 巡检逻辑 |
| `src/composables/useOffline.ts` | 离线存储管理 |
| `src/composables/useLocation.ts` | GPS 定位 |
| `src/pages/inspection/detail.vue` | 巡检拍照页面 |

## 🔌 API 端点

### 项目相关
- `GET /api/projects` - 获取项目列表
- `GET /api/projects/{id}` - 获取项目详情
- `GET /api/projects/{id}/gantt` - 获取甘特图数据
- `POST /api/projects/{id}/recalculate` - 重新计算关键路径

### 任务相关
- `GET /api/tasks` - 获取任务列表
- `POST /api/tasks/{id}/complete` - 标记任务完成
- `POST /api/tasks` - 创建任务

### 巡检相关
- `POST /api/inspection/upload` - 上传巡检照片
- `GET /api/inspection/records` - 获取巡检记录

### 驾驶舱
- `GET /api/dashboard/kpi` - 获取 KPI 数据
- `GET /api/dashboard/projects` - 获取项目地图数据

## 🔐 默认登录

- **用户名**: admin
- **密码**: 123456

## 📝 开发规范

### C# 代码规范
- 遵循 .NET 命名约定
- 使用 `async/await` 处理异步操作
- 实现 Repository 模式进行数据访问
- 使用依赖注入管理依赖关系

### TypeScript 代码规范
- 启用严格类型检查
- 使用 Composition API 编写 Vue 组件
- 使用组合式函数封装可复用逻辑
- 使用 Pinia 进行状态管理

## 🐛 调试技巧

### 后端调试
```bash
# 以开发模式运行
dotnet run --environment Development

# 查看日志
# 日志级别配置在 appsettings.Development.json
```

### 前端调试
```bash
# 启动开发服务器 (带热更新)
npm run dev

# 查看 TypeScript 类型检查
npx vue-tsc --noEmit
```

### 移动端调试
- 使用微信开发者工具调试小程序
- 使用 HBuilderX 真机调试
- 查看 uni-app 控制台日志

## 📚 参考文档

- [PRD 文档](./HotelPreopenSystemPRD.md) - 产品需求文档
- [.NET 8 文档](https://docs.microsoft.com/dotnet/core/whats-new/dotnet-8)
- [Vue 3 文档](https://vuejs.org/guide/)
- [Element Plus 文档](https://element-plus.org/)
- [Uni-app 文档](https://uniapp.dcloud.io/)

## 📄 许可证

内部项目，未经授权不得使用。

---

**最后更新**: 2026-02-22
