<template>
  <div class="gantt-view-container">
    <!-- 项目信息头部 -->
    <el-card class="project-header" shadow="never">
      <div class="project-info">
        <div class="project-title">
          <h2>{{ currentProject?.name }}</h2>
          <el-tag :type="getStatusType(currentProject?.status)" size="small" effect="dark">
            {{ getStatusText(currentProject?.status) }}
          </el-tag>
        </div>
        <div class="project-stats">
          <div class="stat-item">
            <span class="stat-label">总工期</span>
            <span class="stat-value">{{ totalDuration }}天</span>
          </div>
          <div class="stat-item">
            <span class="stat-label">完成度</span>
            <span class="stat-value">{{ completionPercent }}%</span>
          </div>
          <div class="stat-item">
            <span class="stat-label">任务数</span>
            <span class="stat-value">{{ ganttTasks.length }}个</span>
          </div>
          <div class="stat-item">
            <span class="stat-label">关键路径</span>
            <span class="stat-value critical">{{ criticalPathTasks.length }}个</span>
          </div>
        </div>
        <div class="project-actions">
          <el-button @click="$router.push('/projects')">
            <el-icon><Back /></el-icon>返回列表
          </el-button>
          <el-button type="primary" @click="showAddTaskDialog = true">
            <el-icon><Plus /></el-icon>添加任务
          </el-button>
        </div>
      </div>
    </el-card>

    <!-- 甘特图区域 -->
    <el-card class="gantt-card" shadow="never" v-loading="loading">
      <div class="gantt-toolbar">
        <div class="toolbar-left">
          <el-radio-group v-model="viewMode" size="small">
            <el-radio-button label="day">日</el-radio-button>
            <el-radio-button label="week">周</el-radio-button>
            <el-radio-button label="month">月</el-radio-button>
          </el-radio-group>
          <el-divider direction="vertical" />
          <el-checkbox v-model="showCriticalPath">显示关键路径</el-checkbox>
        </div>
        <div class="toolbar-right">
          <el-button type="primary" link @click="fitToContent">
            <el-icon><FullScreen /></el-icon>自适应
          </el-button>
        </div>
      </div>

      <div ref="ganttContainer" class="gantt-container"></div>
    </el-card>

    <!-- 任务详情侧边栏 -->
    <el-drawer
      v-model="taskDetailVisible"
      title="任务详情"
      size="400px"
      destroy-on-close
    >
      <TaskDetail
        v-if="selectedTask"
        :task="selectedTask"
        @update="handleTaskUpdate"
        @complete="handleTaskComplete"
        @delete="handleTaskDelete"
      />
    </el-drawer>

    <!-- 添加任务对话框 -->
    <el-dialog
      v-model="showAddTaskDialog"
      title="添加任务"
      width="600px"
      destroy-on-close
    >
      <el-form :model="newTaskForm" label-width="100px" :rules="taskRules" ref="newTaskFormRef">
        <el-form-item label="任务名称" prop="name">
          <el-input v-model="newTaskForm.name" placeholder="请输入任务名称" />
        </el-form-item>
        <el-form-item label="任务分类">
          <el-select v-model="newTaskForm.category" placeholder="选择分类" style="width: 100%">
            <el-option label="设计" value="design" />
            <el-option label="装修" value="decoration" />
            <el-option label="采购" value="procurement" />
            <el-option label="证照" value="license" />
            <el-option label="筹备" value="preparation" />
            <el-option label="其他" value="other" />
          </el-select>
        </el-form-item>
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="开始日期" prop="startDate">
              <el-date-picker
                v-model="newTaskForm.startDate"
                type="date"
                placeholder="选择开始日期"
                value-format="YYYY-MM-DD"
                style="width: 100%"
              />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="持续天数" prop="duration">
              <el-input-number v-model="newTaskForm.duration" :min="1" style="width: 100%" />
            </el-form-item>
          </el-col>
        </el-row>
        <el-form-item label="负责人">
          <el-input v-model="newTaskForm.responsible" placeholder="请输入负责人" />
        </el-form-item>
        <el-form-item label="前置任务">
          <el-select
            v-model="newTaskForm.dependencies"
            multiple
            placeholder="选择前置任务"
            style="width: 100%"
          >
            <el-option
              v-for="task in availableParentTasks"
              :key="task.id"
              :label="task.text"
              :value="task.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="是否里程碑">
          <el-switch v-model="newTaskForm.isMilestone" />
        </el-form-item>
        <el-form-item label="关键路径">
          <el-switch v-model="newTaskForm.isCriticalPath" />
        </el-form-item>
        <el-form-item label="任务描述">
          <el-input
            v-model="newTaskForm.description"
            type="textarea"
            :rows="3"
            placeholder="请输入任务描述"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="showAddTaskDialog = false">取消</el-button>
        <el-button type="primary" @click="handleAddTask" :loading="addTaskLoading">
          确定
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch, nextTick } from 'vue';
import { useRoute } from 'vue-router';
import { useProjectStore, useTaskStore } from '@/stores';
import { useGantt } from '@/composables';
import type { Task } from '@/types';
import { ElMessage, ElMessageBox } from 'element-plus';
import { Back, Plus, FullScreen } from '@element-plus/icons-vue';
import { gantt } from 'dhtmlx-gantt';
import 'dhtmlx-gantt/codebase/dhtmlxgantt.css';
import TaskDetail from './TaskDetail.vue';

