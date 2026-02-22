import { ref, computed } from 'vue';
import { useDashboardStore, useProjectStore } from '@/stores';
import type { MapMarker, ProjectStatus } from '@/types';
import * as echarts from 'echarts';

// 中国地图数据（简化版，实际需要加载 geoJSON）
const CHINA_CENTER = [104.195397, 35.86166];

// 气泡颜色配置
const STATUS_COLORS: Record<ProjectStatus, string> = {
  green: '#67C23A',
  yellow: '#E6A23C',
  red: '#F56C6C'
};

export function useDashboard() {
  const dashboardStore = useDashboardStore();
  const projectStore = useProjectStore();
  
  const mapChartRef = ref<HTMLDivElement | null>(null);
  const mapChart = ref<echarts.ECharts | null>(null);

  // KPI 卡片数据
  const kpiCards = computed(() => [
    {
      title: '平均筹建周期',
      value: dashboardStore.avgPreparationCycleDays,
      unit: '天',
      icon: 'Timer',
      color: '#409EFF',
      trend: -5,
      trendText: '较上月'
    },
    {
      title: '单房造价偏差率',
      value: dashboardStore.singleRoomCostDeviationPercent,
      unit: '%',
      icon: 'Money',
      color: '#E6A23C',
      trend: 2.3,
      trendText: '较计划'
    },
    {
      title: '证照办理耗时',
      value: dashboardStore.licenseProcessTimeDays,
      unit: '天',
      icon: 'Document',
      color: '#67C23A',
      trend: -3,
      trendText: '较平均'
    },
    {
      title: '逾期任务数',
      value: dashboardStore.kpiData.overdueTaskCount,
      unit: '个',
      icon: 'Warning',
      color: '#F56C6C',
      trend: 12,
      trendText: '较上周'
    }
  ]);

  // 项目状态统计
  const statusStats = computed(() => projectStore.projectsByStatus);

  // 初始化地图
  const initMap = async () => {
    if (!mapChartRef.value) return;

    // 创建图表实例
    mapChart.value = echarts.init(mapChartRef.value);

    // 设置地图选项（使用散点图模拟地图）
    const option = getMapOption(dashboardStore.mapMarkers);
    mapChart.value.setOption(option);

    // 响应式
    window.addEventListener('resize', handleResize);
  };

  // 获取地图配置
  const getMapOption = (markers: MapMarker[]) => {
    const data = markers.map(m => ({
      name: m.name,
      value: [m.longitude, m.latitude, m.status === 'green' ? 20 : m.status === 'yellow' ? 30 : 40],
      status: m.status,
      itemStyle: {
        color: STATUS_COLORS[m.status]
      }
    }));

    return {
      backgroundColor: 'transparent',
      tooltip: {
        trigger: 'item',
        formatter: (params: any) => {
          const statusText = params.data.status === 'green' ? '正常' : 
                           params.data.status === 'yellow' ? '预警' : '延期';
          return `${params.name}<br/>状态: ${statusText}`;
        }
      },
      geo: {
        map: 'china',
        roam: true,
        zoom: 1.2,
        center: CHINA_CENTER,
        label: {
          show: false
        },
        itemStyle: {
          areaColor: '#E6F7FF',
          borderColor: '#91D5FF',
          borderWidth: 1
        },
        emphasis: {
          itemStyle: {
            areaColor: '#BAE7FF'
          }
        }
      },
      series: [
        {
          name: '项目分布',
          type: 'scatter',
          coordinateSystem: 'geo',
          data: data,
          symbolSize: (val: number[]) => val[2],
          encode: {
            value: 2
          },
          label: {
            show: false
          },
          itemStyle: {
            shadowBlur: 10,
            shadowColor: 'rgba(0, 0, 0, 0.3)'
          },
          emphasis: {
            scale: true,
            label: {
              show: true,
              formatter: '{b}',
              position: 'top',
              color: '#333',
              fontSize: 12
            }
          }
        },
        {
          name: '项目分布（带波纹）',
          type: 'effectScatter',
          coordinateSystem: 'geo',
          data: data.filter((d: any) => d.status === 'red'),
          symbolSize: (val: number[]) => val[2] * 1.5,
          encode: {
            value: 2
          },
          showEffectOn: 'render',
          rippleEffect: {
            brushType: 'stroke',
            scale: 3
          },
          label: {
            show: false
          },
          itemStyle: {
            color: STATUS_COLORS.red,
            shadowBlur: 10,
            shadowColor: '#333'
          },
          zlevel: 1
        }
      ]
    };
  };

  // 更新地图数据
  const updateMapData = (markers: MapMarker[]) => {
    if (!mapChart.value) return;
    const option = getMapOption(markers);
    mapChart.value.setOption(option);
  };

  // 加载地图数据
  const loadMapData = async () => {
    await dashboardStore.fetchMapMarkers();
    updateMapData(dashboardStore.mapMarkers);
  };

  // 加载所有数据
  const loadDashboardData = async () => {
    await Promise.all([
      dashboardStore.fetchAllDashboardData(),
      projectStore.fetchProjects()
    ]);
    updateMapData(dashboardStore.mapMarkers);
  };

  // 处理窗口大小变化
  const handleResize = () => {
    mapChart.value?.resize();
  };

  // 销毁图表
  const disposeMap = () => {
    window.removeEventListener('resize', handleResize);
    mapChart.value?.dispose();
    mapChart.value = null;
  };

  // 获取趋势图表配置
  const getTrendOption = (data: { date: string; count: number }[]) => {
    return {
      grid: {
        left: '3%',
        right: '4%',
        bottom: '3%',
        containLabel: true
      },
      xAxis: {
        type: 'category',
        boundaryGap: false,
        data: data.map(d => d.date),
        axisLine: {
          lineStyle: { color: '#DCDFE6' }
        },
        axisLabel: {
          color: '#606266'
        }
      },
      yAxis: {
        type: 'value',
        axisLine: {
          show: false
        },
        axisTick: {
          show: false
        },
        splitLine: {
          lineStyle: {
            color: '#EBEEF5'
          }
        },
        axisLabel: {
          color: '#606266'
        }
      },
      series: [
        {
          name: '新增任务',
          type: 'line',
          smooth: true,
          symbol: 'circle',
          symbolSize: 8,
          sampling: 'average',
          itemStyle: {
            color: '#409EFF'
          },
          areaStyle: {
            color: new echarts.graphic.LinearGradient(0, 0, 0, 1, [
              { offset: 0, color: 'rgba(64, 158, 255, 0.3)' },
              { offset: 1, color: 'rgba(64, 158, 255, 0.01)' }
            ])
          },
          data: data.map(d => d.count)
        }
      ]
    };
  };

  // 获取状态分布图表配置
  const getStatusDistributionOption = () => {
    const data = dashboardStore.statusDistribution;
    return {
      tooltip: {
        trigger: 'item',
        formatter: '{b}: {c} ({d}%)'
      },
      legend: {
        bottom: '5%',
        left: 'center',
        itemWidth: 10,
        itemHeight: 10
      },
      series: [
        {
          name: '项目状态',
          type: 'pie',
          radius: ['40%', '70%'],
          avoidLabelOverlap: false,
          itemStyle: {
            borderRadius: 10,
            borderColor: '#fff',
            borderWidth: 2
          },
          label: {
            show: false,
            position: 'center'
          },
          emphasis: {
            label: {
              show: true,
              fontSize: 20,
              fontWeight: 'bold'
            }
          },
          labelLine: {
            show: false
          },
          data
        }
      ]
    };
  };

  return {
    // Refs
    mapChartRef,
    mapChart,
    
    // Computed
    kpiCards,
    statusStats,
    
    // Methods
    initMap,
    loadMapData,
    loadDashboardData,
    updateMapData,
    disposeMap,
    getTrendOption,
    getStatusDistributionOption
  };
}
