<template>
  <div class="project-list-container">
    <!-- 搜索和操作栏 -->
    <el-card class="search-card" shadow="never">
      <el-form :inline="true" :model="searchForm" class="search-form">
        <el-form-item label="项目名称">
          <el-input
            v-model="searchForm.keyword"
            placeholder="请输入项目名称"
            clearable
            @keyup.enter="handleSearch"
          />
        </el-form-item>
        <el-form-item label="状态">
          <el-select v-model="searchForm.status" placeholder="全部状态" clearable>
            <el-option label="正常" value="green" />
            <el-option label="预警" value="yellow" />
            <el-option label="延期" value="red" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="handleSearch">
            <el-icon><Search /></el-icon>搜索
          </el-button>
          <el-button @click="handleReset">重置</el-button>
        </el-form-item>
        <el-form-item style="margin-left: auto;">
          <el-button type="primary" @click="openCreateDialog">
            <el-icon><Plus /></el-icon>新建项目
          </el-button>
        </el-form-item>
      </el-form>
    </el-card>

    <!-- 项目表格 -->
    <el-card class="table-card" shadow="never" v-loading="loading">
      <el-table
        :data="filteredProjects"
        style="width: 100%"
        stripe
        highlight-current-row
      >
        <el-table-column type="index" width="50" align="center" />
        
        <el-table-column prop="name" label="项目名称" min-width="150" show-overflow-tooltip>
          <template #default="{ row }">
            <el-link type="primary" @click="handleView(row)">{{ row.name }}</el-link>
          </template>
        </el-table-column>
        
        <el-table-column prop="address" label="地址" width="150" show-overflow-tooltip />
        
        <el-table-column prop="totalBudget" label="预算(万元)" width="120" align="right">
          <template #default="{ row }">
            {{ row.totalBudget ? (row.totalBudget / 10000).toFixed(0) : '-' }}
          </template>
        </el-table-column>
        
        <el-table-column prop="status" label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-tag :type="getStatusType(row.status)" effect="dark" size="small">
              {{ getStatusText(row.status) }}
            </el-tag>
          </template>
        </el-table-column>
        
        <el-table-column prop="progressPercent" label="进度" width="150">
          <template #default="{ row }">
            <el-progress 
              :percentage="row.progressPercent || 0" 
              :status="row.progressPercent === 100 ? 'success' : ''"
              :stroke-width="8"
            />
          </template>
        </el-table-column>
        
        <el-table-column prop="targetOpeningDate" label="目标开业日期" width="150">
          <template #default="{ row }">
            {{ row.targetOpeningDate ? formatDate(row.targetOpeningDate) : '-' }}
          </template>
        </el-table-column>
        
        <el-table-column prop="createdAt" label="创建时间" width="150">
          <template #default="{ row }">
            {{ row.createdAt ? formatDate(row.createdAt) : '-' }}
          </template>
        </el-table-column>
        
        <el-table-column label="操作" width="200" fixed="right">
          <template #default="{ row }">
            <el-button type="primary" link size="small" @click="handleView(row)">
              查看
            </el-button>
            <el-button type="primary" link size="small" @click="openEditDialog(row)">
              编辑
            </el-button>
            <el-button type="danger" link size="small" @click="handleDelete(row)">
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <!-- 分页 -->
      <div class="pagination-wrapper">
        <el-pagination
          v-model:current-page="pagination.page"
          v-model:page-size="pagination.pageSize"
          :page-sizes="[10, 20, 50, 100]"
          :total="total"
          layout="total, sizes, prev, pager, next, jumper"
          @size-change="handleSizeChange"
          @current-change="handlePageChange"
        />
      </div>
    </el-card>

    <!-- 新增/编辑对话框 -->
    <el-dialog
      v-model="dialogVisible"
      :title="isEdit ? '编辑项目' : '新建项目'"
      width="700px"
      destroy-on-close
    >
      <el-form
        ref="formRef"
        :model="formData"
        :rules="rules"
        label-width="120px"
        class="project-form"
      >
        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="项目名称" prop="name">
              <el-input v-model="formData.name" placeholder="请输入项目名称" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="品牌" prop="brand">
              <el-input v-model="formData.brand" placeholder="请输入品牌" />
            </el-form-item>
          </el-col>
        </el-row>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="省份" prop="province">
              <el-input v-model="formData.province" placeholder="请输入省份" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="城市" prop="city">
              <el-input v-model="formData.city" placeholder="请输入城市" />
            </el-form-item>
          </el-col>
        </el-row>

        <el-form-item label="详细地址" prop="address">
          <el-input v-model="formData.address" placeholder="请输入详细地址" />
        </el-form-item>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="经度">
              <el-input-number v-model="formData.longitude" :precision="6" style="width: 100%" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="纬度">
              <el-input-number v-model="formData.latitude" :precision="6" style="width: 100%" />
            </el-form-item>
          </el-col>
        </el-row>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="项目类型" prop="type">
              <el-select v-model="formData.type" placeholder="请选择项目类型" style="width: 100%">
                <el-option label="新建" value="new" />
                <el-option label="改造" value="renovation" />
                <el-option label="接管" value="takeover" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="房间数量" prop="roomCount">
              <el-input-number v-model="formData.roomCount" :min="1" style="width: 100%" />
            </el-form-item>
          </el-col>
        </el-row>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="建筑面积(㎡)">
              <el-input-number v-model="formData.area" :min="0" style="width: 100%" />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="项目状态">
              <el-select v-model="formData.status" placeholder="请选择状态" style="width: 100%">
                <el-option label="正常" value="green" />
                <el-option label="预警" value="yellow" />
                <el-option label="延期" value="red" />
              </el-select>
            </el-form-item>
          </el-col>
        </el-row>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="开始日期" prop="startDate">
              <el-date-picker
                v-model="formData.startDate"
                type="date"
                placeholder="选择开始日期"
                value-format="YYYY-MM-DD"
                style="width: 100%"
              />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="计划开业" prop="plannedOpeningDate">
              <el-date-picker
                v-model="formData.plannedOpeningDate"
                type="date"
                placeholder="选择计划开业日期"
                value-format="YYYY-MM-DD"
                style="width: 100%"
              />
            </el-form-item>
          </el-col>
        </el-row>

        <el-row :gutter="20">
          <el-col :span="12">
            <el-form-item label="单房造价">
              <el-input-number
                v-model="formData.singleRoomCost"
                :min="0"
                :precision="2"
                style="width: 100%"
              />
            </el-form-item>
          </el-col>
          <el-col :span="12">
            <el-form-item label="计划单房造价">
              <el-input-number
                v-model="formData.plannedSingleRoomCost"
                :min="0"
                :precision="2"
                style="width: 100%"
              />
            </el-form-item>
          </el-col>
        </el-row>
      </el-form>

      <template #footer>
        <el-button @click="closeDialog">取消</el-button>
        <el-button type="primary" @click="handleSubmit" :loading="submitLoading">
          确定
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, reactive } from 'vue';
import { useRouter } from 'vue-router';
import { useProjectStore } from '@/stores';
import type { Project, ProjectStatus, ProjectType } from '@/types';
import { ElMessage, ElMessageBox } from 'element-plus';
import { Search, Plus } from '@element-plus/icons-vue';

