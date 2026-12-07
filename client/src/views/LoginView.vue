<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { errorMessage } from '../api/http'
import { t } from '../i18n'
import LanguageSwitcher from '../components/LanguageSwitcher.vue'

const auth = useAuthStore()
const router = useRouter()
const code = ref('')
const password = ref('')
const error = ref('')
const loading = ref(false)

async function submit() {
  error.value = ''
  loading.value = true
  try {
    await auth.login(code.value, password.value)
    router.push('/')
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="login-wrap">
    <form class="card login-card" @submit.prevent="submit">
      <h1>📚 E-Learning</h1>
      <p class="muted">{{ t('login.subtitle') }}</p>
      <div v-if="error" class="alert alert-error">{{ error }}</div>
      <div class="field">
        <label>{{ t('login.code') }}</label>
        <input v-model="code" autocomplete="username" autofocus required />
      </div>
      <div class="field">
        <label>{{ t('login.password') }}</label>
        <input v-model="password" type="password" autocomplete="current-password" required />
      </div>
      <button class="btn" style="width: 100%" :disabled="loading">
        {{ loading ? t('login.submitting') : t('login.submit') }}
      </button>
      <p class="muted small" style="margin-top: 14px">
        {{ t('login.demo') }} <span class="mono">Password@123</span>
      </p>
      <LanguageSwitcher class="lang-switch lang-switch-login" />
    </form>
  </div>
</template>
