<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { errorMessage } from '../api/http'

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
      <p class="muted">Đăng nhập bằng mã nhân viên</p>
      <div v-if="error" class="alert alert-error">{{ error }}</div>
      <div class="field">
        <label>Mã nhân viên</label>
        <input v-model="code" autocomplete="username" autofocus required />
      </div>
      <div class="field">
        <label>Mật khẩu</label>
        <input v-model="password" type="password" autocomplete="current-password" required />
      </div>
      <button class="btn" style="width: 100%" :disabled="loading">
        {{ loading ? 'Đang đăng nhập...' : 'Đăng nhập' }}
      </button>
      <p class="muted small" style="margin-top: 14px">
        Tài khoản mẫu: ADMIN01 / MGR01 / MEN01 / IDL01 / IDL02 — mật khẩu <span class="mono">Password@123</span>
      </p>
    </form>
  </div>
</template>
