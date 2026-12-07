<script setup>
import { LOCALES, locale, setLocale, t } from '../i18n'
</script>

<template>
  <select class="lang-switch" :value="locale" :aria-label="t('nav.language')" @change="setLocale($event.target.value)">
    <option v-for="l in LOCALES" :key="l.code" :value="l.code">{{ l.label }}</option>
  </select>
</template>
