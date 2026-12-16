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
    <header class="login-top">
      <div class="brand">
        <span class="brand-mark"><Icon name="book" :size="19" /></span>
        <div>
          <div class="brand-name">E-Learning</div>
          <div class="brand-sub">{{ t('brand.sub') }}</div>
        </div>
      </div>
      <LanguageSwitcher class="lang-switch" />
    </header>

    <div class="login-hero">
      <section class="login-side">
        <div class="hero-pill"><Icon name="shield" :size="14" /> {{ t('brand.sub') }}</div>
        <h1 class="hero-title">{{ t('login.heroTitle') }} <span class="accent">{{ t('login.heroAccent') }}</span></h1>
        <p class="hero-lead">{{ t('login.tagline') }}</p>
        <ul class="hero-features">
          <li><span class="hero-ic"><Icon name="file" :size="18" /></span>{{ t('login.f1') }}</li>
          <li><span class="hero-ic"><Icon name="clipboard" :size="18" /></span>{{ t('login.f2') }}</li>
          <li><span class="hero-ic"><Icon name="alert" :size="18" /></span>{{ t('login.f3') }}</li>
        </ul>
        <TaskStrip class="hero-strip" :total="6" :done="4" />
      </section>

      <section class="login-form-wrap">
        <div class="login-card">
          <div class="login-greet">
            <div class="greet-big">{{ t('login.greet') }}</div>
            <div class="greet-sub">{{ t('login.greetSub') }}</div>
          </div>

          <form @submit.prevent="submit">
            <div v-if="error" class="alert alert-error" role="alert">{{ error }}</div>

            <div class="field">
              <label for="code">{{ t('login.code') }}</label>
              <input id="code" v-model="code" autocomplete="username" autofocus required />
            </div>
            <div class="field">
              <label for="pwd">{{ t('login.password') }}</label>
              <input id="pwd" v-model="password" type="password" autocomplete="current-password" required />
            </div>
            <button class="btn" :disabled="loading">
              {{ loading ? t('login.submitting') : t('login.submit') }}
            </button>
          </form>
        </div>
      </section>
    </div>
  </div>
</template>
