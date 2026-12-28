import { onMounted, ref, watch } from 'vue';
import { BarController, BarElement, CategoryScale, Chart, Filler, Legend, LinearScale,
  LineController, LineElement, PointElement, Tooltip, type ChartConfiguration, type ChartType } from 'chart.js';

// The four dashboard charts use only category/linear axes, bars, and a filled line.
Chart.register(BarController, BarElement, LineController, LineElement, PointElement,
  CategoryScale, LinearScale, Filler, Legend, Tooltip);

/** Chart.js owns canvas listeners; dispose before reusing the canvas or leaving the view. */
export function useChartCanvas<T extends ChartType>(configuration: () => ChartConfiguration<T> | null) {
  const canvas = ref<HTMLCanvasElement | null>(null);
  onMounted(() => {
    watch(configuration, (config, _previous, onCleanup) => {
      if (!config || !canvas.value) return;
      const chart = new Chart(canvas.value, config);
      onCleanup(() => chart.destroy());
    }, { immediate: true, flush: 'post' });
  });
  return canvas;
}