const router = useRouter();
const projectStore = useProjectStore();
const loading = computed(() => projectStore.loading);

// 搜索表单
const searchForm = reactive({
  keyword: '',
  status: ''
});

// 分页
const pagination = reactive({
  page: 1,
  pageSize: 10
});

const total = computed(() => projectStore.total);

// 过滤后的项目列表
const filteredProjects = computed(() => {
  let list = projectStore.projects || [];
  
  if (searchForm.keyword) {
    const keyword = searchForm.keyword.toLowerCase();
    list = list.filter(p => {
      const nameMatch = p.name?.toLowerCase().includes(keyword) || false;
      const brandMatch = p.brand?.toLowerCase().includes(keyword) || false;
      const cityMatch = p.city?.toLowerCase().includes(keyword) || false;
      const addressMatch = p.address?.toLowerCase().includes(keyword) || false;
      return nameMatch || brandMatch || cityMatch || addressMatch;
    });
  }
  
  if (searchForm.status) {
    list = list.filter(p => {
      // 处理 status 可能是数字或字符串的情况
      const pStatus = typeof p.status === 'number' ? String(p.status) : p.status;
      return pStatus === searchForm.status;
    });
  }
  
  return list;
});

// 对话框相关
const dialogVisible = ref(false);
const isEdit = ref(false);
const formRef = ref<any>(null);
const submitLoading = ref(false);

const formData = ref<Partial<Project>>({
  name: '',
  brand: '',
  city: '',
  province: '',
  address: '',
  latitude: 0,
  longitude: 0,
  type: 'new' as ProjectType,
  roomCount: 0,
  area: 0,
  startDate: '',
  plannedOpeningDate: '',
  status: 'green' as ProjectStatus,
  progress: 0,
  singleRoomCost: 0,
  plannedSingleRoomCost: 0
});

const rules = {
  name: [{ required: true, message: '请输入项目名称', trigger: 'blur' }],
  brand: [{ required: true, message: '请输入品牌', trigger: 'blur' }],
  city: [{ required: true, message: '请输入城市', trigger: 'blur' }],
  province: [{ required: true, message: '请输入省份', trigger: 'blur' }],
  roomCount: [{ required: true, message: '请输入房间数', trigger: 'blur' }],
  startDate: [{ required: true, message: '请选择开始日期', trigger: 'change' }],
  plannedOpeningDate: [{ required: true, message: '请选择计划开业日期', trigger: 'change' }]
};

