<script setup>
import { loadingState } from '../composables/loading'
</script>

<template>
  <div class="top-loader" :class="{ active: loadingState.showBar }" role="progressbar" aria-hidden="true">
    <div class="top-loader-bar"></div>
  </div>
  <div v-if="loadingState.showOverlay" class="content-loading" aria-live="polite">
    <span class="spinner"></span>
  </div>
</template>
