<script setup>
import { t } from '../i18n'

defineProps({ title: String, wide: Boolean })
const emit = defineEmits(['close'])
</script>

<template>
  <div class="modal-backdrop" @mousedown.self="emit('close')">
    <div class="modal" :class="{ wide }">
      <div class="modal-head">
        <h2>{{ title }}</h2>
        <button class="close" type="button" :aria-label="t('common.close')" @click="emit('close')">×</button>
      </div>
      <slot />
    </div>
  </div>
</template>