const route = useRoute();
const projectStore = useProjectStore();
const taskStore = useTaskStore();

const projectId = computed(() => route.params.id as string);
const currentProject = computed(() => projectStore.currentProject);
const loading = computed(() => taskStore.loading);

const {
  ganttTasks,
  ganttLinks,
  criticalPathTasks,
  selectedTaskId,
  selectedTask,
  totalDuration,
  completionPercent,
  loadTasks,
  selectTask
} = useGantt();

// 甘特图容器
const ganttContainer = ref<HTMLDivElement | null>(null);
const viewMode = ref<'day' | 'week' | 'month'>('day');
const showCriticalPath = ref(true);
const taskDetailVisible = ref(false);

// 新增任务表单
const showAddTaskDialog = ref(false);
const addTaskLoading = ref(false);
const newTaskFormRef = ref<any>(null);
const newTaskForm = ref({
  name: '',
  category: 'preparation',
  startDate: '',
  duration: 1,
  responsible: '',
  dependencies: [] as string[],
  isMilestone: false,
  isCriticalPath: false,
  description: ''
});

const taskRules = {
  name: [{ required: true, message: '请输入任务名称', trigger: 'blur' }],
  startDate: [{ required: true, message: '请选择开始日期', trigger: 'change' }],
  duration: [{ required: true, message: '请输入持续天数', trigger: 'blur' }]
};

// 可选的前置任务
const availableParentTasks = computed(() => 
  ganttTasks.value.filter(t => t.type !== 'milestone')
);

// 初始化甘特图
const initGantt = () => {
  if (!ganttContainer.value) return;

  // 配置甘特图
  gantt.config.date_format = '%Y-%m-%d';
  gantt.config.scale_height = 50;
  gantt.config.row_height = 40;
  gantt.config.bar_height = 24;
  
  // 设置列
  gantt.config.columns = [
    { name: 'text', label: '任务名称', tree: true, width: 200 },
    { name: 'start_date', label: '开始日期', align: 'center', width: 100 },
    { name: 'duration', label: '工期', align: 'center', width: 60 },
    { name: 'responsible', label: '负责人', align: 'center', width: 100 },
    { name: 'progress', label: '进度', align: 'center', width: 80, template: (obj: any) => `${Math.round(obj.progress * 100)}%` }
  ];

  // 设置时间刻度
  updateScaleConfig();

  // 启用关键路径
  gantt.config.highlight_critical_path = showCriticalPath.value;

  // 启用拖拽
  gantt.config.drag_progress = true;
  gantt.config.drag_links = true;
  gantt.config.drag_move = true;
  gantt.config.drag_resize = true;

  // 点击任务事件
  gantt.attachEvent('onTaskClick', (id: string) => {
    selectTask(id);
    taskDetailVisible.value = true;
    return true;
  });

  // 任务更新事件
  gantt.attachEvent('onAfterTaskUpdate', (id: string, item: any) => {
    const task = ganttTasks.value.find(t => t.id === id);
    if (task) {
      taskStore.updateTask(id, {
        progress: Math.round(item.progress * 100),
        startDate: item.start_date,
        duration: item.duration
      });
    }
    return true;
  });

  // 初始化
  gantt.init(ganttContainer.value);
  
  // 加载数据
  refreshGanttData();
};

// 更新刻度配置
const updateScaleConfig = () => {
  switch (viewMode.value) {
    case 'day':
      gantt.config.scales = [
        { unit: 'month', step: 1, format: '%Y年%m月' },
        { unit: 'day', step: 1, format: '%d' }
      ];
      break;
    case 'week':
      gantt.config.scales = [
        { unit: 'month', step: 1, format: '%Y年%m月' },
        { unit: 'week', step: 1, format: '第%W周' }
      ];
      break;
    case 'month':
      gantt.config.scales = [
        { unit: 'year', step: 1, format: '%Y年' },
        { unit: 'month', step: 1, format: '%m月' }
      ];
      break;
  }
  gantt.render();
};

// 刷新甘特图数据
const refreshGanttData = () => {
  gantt.clearAll();
  gantt.parse({
    data: ganttTasks.value,
    links: ganttLinks.value
  });
};

// 自适应内容
const fitToContent = () => {
  gantt.render();
  gantt.showDate(new Date());
};

// 监听视图模式变化
watch(viewMode, () => {
  updateScaleConfig();
});

// 监听关键路径显示
watch(showCriticalPath, (val) => {
  gantt.config.highlight_critical_path = val;
  gantt.render();
});

