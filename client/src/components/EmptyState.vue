<script setup>
import Icon from './Icon.vue'
defineProps({ icon: { type: String, default: 'inbox' }, title: String, text: String })
</script>

<template>
  <div class="empty-state">
    <span class="empty-icon"><Icon :name="icon" :size="22" /></span>
    <div class="empty-title">{{ title }}</div>
    <div v-if="text" class="muted">{{ text }}</div>
    <div v-if="$slots.default" class="empty-action"><slot /></div>
  </div>
</template>
