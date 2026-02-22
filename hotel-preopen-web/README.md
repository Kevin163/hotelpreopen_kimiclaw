# 酒店筹建系统 - 前端项目

## 技术栈

- **框架**: Vue 3 + TypeScript
- **构建工具**: Vite
- **UI 组件库**: Element Plus
- **状态管理**: Pinia
- **路由**: Vue Router 4
- **图表**: ECharts + dhtmlx-gantt
- **HTTP 客户端**: Axios

## 项目结构

```
src/
├── components/        # 公共组件
│   └── Layout.vue     # 布局组件
├── views/             # 页面视图
│   ├── Dashboard.vue       # 总部驾驶舱
│   ├── ProjectList.vue     # 项目列表
│   ├── GanttView.vue       # 甘特图
│   ├── TaskDetail.vue      # 任务详情
│   ├── Login.vue           # 登录页
│   └── NotFound.vue        # 404页面
├── composables/       # 组合式函数
│   ├── useProject.ts       # 项目管理
│   ├── useGantt.ts         # 甘特图逻辑
│   └── useDashboard.ts     # 驾驶舱数据
├── stores/            # Pinia 状态管理
│   ├── project.ts          # 项目状态
│   ├── task.ts             # 任务状态
│   └── dashboard.ts        # 驾驶舱状态
├── router/            # 路由配置
│   └── index.ts
├── types/             # TypeScript 类型
│   └── index.ts
├── utils/             # 工具函数
│   └── api.ts             # API 封装
├── App.vue
└── main.ts
```

## 安装依赖

```bash
npm install
```

## 开发模式

```bash
npm run dev
```

访问 http://localhost:3000

默认登录账号: admin / 123456

## 构建生产环境

```bash
npm run build
```

## 预览生产构建

```bash
npm run preview
```

## 功能模块

### 1. 总部驾驶舱 (Dashboard)
- 中国地图项目分布（绿/黄/红气泡标记）
- KPI 卡片：平均筹建周期、单房造价偏差率、证照办理耗时、逾期任务数
- 项目状态分布饼图
- 任务趋势图

### 2. 项目列表 (ProjectList)
- 项目表格展示
- 搜索和筛选
- 新建/编辑/删除项目
- 项目详情入口

### 3. 甘特图 (GanttView)
- dhtmlx-gantt 甘特图
- 任务条、依赖关系连线
- 关键路径高亮（红色）
- 任务进度更新
- 任务详情侧边栏

### 4. 任务详情 (TaskDetail)
- 任务基本信息展示
- 进度更新
- 前置任务列表
- 任务完成标记
- 任务删除

## API 配置

在 `.env` 文件中配置 API 基础地址：

```
VITE_API_BASE_URL=/api
```

开发环境下，Vite 会自动代理 `/api` 请求到后端服务器。

## 浏览器支持

- Chrome >= 80
- Firefox >= 75
- Safari >= 13
- Edge >= 80
