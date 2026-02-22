<template>
  <div class="task-detail-container">
    <!-- 任务基本信息 -->
    <div class="detail-section">
      <div class="section-title">基本信息</div>
      <div class="info-item">
        <span class="label">任务名称：</span>
        <span class="value">{{ task.name }}</span>
      </div>
      <div class="info-item">
        <span class="label">任务分类：</span>
        <el-tag size="small">{{ getCategoryText(task.category) }}</el-tag>
      </div>
      <div class="info-item">
        <span class="label">任务状态：</span>
        <el-tag :type="getStatusType(task.status)" size="small" effect="dark">
          {{ getStatusText(task.status) }}
        </el-tag>
      </div>
      <div class="info-item">
        <span class="label">负责人：</span>
        <span class="value">{{ task.responsible || '-' }}</span>
      </div>
      <div class="info-item">
        <span class="label">关键路径：</span>
        <el-tag :type="task.isCriticalPath ? 'danger' : 'info'" size="small">
          {{ task.isCriticalPath ? '是' : '否' }}
        </el-tag>
      </div>
      <div class="info-item">
        <span class="label">里程碑：</span>
        <el-tag :type="task.isMilestone ? 'warning' : 'info'" size="small">
          {{ task.isMilestone ? '是' : '否' }}
        </el-tag>
      </div>
    </div>

    <el-divider />

    <!-- 时间信息 -->
    <div class="detail-section">
      <div class="section-title">时间安排</div>
      <div class="info-item">
        <span class="label">计划开始：</span>
        <span class="value">{{ task.startDate }}</span>
      </div>
      <div class="info-item">
        <span class="label">计划结束：</span>
        <span class="value">{{ task.endDate }}</span>
      </div>
      <div class="info-item">
        <span class="label">持续天数：</span>
        <span class="value">{{ task.duration }}天</span>
      </div>
      <div class="info-item" v-if="task.actualStartDate">
        <span class="label">实际开始：</span>
        <span class="value">{{ task.actualStartDate }}</span>
      </div>
      <div class="info-item" v-if="task.actualEndDate">
        <span class="label">实际完成：</span>
        <span class="value">{{ task.actualEndDate }}</span>
      </div>
    </div>

    <el-divider />

    <!-- 进度信息 -->
    <div class="detail-section">
      <div class="section-title">任务进度</div>
      <div class="progress-wrapper">
        <el-progress 
          :percentage="task.progress" 
          :status="task.progress === 100 ? 'success' : ''"
          :stroke-width="12"
        />
        <div class="progress-actions" v-if="task.progress < 100">
          <el-slider v-model="editProgress" :max="100" show-stops />
          <el-button type="primary" size="small" @click="handleUpdateProgress">
            更新进度
          </el-button>
        </div>
      </div>
    </div>

    <el-divider />

    <!-- 前置任务 -->
    <div class="detail-section" v-if="preTasks.length > 0">
      <div class="section-title">前置任务</div>
      <div class="pre-tasks-list">
        <div 
          v-for="preTask in preTasks" 
          :key="preTask.id"
          class="pre-task-item"
          :class="{ completed: preTask.status === 'completed' }"
        >
          <el-icon v-if="preTask.status === 'completed'" class="status-icon success">
            <CircleCheck />
          </el-icon>
          <el-icon v-else class="status-icon pending">
            <CircleClose />
          </el-icon>
          <span class="task-name">{{ preTask.name }}</span>
          <el-tag :type="getStatusType(preTask.status)" size="small">
            {{ getStatusText(preTask.status) }}
          </el-tag>
        </div>
      </div>
    </div>

    <el-divider v-if="preTasks.length > 0" />

    <!-- 任务描述 -->
    <div class="detail-section">
      <div class="section-title">任务描述</div>
      <div class="description-content">
        {{ task.description || '暂无描述' }}
      </div>
    </div>

    <!-- 操作按钮 -->
    <div class="action-buttons">
      <el-button 
        v-if="task.status !== 'completed'" 
        type="success" 
        size="large"
        @click="handleComplete"
        :loading="completing"
      >
        <el-icon><Check /></el-icon>
        标记完成
      </el-button>
      <el-button 
        type="danger" 
        size="large"
        @click="handleDelete"
      >
        <el-icon><Delete /></el-icon>
        删除任务
      </el-button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed } from 'vue';
