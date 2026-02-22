import { ref, computed } from 'vue';
import { useProjectStore } from '@/stores';
import type { Project, ProjectType, ProjectStatus } from '@/types';

export function useProject() {
  const store = useProjectStore();
  
  const dialogVisible = ref(false);
  const isEdit = ref(false);
  const formRef = ref<any>(null);
  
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

  const projectOptions = computed(() => 
    store.projects.map(p => ({ label: p.name, value: p.id }))
  );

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
        if (isEdit.value && formData.value.id) {
          await store.updateProject(formData.value.id, formData.value);
        } else {
          await store.createProject(formData.value as Omit<Project, 'id' | 'createdAt' | 'updatedAt'>);
        }
        dialogVisible.value = false;
        resetForm();
      }
    });
  };

  const handleDelete = async (id: string) => {
    await store.deleteProject(id);
  };

  const getStatusType = (status: ProjectStatus): string => {
    const map: Record<ProjectStatus, string> = {
      green: 'success',
      yellow: 'warning',
      red: 'danger'
    };
    return map[status];
  };

  const getStatusText = (status: ProjectStatus): string => {
    const map: Record<ProjectStatus, string> = {
      green: '正常',
      yellow: '预警',
      red: '延期'
    };
    return map[status];
  };

  const getTypeText = (type: ProjectType): string => {
    const map: Record<ProjectType, string> = {
      new: '新建',
      renovation: '改造',
      takeover: '接管'
    };
    return map[type];
  };

  const calculateProgress = (project: Project): number => {
    return project.progress || 0;
  };

  return {
    // Refs
    dialogVisible,
    isEdit,
    formRef,
    formData,
    
    // Computed
    projectOptions,
    
    // Methods
    rules,
    resetForm,
    openCreateDialog,
    openEditDialog,
    closeDialog,
    handleSubmit,
    handleDelete,
    getStatusType,
    getStatusText,
    getTypeText,
    calculateProgress
  };
}
