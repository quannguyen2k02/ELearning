<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { errorMessage } from '../api/http'
import Icon from '../components/Icon.vue'
import { t } from '../i18n'
import LanguageSwitcher from '../components/LanguageSwitcher.vue'
import TaskStrip from '../components/TaskStrip.vue'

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
  <div class="login">
    <section class="login-side">
      <div class="brand" style="padding: 0">
        <span class="brand-mark"><Icon name="book" :size="19" /></span>
        <div>
          <div class="brand-name">E-Learning</div>
          <div class="brand-sub">{{ t('brand.sub') }}</div>
        </div>
      </div>

      <div>
        <h2>{{ t('login.tagline') }}</h2>
        <ul>
          <li><Icon name="file" /> {{ t('login.f1') }}</li>
          <li><Icon name="clipboard" /> {{ t('login.f2') }}</li>
          <li><Icon name="alert" /> {{ t('login.f3') }}</li>
        </ul>
        <TaskStrip :total="6" :done="4" />
      </div>

      <div class="small" style="color: rgba(255, 255, 255, .7)">{{ t('login.sideFoot') }}</div>
    </section>

    <section class="login-form-wrap">
      <form class="login-card" @submit.prevent="submit">
        <h1>{{ t('login.heading') }}</h1>
        <p class="muted" style="margin: 0 0 22px">{{ t('login.lead') }}</p>

        <div v-if="error" class="alert alert-error" role="alert">{{ error }}</div>

        <div class="field">
          <label for="code">{{ t('login.code') }}</label>
          <input id="code" v-model="code" autocomplete="username" autofocus required />
        </div>
        <div class="field">
          <label for="pwd">{{ t('login.password') }}</label>
          <input id="pwd" v-model="password" type="password" autocomplete="current-password" required />
        </div>
        <button class="btn" style="width: 100%; height: 42px; margin-top: 4px" :disabled="loading">
          {{ loading ? t('login.submitting') : t('login.submit') }}
        </button>

        <div class="login-hint">
          {{ t('login.demo2') }} <strong>Password@123</strong>.
        </div>
        <LanguageSwitcher class="lang-switch lang-switch-login" />
      </form>
    </section>
  </div>
</template>