// 方法
const resetForm = () => {
  formData.value = {
    name: '',
    brand: '',
    city: '',
    province: '',
    address: '',
    latitude: 0,
    longitude: 0,
    type: 'new' as ProjectType,
    roomCount: 0,
    area: 0,
    startDate: '',
    plannedOpeningDate: '',
    status: 'green' as ProjectStatus,
    progress: 0,
    singleRoomCost: 0,
    plannedSingleRoomCost: 0
  };
};

const openCreateDialog = () => {
  isEdit.value = false;
  resetForm();
  dialogVisible.value = true;
};

const openEditDialog = (project: Project) => {
  isEdit.value = true;
  formData.value = { ...project };
  dialogVisible.value = true;
};

const closeDialog = () => {
  dialogVisible.value = false;
  resetForm();
};

const handleSubmit = async () => {
  if (!formRef.value) return;
  
  await formRef.value.validate(async (valid: boolean) => {
    if (valid) {
      submitLoading.value = true;
      try {
        if (isEdit.value && formData.value.id) {
          await projectStore.updateProject(formData.value.id, formData.value);
          ElMessage.success('项目更新成功');
        } else {
          await projectStore.createProject(formData.value as Omit<Project, 'id' | 'createdAt' | 'updatedAt'>);
          ElMessage.success('项目创建成功');
        }
        dialogVisible.value = false;
        resetForm();
        await loadProjects();
      } finally {
        submitLoading.value = false;
      }
    }
  });
};

const handleDelete = async (project: Project) => {
  try {
    await ElMessageBox.confirm(
      `确定要删除项目"${project.name}"吗？此操作不可恢复。`,
      '确认删除',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        type: 'warning'
      }
    );
    await projectStore.deleteProject(project.id);
    ElMessage.success('删除成功');
    await loadProjects();
  } catch {
    // 用户取消
  }
};

const handleView = (project: Project) => {
  router.push(`/projects/${project.id}/gantt`);
};

const handleSearch = () => {
  pagination.page = 1;
  loadProjects();
};

const handleReset = () => {
  searchForm.keyword = '';
  searchForm.status = '';
  pagination.page = 1;
  loadProjects();
};

const handleSizeChange = (size: number) => {
  pagination.pageSize = size;
  loadProjects();
};

const handlePageChange = (page: number) => {
  pagination.page = page;
  loadProjects();
};

const loadProjects = async () => {
  await projectStore.fetchProjects({
    page: pagination.page,
    pageSize: pagination.pageSize,
    keyword: searchForm.keyword
  });
};

// 工具方法
const getStatusType = (status: ProjectStatus | number): string => {
  // 处理后端返回的数字枚举 (0=Preparing, 1=Ready, 2=Opened)
  if (typeof status === 'number') {
    const map: Record<number, string> = {
      0: 'info',    // Preparing - 筹建中
      1: 'warning', // Ready - 待开业
      2: 'success'  // Opened - 已开业
    };
    return map[status] || 'info';
  }
  // 处理字符串状态
  const map: Record<string, string> = {
    green: 'success',
    yellow: 'warning',
    red: 'danger',
    preparing: 'info',
    ready: 'warning',
    opened: 'success'
  };
  return map[status] || 'info';
};

const getStatusText = (status: ProjectStatus | number): string => {
  // 处理后端返回的数字枚举
  if (typeof status === 'number') {
    const map: Record<number, string> = {
      0: '筹建中',
      1: '待开业',
      2: '已开业'
    };
    return map[status] || '未知';
  }
  // 处理字符串状态
  const map: Record<string, string> = {
    green: '正常',
    yellow: '预警',
    red: '延期',
    preparing: '筹建中',
    ready: '待开业',
    opened: '已开业'
  };
  return map[status] || status;
};

const formatDate = (dateStr: string): string => {
  if (!dateStr) return '-';
  const date = new Date(dateStr);
  return date.toLocaleDateString('zh-CN');
};

const getTypeText = (type: ProjectType): string => {
  const map: Record<ProjectType, string> = {
    new: '新建',
    renovation: '改造',
    takeover: '接管'
  };
  return map[type];
};

onMounted(() => {
  loadProjects();
});
</script>

<style scoped lang="scss">
.project-list-container {
  padding: 20px;
}

.search-card {
  margin-bottom: 20px;
  
  .search-form {
    display: flex;
    flex-wrap: wrap;
    gap: 10px;
    
    :deep(.el-form-item) {
      margin-bottom: 0;
    }
  }
}

.table-card {
  .pagination-wrapper {
    display: flex;
    justify-content: flex-end;
    margin-top: 20px;
  }
}

.project-form {
  max-height: 500px;
  overflow-y: auto;
  padding-right: 10px;
}
</style>
