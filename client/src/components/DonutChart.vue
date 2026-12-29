<script setup>
import { computed } from 'vue'

// Biểu đồ tròn (donut) cho trang Tổng quan: vòng tròn SVG theo tỷ lệ segments,
// chú thích bên phải gồm nhãn + số lượng + %. Chân chú thích qua slot "footer".
const props = defineProps({
  title: { type: String, default: '' },
  segments: { type: Array, default: () => [] }, // [{ label, value, color }]
  centerValue: { type: String, default: '0' },
  centerLabel: { type: String, default: '' },
})

const R = 68
const C = 2 * Math.PI * R
const total = computed(() => props.segments.reduce((a, s) => a + (s.value || 0), 0))
const arcs = computed(() => {
  let cum = 0
  return props.segments
    .filter((s) => s.value > 0)
    .map((s) => {
      const len = (s.value / total.value) * C
      const arc = { color: s.color, dash: `${len} ${C - len}`, offset: -cum }
      cum += len
      return arc
    })
})
const pct = (v) => (total.value ? `${Math.round((v * 100) / total.value)}%` : '—')
</script>

<template>
  <div class="donut-block">
    <svg width="168" height="168" viewBox="0 0 180 180" role="img" :aria-label="title">
      <circle cx="90" cy="90" :r="R" fill="none" stroke="#141f33" stroke-width="24" />
      <circle
        v-for="(a, i) in arcs"
        :key="i"
        cx="90" cy="90" :r="R" fill="none" :stroke="a.color" stroke-width="24"
        :stroke-dasharray="a.dash" :stroke-dashoffset="a.offset" transform="rotate(-90 90 90)"
      />
      <text x="90" y="92" text-anchor="middle" fill="#f3f7fd" font-size="27" font-weight="700">{{ centerValue }}</text>
      <text x="90" y="113" text-anchor="middle" fill="#8496ad" font-size="12">{{ centerLabel }}</text>
    </svg>
    <div class="donut-legend">
      <div class="lg-title">{{ title }}</div>
      <div v-for="(s, i) in segments" :key="i" class="lg-row">
        <span class="lg-dot" :style="{ background: s.color }" />
        <span class="lg-label">{{ s.label }}</span>
        <span class="lg-count">{{ s.value }}</span>
        <span class="lg-pct">{{ pct(s.value) }}</span>
      </div>
      <slot name="footer" />
    </div>
  </div>
</template>
