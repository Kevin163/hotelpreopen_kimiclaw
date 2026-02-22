<template>
  <div class="dashboard-container">
    <!-- KPI 卡片 -->
    <el-row :gutter="20" class="kpi-row">
      <el-col :xs="24" :sm="12" :lg="6" v-for="card in kpiCards" :key="card.title">
        <el-card class="kpi-card" shadow="hover">
          <div class="kpi-content">
            <div class="kpi-icon" :style="{ backgroundColor: card.color + '20', color: card.color }">
              <el-icon :size="32">
                <component :is="card.icon" />
              </el-icon>
            </div>
            <div class="kpi-info">
              <div class="kpi-title">{{ card.title }}</div>
              <div class="kpi-value">
                <span class="value">{{ card.value }}</span>
                <span class="unit">{{ card.unit }}</span>
              </div>
              <div class="kpi-trend" :class="card.trend > 0 ? 'up' : 'down'">
                <el-icon>
                  <ArrowUp v-if="card.trend > 0" />
                  <ArrowDown v-else />
                </el-icon>
                <span>{{ Math.abs(card.trend) }}% {{ card.trendText }}</span>
              </div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 地图和图表 -->
    <el-row :gutter="20" class="chart-row">
      <!-- 中国地图 -->
      <el-col :xs="24" :lg="16">
        <el-card class="chart-card map-card" shadow="never">
          <template #header>
            <div class="card-header">
              <span>项目分布图</span>
              <div class="legend">
                <span class="legend-item">
                  <span class="dot green"></span>正常
                </span>
                <span class="legend-item">
                  <span class="dot yellow"></span>预警
                </span>
                <span class="legend-item">
                  <span class="dot red"></span>延期
                </span>
              </div>
            </div>
          </template>
          <div ref="mapChartRef" class="map-chart"></div>
        </el-card>
      </el-col>

      <!-- 状态分布 -->
      <el-col :xs="24" :lg="8">
        <el-card class="chart-card" shadow="never">
          <template #header>
            <div class="card-header">
              <span>项目状态分布</span>
            </div>
          </template>
          <div ref="pieChartRef" class="pie-chart"></div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 项目列表和趋势 -->
    <el-row :gutter="20" class="bottom-row">
      <el-col :xs="24" :lg="12">
        <el-card class="chart-card" shadow="never">
          <template #header>
            <div class="card-header">
              <span>近期项目</span>
              <el-button type="primary" link @click="$router.push('/projects')">
                查看全部
              </el-button>
            </div>
          </template>
          <el-table :data="recentProjects" style="width: 100%" v-loading="loading">
            <el-table-column prop="name" label="项目名称" min-width="150" show-overflow-tooltip />
            <el-table-column prop="city" label="城市" width="100" />
            <el-table-column prop="status" label="状态" width="100">
              <template #default="{ row }">
                <el-tag :type="getStatusType(row.status)" size="small">
                  {{ getStatusText(row.status) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="progress" label="进度" width="150">
              <template #default="{ row }">
                <el-progress :percentage="row.progress" :status="row.progress === 100 ? 'success' : ''" />
              </template>
            </el-table-column>
          </el-table>
        </el-card>
      </el-col>

      <el-col :xs="24" :lg="12">
        <el-card class="chart-card" shadow="never">
          <template #header>
            <div class="card-header">
              <span>任务趋势</span>
            </div>
          </template>
          <div ref="trendChartRef" class="trend-chart"></div>
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue';
import { useDashboardStore, useProjectStore } from '@/stores';
import { useDashboard } from '@/composables';
import type { Project, ProjectStatus } from '@/types';
import * as echarts from 'echarts';
import {
  Timer,
  Money,
  Document,
  Warning,
  ArrowUp,
  ArrowDown
} from '@element-plus/icons-vue';

const dashboardStore = useDashboardStore();
const projectStore = useProjectStore();
const { 
  mapChartRef, 
  kpiCards, 
  initMap, 
  loadDashboardData, 
  disposeMap,
  getTrendOption,
  getStatusDistributionOption
} = useDashboard();

const loading = computed(() => dashboardStore.loading || projectStore.loading);

// 图表 refs
const pieChartRef = ref<HTMLDivElement | null>(null);
const trendChartRef = ref<HTMLDivElement | null>(null);
const pieChart = ref<echarts.ECharts | null>(null);
const trendChart = ref<echarts.ECharts | null>(null);

// 最近项目
const recentProjects = computed(() => {
  return [...projectStore.projects]
    .sort((a, b) => new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime())
    .slice(0, 5);
});

// 状态相关方法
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

// 初始化图表
const initCharts = () => {
  // 饼图
  if (pieChartRef.value) {
    pieChart.value = echarts.init(pieChartRef.value);
    pieChart.value.setOption(getStatusDistributionOption());
  }

  // 趋势图（模拟数据）
  if (trendChartRef.value) {
    trendChart.value = echarts.init(trendChartRef.value);
    const mockData = [
      { date: '01-15', count: 12 },
      { date: '01-16', count: 18 },
      { date: '01-17', count: 15 },
      { date: '01-18', count: 22 },
      { date: '01-19', count: 28 },
      { date: '01-20', count: 24 },
      { date: '01-21', count: 32 }
    ];
    trendChart.value.setOption(getTrendOption(mockData));
  }
};

// 处理窗口大小变化
const handleResize = () => {
  pieChart.value?.resize();
  trendChart.value?.resize();
};

onMounted(async () => {
  await loadDashboardData();
  await initMap();
  initCharts();
  window.addEventListener('resize', handleResize);
});

onUnmounted(() => {
  window.removeEventListener('resize', handleResize);
  pieChart.value?.dispose();
  trendChart.value?.dispose();
  disposeMap();
});
</script>

<style scoped lang="scss">
.dashboard-container {
  padding: 20px;
  background-color: #f5f7fa;
  min-height: calc(100vh - 60px);
}

.kpi-row {
  margin-bottom: 20px;
}

.kpi-card {
  margin-bottom: 20px;
  
  .kpi-content {
    display: flex;
    align-items: center;
    gap: 16px;
  }
  
  .kpi-icon {
    width: 64px;
    height: 64px;
    border-radius: 12px;
    display: flex;
    align-items: center;
    justify-content: center;
    flex-shrink: 0;
  }
  
  .kpi-info {
    flex: 1;
  }
  
  .kpi-title {
    font-size: 14px;
    color: #909399;
    margin-bottom: 8px;
  }
  
  .kpi-value {
    margin-bottom: 4px;
    
    .value {
      font-size: 28px;
      font-weight: 600;
      color: #303133;
    }
    
    .unit {
      font-size: 14px;
      color: #909399;
      margin-left: 4px;
    }
  }
  
  .kpi-trend {
    font-size: 12px;
    display: flex;
    align-items: center;
    gap: 4px;
    
    &.up {
      color: #f56c6c;
    }
    
    &.down {
      color: #67c23a;
    }
  }
}

.chart-row {
  margin-bottom: 20px;
}

.chart-card {
  height: 500px;
  margin-bottom: 20px;
  
  :deep(.el-card__body) {
    height: calc(100% - 55px);
    padding: 16px;
  }
  
  &.map-card {
    .map-chart {
      width: 100%;
      height: 100%;
      background: linear-gradient(135deg, #f0f9ff 0%, #e6f7ff 100%);
      border-radius: 8px;
    }
  }
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  font-weight: 600;
  font-size: 16px;
  
  .legend {
    display: flex;
    gap: 16px;
    
    .legend-item {
      display: flex;
      align-items: center;
      gap: 6px;
      font-size: 12px;
      font-weight: normal;
      color: #606266;
      
      .dot {
        width: 10px;
        height: 10px;
        border-radius: 50%;
        
        &.green {
          background-color: #67c23a;
        }
        
        &.yellow {
          background-color: #e6a23c;
        }
        
        &.red {
          background-color: #f56c6c;
        }
      }
    }
  }
}

.pie-chart {
  width: 100%;
  height: 100%;
}

.trend-chart {
  width: 100%;
  height: 100%;
}

.bottom-row {
  .chart-card {
    height: 400px;
  }
}

@media (max-width: 768px) {
  .dashboard-container {
    padding: 10px;
  }
  
  .chart-card {
    height: 350px;
  }
}
</style>
