<template>
  <div class="chart-container">
    <canvas ref="chartCanvas"></canvas>
  </div>
</template>

<script setup lang="ts">
import { useChartCanvas } from '../charts/useChartCanvas';
import type { CodeChurnByDay } from '../types/metrics'

const props = defineProps<{
  data: readonly CodeChurnByDay[]
}>()

const chartCanvas = useChartCanvas<'bar'>(() => {
  if (!props.data.length) return null;
  return {
    type: 'bar',
    data: {
      labels: props.data.map(d => d.day),
      datasets: [
        {
          label: 'Lines Added',
          data: props.data.map(d => d.linesAdded),
          backgroundColor: 'rgba(16, 185, 129, 0.7)',
          borderColor: '#10b981',
          borderWidth: 1
        },
        {
          label: 'Lines Deleted',
          data: props.data.map(d => -d.linesDeleted),
          backgroundColor: 'rgba(239, 68, 68, 0.7)',
          borderColor: '#ef4444',
          borderWidth: 1
        }
      ]
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          display: true,
          position: 'top'
        },
        tooltip: {
          mode: 'index',
          intersect: false,
          callbacks: {
            label: function(context) {
              let label = context.dataset.label || ''
              if (label) {
                label += ': '
              }
              const value = Math.abs(context.parsed.y ?? 0)
              label += value.toLocaleString() + ' lines'
              return label
            }
          }
        }
      },
      scales: {
        y: {
          beginAtZero: true,
          ticks: {
            callback: function(value) {
              return Math.abs(value as number).toLocaleString()
            }
          }
        },
        x: {
          ticks: {
            maxRotation: 45,
            minRotation: 45
          }
        }
      }
    }
  };
});
</script>

<style scoped>
.chart-container {
  position: relative;
  height: 350px;
}
</style>