// 监听任务数据变化
watch([ganttTasks, ganttLinks], () => {
  refreshGanttData();
}, { deep: true });

// 任务更新
const handleTaskUpdate = async (taskData: Partial<Task>) => {
  if (selectedTaskId.value) {
    await taskStore.updateTask(selectedTaskId.value, taskData);
    await loadTasks(projectId.value);
    ElMessage.success('任务更新成功');
  }
};

// 任务完成
const handleTaskComplete = async () => {
  if (selectedTaskId.value) {
    await taskStore.completeTask(selectedTaskId.value);
    await loadTasks(projectId.value);
    ElMessage.success('任务已完成');
    taskDetailVisible.value = false;
  }
};

// 任务删除
const handleTaskDelete = async () => {
  if (!selectedTaskId.value) return;
  
  try {
    await ElMessageBox.confirm('确定要删除该任务吗？', '确认删除', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    });
    await taskStore.deleteTask(selectedTaskId.value);
    await loadTasks(projectId.value);
    ElMessage.success('任务删除成功');
    taskDetailVisible.value = false;
  } catch {
    // 取消删除
  }
};

// 添加任务
const handleAddTask = async () => {
  if (!newTaskFormRef.value) return;
  
  await newTaskFormRef.value.validate(async (valid: boolean) => {
    if (valid) {
      addTaskLoading.value = true;
      try {
        const endDate = new Date(newTaskForm.value.startDate);
        endDate.setDate(endDate.getDate() + newTaskForm.value.duration);
        
        await taskStore.createTask({
          projectId: projectId.value,
          name: newTaskForm.value.name,
          category: newTaskForm.value.category,
          startDate: newTaskForm.value.startDate,
          endDate: endDate.toISOString().split('T')[0],
          duration: newTaskForm.value.duration,
          progress: 0,
          status: 'pending',
          dependencies: newTaskForm.value.dependencies,
          isCriticalPath: newTaskForm.value.isCriticalPath,
          responsible: newTaskForm.value.responsible,
          description: newTaskForm.value.description,
          isMilestone: newTaskForm.value.isMilestone
        });
        
        ElMessage.success('任务添加成功');
        showAddTaskDialog.value = false;
        await loadTasks(projectId.value);
      } finally {
        addTaskLoading.value = false;
      }
    }
  });
};

// 工具方法
const getStatusType = (status?: string): string => {
  if (!status) return 'info';
  const map: Record<string, string> = {
    green: 'success',
    yellow: 'warning',
    red: 'danger'
  };
  return map[status] || 'info';
};

const getStatusText = (status?: string): string => {
  if (!status) return '-';
  const map: Record<string, string> = {
    green: '正常',
    yellow: '预警',
    red: '延期'
  };
  return map[status] || '-';
};

onMounted(async () => {
  await projectStore.fetchProjectById(projectId.value);
  await loadTasks(projectId.value);
  nextTick(() => {
    initGantt();
  });
});

onUnmounted(() => {
  gantt.clearAll();
});
</script>

<style scoped lang="scss">
.gantt-view-container {
  padding: 20px;
  background-color: #f5f7fa;
  min-height: calc(100vh - 60px);
}

.project-header {
  margin-bottom: 20px;
  
  .project-info {
    display: flex;
    justify-content: space-between;
    align-items: center;
    flex-wrap: wrap;
    gap: 16px;
  }
  
  .project-title {
    display: flex;
    align-items: center;
    gap: 12px;
    
    h2 {
      margin: 0;
      font-size: 20px;
      color: #303133;
    }
  }
  
  .project-stats {
    display: flex;
    gap: 32px;
    
    .stat-item {
      display: flex;
      flex-direction: column;
      align-items: center;
      
      .stat-label {
        font-size: 12px;
        color: #909399;
        margin-bottom: 4px;
      }
      
      .stat-value {
        font-size: 18px;
        font-weight: 600;
        color: #303133;
        
        &.critical {
          color: #f56c6c;
        }
      }
    }
  }
  
  .project-actions {
    display: flex;
    gap: 12px;
  }
}

.gantt-card {
  .gantt-toolbar {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 16px;
    padding-bottom: 16px;
    border-bottom: 1px solid #ebeef5;
    
    .toolbar-left {
      display: flex;
      align-items: center;
      gap: 16px;
    }
  }
  
  .gantt-container {
    height: 600px;
    border: 1px solid #ebeef5;
    border-radius: 4px;
  }
}

// 覆盖 dhtmlx-gantt 样式
:deep(.gantt_task_line) {
  border-radius: 4px;
}

:deep(.gantt_critical_task) {
  .gantt_task_content {
    background-color: #f56c6c !important;
  }
}

@media (max-width: 768px) {
  .project-header {
    .project-info {
      flex-direction: column;
      align-items: flex-start;
    }
    
    .project-stats {
      width: 100%;
      justify-content: space-between;
      gap: 16px;
    }
  }
  
  .gantt-container {
    height: 400px;
  }
}
</style>
