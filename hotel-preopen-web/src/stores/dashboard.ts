import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import { dashboardApi } from '@/utils/api';
import type { KPIData, MapMarker, ProjectStatus } from '@/types';

export const useDashboardStore = defineStore('dashboard', () => {
  // State
  const kpiData = ref<KPIData>({
    avgPreparationCycle: 0,
    singleRoomCostDeviation: 0,
    licenseProcessTime: 0,
    overdueTaskCount: 0
  });
  const mapMarkers = ref<MapMarker[]>([]);
  const loading = ref(false);

  // Getters
  const avgPreparationCycleDays = computed(() => Math.round(kpiData.value.avgPreparationCycle));
  const singleRoomCostDeviationPercent = computed(() => 
    (kpiData.value.singleRoomCostDeviation * 100).toFixed(1)
  );
  const licenseProcessTimeDays = computed(() => Math.round(kpiData.value.licenseProcessTime));

  const statusDistribution = computed(() => {
    const distribution: Record<ProjectStatus, number> = { green: 0, yellow: 0, red: 0 };
    mapMarkers.value.forEach(marker => {
      distribution[marker.status]++;
    });
    return [
      { name: '正常', value: distribution.green, itemStyle: { color: '#67C23A' } },
      { name: '预警', value: distribution.yellow, itemStyle: { color: '#E6A23C' } },
      { name: '延期', value: distribution.red, itemStyle: { color: '#F56C6C' } }
    ];
  });

  // Actions
  const fetchKPIData = async () => {
    loading.value = true;
    try {
      const res = await dashboardApi.getKPI();
      kpiData.value = res;
    } finally {
      loading.value = false;
    }
  };

  const fetchMapMarkers = async () => {
    loading.value = true;
    try {
      const res = await dashboardApi.getMapMarkers();
      mapMarkers.value = res;
    } finally {
      loading.value = false;
    }
  };

  const fetchAllDashboardData = async () => {
    loading.value = true;
    try {
      const [kpiRes, markersRes] = await Promise.all([
        dashboardApi.getKPI(),
        dashboardApi.getMapMarkers()
      ]);
      kpiData.value = kpiRes;
      mapMarkers.value = markersRes;
    } finally {
      loading.value = false;
    }
  };

  return {
    kpiData,
    mapMarkers,
    loading,
    avgPreparationCycleDays,
    singleRoomCostDeviationPercent,
    licenseProcessTimeDays,
    statusDistribution,
    fetchKPIData,
    fetchMapMarkers,
    fetchAllDashboardData
  };
});
