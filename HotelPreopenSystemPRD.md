这份 **酒店全生命周期筹开管理系统 (POS) 产品需求文档 (PRD)** 是基于对行业标杆（锦江、首旅如家、IHG）的深度研究，结合 **.NET 8** 高性能后端与 **Vue 3** 现代化前端架构构建的最终实施版本。

文档重点更新了前端技术栈，采用了更适合国内开发生态的 **Vue 3 Ecosystem**，并集成了资料中提到的“一中心三平台”、“数字化店长”等先进管理理念。

---

# 酒店全生命周期筹开管理系统 (POS) - 完整实施级 PRD

| 文档版本 | V4.0 (Vue3 + .NET8) | 密级 | 内部公开 |
| :--- | :--- | :--- | :--- |
| **项目名称** | Hotel Pre-opening System (POS) | **后端技术** | **.NET 8 (C#)** |
| **前端技术** | **Vue 3 + Vite + TypeScript** | **移动端** | **Uni-app (Vue语法)** |
| **最后更新** | 2025-06-14 | **状态** | 待开发 |

---

## 1. 项目背景与战略目标 (Context & Strategy)

### 1.1 行业背景
酒店业已进入“万店时代”与存量竞争阶段，传统筹开模式面临信息滞后、关键路径（CPM）失控、品牌标准落地难等痛点。头部集团（如锦江、首旅）正通过数字化工具将单项目经理的人效比从 **1:10 提升至 1:50**。

### 1.2 核心目标
1.  **流程自动化：** 将筹开20+核心里程碑、1000+细分任务实现“流程推人”的自动化流转。
2.  **业财一体化：** 实现“业务发生即财务核算”，将回款/付款周期缩短至 **T+3**。
3.  **供应链协同：** 打通GPP（全球采购平台），实现工程进度驱动物资发货，降低库存成本。
4.  **合规风控：** 证照办理、隐蔽工程验收实现100% 数字化留痕与防伪追溯。

---

## 2. 技术栈与架构规范 (Tech Stack)

### 2.1 前端架构 (Frontend - Vue 3 Ecosystem)
*   **核心框架:** **Vue 3 (Composition API)** + **TypeScript**
*   **构建工具:** **Vite 5** (秒级热更新，极大提升开发效率)
*   **状态管理:** **Pinia** (取代Vuex，更轻量，对TS支持更好)
*   **UI 组件库:**
    *   **Web端:** **Element Plus** 或 **Ant Design Vue** (适合中后台复杂表单)
    *   **甘特图:** **DHTMLX Gantt** (Vue Wrapper) 或 **VTable** (高性能表格)
*   **数据可视化:** **ECharts** (用于总部驾驶舱地图与报表)
*   **移动端 (Mobile):** **Uni-app** (基于Vue语法，一套代码编译发布至 **微信小程序**、iOS、Android，符合国内酒店依托企微/微信生态的现状)。

### 2.2 后端架构 (Backend - .NET 8 Cloud Native)
*   **框架:** .NET 8 ASP.NET Core Web API(如果可能的话，尽量采用https://abp.io/中的abp框架)
*   **ORM:** Entity Framework Core 8 (Code-First)
*   **实时通讯:** **SignalR** (用于多端任务状态实时同步、红灯预警)
*   **任务调度:** Hangfire (用于计算逾期任务、自动触发SLA报警)
*   **数据库:** PostgreSQL (业务数据) + Redis (缓存/会话)

---

## 3. 用户角色与权限体系 (RBAC)

| 角色 | 终端 | 核心职责与权限 |
| :--- | :--- | :--- |
| **总部管理层 (VP)** | Web (驾驶舱) | **全局监控：** 查看全国地图项目红绿灯状态，审批>10%的预算变更。 |
| **项目经理 (PM)** | Web/小程序 | **进度总控：** 维护甘特图关键路径，处理“红灯”预警，协调各专业条线。 |
| **工程/设计总监** | 小程序 | **现场作业：** 离线巡检拍照（防伪水印），发起设计变更(VO)，BIM图纸查看。 |
| **供应链专员** | Web | **物资协同：** 接收系统自动触发的采购指令（如：隐蔽工程验收通过->发货瓷砖）。 |
| **单店总经理 (GM)** | 小程序 | **证照/筹备：** 办理特行证/消防证，上传证照扫描件，进行开业前SOP自查。 |

---

## 4. 详细功能模块需求 (Functional Requirements)

### 4.1 总部指挥中心 (Dashboard)
**前端实现:** Vue 3 + ECharts 地图组件
*   **GIS全景图：** 中国地图上通过气泡颜色显示项目状态（绿=正常，黄=风险，红=延误/超支）。支持下钻至单店详情。
*   **核心KPI卡片：**
    *   平均筹建周期天数（同比/环比）
    *   单房造价偏差率
    *   证照办理平均耗时
    *   当前逾期任务总数 (Top Alert)

### 4.2 智能项目管理 (Smart Project Engine)
**前端实现:** Vue 3 + Gantt Component
*   **标准化SOP模板库：** 内置不同品牌（如经济型vs全服务）的标准WBS（工作分解结构），一键创建项目。
*   **关键路径计算 (CPM)：**
    *   **逻辑：** 后端.NET计算浮动时间(Float)，前端Vue高亮显示关键路径（红色连线）。
    *   **依赖约束：** 只有前置任务（如“消防验收”）状态为`Completed`，后置任务（如“开业申请”）的按钮才从`Disabled`变为`Active`。
*   **异常熔断机制：** 关键任务逾期T+3天，系统自动锁定后续流程，并向区域总监发送SignalR实时弹窗报警，强制要求上传《赶工计划》解锁。

### 4.3 移动巡检与质量控制 (Quality & Inspection)
**前端实现:** Uni-app (编译为微信小程序/App)
*   **离线与防伪拍照：**
    *   调用手机原生相机（禁止相册上传）。
    *   **水印合成：** 自动添加 `GPS经纬度` + `服务器时间` + `操作人ID` 水印。
    *   **离线模式：** 无网环境下将数据存入 `uni-storage`，网络恢复后自动队列上传。
*   **隐蔽工程验收：** 施工人员上传隐蔽工程照片视频，监理在线审核通过后，系统自动触发下一阶段物资发货指令。

### 4.4 供应链协同 (Supply Chain Integration)
**前端实现:** Vue 3 Table + API Integration
*   **自动化采购触发：**
    *   **规则引擎：** 当“样板房验收”任务状态变更为`PASS` -> 自动调用 GPP API 创建“大货采购订单”。
*   **物料签收：** 现场人员通过小程序扫描物料箱二维码进行入库签收，数据实时同步至总部库存系统。

### 4.5 证照与合规 (License & Compliance)
*   **办证倒计时：** 内置各地《特种行业许可证》办理时限逻辑（如派出所勘验T+5天），超时自动升级预警。
*   **OCR预审：** 上传证照图片时，调用后端OCR接口自动识别有效期和法人信息，比对系统数据，减少录入错误。

---

## 5. 数据模型设计 (Database Schema)

*基于 Entity Framework Core 8 Code-First 定义*

```csharp
// 1. 项目主表
public class Project {
    public Guid Id { get; set; }
    public string Name { get; set; }
    public ProjectStatus Status { get; set; } // 筹建中, 待开业, 已开业
    public decimal TotalBudget { get; set; }
    public DateTime TargetOpeningDate { get; set; }
    
    // 导航属性
    public ICollection<ProjectTask> Tasks { get; set; }
}

// 2. 任务节点 (核心)
public class ProjectTask {
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string Name { get; set; }
    
    // 进度控制
    public DateTime PlannedStart { get; set; }
    public DateTime PlannedEnd { get; set; }
    public DateTime? ActualEnd { get; set; }
    
    // 关键路径逻辑
    public bool IsCriticalPath { get; set; } 
    public int LagDays { get; set; } // 滞后天数
    
    // 依赖关系 (自引用)
    public Guid? ParentTaskId { get; set; }
    public ICollection<TaskDependency> Predecessors { get; set; }
}

// 3. 采购触发规则
public class ProcurementTrigger {
    public Guid TaskId { get; set; } // 关联的任务
    public string SkuCode { get; set; } // 触发的物料SKU
    public int QuantityRule { get; set; } // 数量计算规则 (如: 按房量 * 1.1)
}
```

---

## 6. API 接口规范 (RESTful)

### 6.1 任务相关
*   `GET /api/projects/{id}/gantt`
    *   **用途:** Vue前端获取甘特图数据。
    *   **响应:** 返回任务列表及 Dependency 关系数组。
*   `POST /api/tasks/{id}/complete`
    *   **用途:** 标记任务完成。
    *   **逻辑:** 
        1. 验证前置任务是否完成。
        2. 更新 `ActualEnd`。
        3. 触发 `ProcurementService` 检查是否有物料需要发货。
        4. 触发 `SignalR` 通知后续任务负责人。

### 6.2 巡检相关
*   `POST /api/inspection/upload`
    *   **用途:** 移动端上传巡检证据。
    *   **Payload:** `{ taskId, imageBase64, gps: {lat, lng}, timestamp }`
    *   **逻辑:** 后端校验 GPS 是否在项目围栏 500米范围内。

---

## 7. 非功能性需求 (NFR)

1.  **性能要求:** 甘特图（1000+节点）在 Vue 前端渲染时间 < 1秒；关键路径重算（后端）< 200毫秒。
2.  **数据安全:** 敏感经营数据（如合同金额）需加密存储；API 需实现防重放攻击。
3.  **多租户:** 支持加盟商模式，业主只能查看自己名下的酒店数据 (Tenant Isolation)。

---

## 8. 给 Claude Code 的开发提示词 (Prompt)

您可以直接复制以下内容给 Claude Code 进行代码生成：

> **Role:** You are a Senior Full-Stack Developer expert in .NET 8 and Vue 3.
>
> **Goal:** Scaffolding the "Hotel Pre-opening System" based on the V4.0 PRD.
>
> **Backend Instructions (.NET 8):**
> 1.  Initialize a .NET 8 Web API solution with Clean Architecture (`Core`, `Infrastructure`, `API`).
> 2.  Use **Entity Framework Core** with PostgreSQL. Implement the `Project` and `ProjectTask` entities.
> 3.  Create a `CriticalPathService` that implements the Topological Sort algorithm to calculate task schedules.
> 4.  Setup **SignalR** Hub for real-time task status updates.
>
> **Frontend Instructions (Vue 3):**
> 1.  Initialize a **Vite + Vue 3 + TypeScript** project.
> 2.  Install `Pinia` for state management and `Vue Router`.
> 3.  Create a composable `useGantt.ts` to manage task dependencies and visualization logic.
> 4.  Implement a `Dashboard` view using **ECharts** to show project status (Red/Yellow/Green) based on dummy data.
>
> **Constraint:** Ensure strict typing in TypeScript and C#. Follow the "Repository Pattern" in the backend.

---
