<script setup>
import { computed } from 'vue'

// Biểu đồ tròn nhỏ cho cột tiến độ hạng mục trên trang Tổng quan:
// xanh dương = đã xong, đỏ = quá hạn, xám = chưa xong; giữa vòng là % đã xong.
const props = defineProps({
  done: { type: Number, default: 0 },
  total: { type: Number, default: 0 },
  overdue: { type: Number, default: 0 },
})

const R = 18
const C = 2 * Math.PI * R
const arcs = computed(() => {
  if (!props.total) return []
  const segs = [
    { v: props.done, c: '#3d70f7' },
    { v: props.overdue, c: '#f0605c' },
    { v: Math.max(0, props.total - props.done - props.overdue), c: '#2b3a52' },
  ].filter((s) => s.v > 0)
  let cum = 0
  return segs.map((s) => {
    const len = (s.v / props.total) * C
    const arc = { color: s.c, dash: `${len} ${C - len}`, offset: -cum }
    cum += len
    return arc
  })
})
const pct = computed(() => (props.total ? `${Math.round((props.done * 100) / props.total)}%` : '—'))
</script>

<template>
  <svg width="46" height="46" viewBox="0 0 48 48" role="img" :aria-label="pct">
    <circle cx="24" cy="24" :r="R" fill="none" stroke="#141f33" stroke-width="7" />
    <circle
      v-for="(a, i) in arcs"
      :key="i"
      cx="24" cy="24" :r="R" fill="none" :stroke="a.color" stroke-width="7"
      :stroke-dasharray="a.dash" :stroke-dashoffset="a.offset" transform="rotate(-90 24 24)"
    />
    <text x="24" y="28" text-anchor="middle" fill="#f3f7fd" font-size="11" font-weight="700">{{ pct }}</text>
  </svg>
</template>
