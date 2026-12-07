<script setup>
import { computed } from 'vue'
import { t } from '../i18n'

// Dải tiến độ: mỗi đoạn là một kế hoạch nhỏ.
// Đặc: đã hoàn thành · Đỏ: quá hạn · Rỗng: chưa làm.
// Truyền `items` (danh sách kế hoạch nhỏ, đúng thứ tự) hoặc `total`/`done`/`overdue` (số lượng).
const props = defineProps({
  items: { type: Array, default: null },
  total: { type: Number, default: 0 },
  done: { type: Number, default: 0 },
  overdue: { type: Number, default: 0 }
})

const segments = computed(() => {
  if (props.items)
    return props.items.map((x) => (x.isCompleted ? 'done' : x.isOverdue ? 'late' : 'todo'))
  return Array.from({ length: props.total }, (_, i) =>
    i < props.done ? 'done' : i < props.done + props.overdue ? 'late' : 'todo'
  )
})
const doneCount = computed(() => segments.value.filter((s) => s === 'done').length)
</script>

<template>
  <div class="strip" role="img" :aria-label="t('ts.aria', { done: doneCount, total: segments.length })">
    <span v-for="(s, i) in segments" :key="i" class="seg" :class="s" />
  </div>
</template>