import { useTaskStore } from '@/stores';
import type { Task, TaskStatus } from '@/types';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  Check,
  Delete,
  CircleCheck,
  CircleClose
} from '@element-plus/icons-vue';

interface Props {
  task: Task;
}

const props = defineProps<Props>();
const emit = defineEmits<{
  update: [data: Partial<Task>];
  complete: [];
  delete: [];
}>();

const taskStore = useTaskStore();
const editProgress = ref(props.task.progress);
const completing = ref(false);

// 前置任务列表
const preTasks = computed(() => {
  return props.task.dependencies
    .map(id => taskStore.getTaskById(id))
    .filter(Boolean) as Task[];
});

// 状态相关方法
const getStatusType = (status: TaskStatus): string => {
  const map: Record<TaskStatus, string> = {
    pending: 'info',
    in_progress: 'primary',
    completed: 'success',
    overdue: 'danger'
  };
  return map[status];
};

const getStatusText = (status: TaskStatus): string => {
  const map: Record<TaskStatus, string> = {
    pending: '未开始',
    in_progress: '进行中',
    completed: '已完成',
    overdue: '已逾期'
  };
  return map[status];
};

const getCategoryText = (category: string): string => {
  const map: Record<string, string> = {
    design: '设计',
    decoration: '装修',
    procurement: '采购',
    license: '证照',
    preparation: '筹备',
    other: '其他'
  };
  return map[category] || category;
};

// 更新进度
const handleUpdateProgress = () => {
  emit('update', { progress: editProgress.value });
};

// 完成任务
const handleComplete = async () => {
  completing.value = true;
  try {
    await ElMessageBox.confirm(
      '确定要将此任务标记为已完成吗？',
      '确认完成',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'success'
      }
    );
    emit('complete');
  } catch {
    // 取消
  } finally {
    completing.value = false;
  }
};

// 删除任务
const handleDelete = async () => {
  try {
    await ElMessageBox.confirm(
      '确定要删除此任务吗？此操作不可恢复。',
      '确认删除',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    );
    emit('delete');
  } catch {
    // 取消
  }
};
</script>

<style scoped lang="scss">
.task-detail-container {
  padding: 0 10px;
}

.detail-section {
  margin-bottom: 16px;
  
  .section-title {
    font-size: 14px;
    font-weight: 600;
    color: #303133;
    margin-bottom: 12px;
    padding-left: 8px;
    border-left: 3px solid #409eff;
  }
  
  .info-item {
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding: 8px 0;
    border-bottom: 1px solid #f0f0f0;
    
    &:last-child {
      border-bottom: none;
    }
    
    .label {
      color: #909399;
      font-size: 13px;
    }
    
    .value {
      color: #303133;
      font-size: 13px;
      font-weight: 500;
    }
  }
}

.progress-wrapper {
  padding: 16px 0;
  
  .progress-actions {
    margin-top: 16px;
    display: flex;
    gap: 12px;
    align-items: center;
    
    .el-slider {
      flex: 1;
    }
  }
}

.pre-tasks-list {
  .pre-task-item {
    display: flex;
    align-items: center;
    gap: 12px;
    padding: 10px 12px;
    background-color: #f5f7fa;
    border-radius: 6px;
    margin-bottom: 8px;
    
    &.completed {
      background-color: #f0f9ff;
    }
    
    .status-icon {
      font-size: 18px;
      
      &.success {
        color: #67c23a;
      }
      
      &.pending {
        color: #909399;
      }
    }
    
    .task-name {
      flex: 1;
      font-size: 13px;
      color: #303133;
    }
  }
}

.description-content {
  padding: 12px;
  background-color: #f5f7fa;
  border-radius: 6px;
  font-size: 13px;
  color: #606266;
  line-height: 1.6;
  min-height: 60px;
}

.action-buttons {
  display: flex;
  gap: 12px;
  margin-top: 24px;
  padding-top: 16px;
  border-top: 1px solid #ebeef5;
  
  .el-button {
    flex: 1;
  }
}
</style>
