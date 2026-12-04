<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { errorMessage } from '../api/http'
import Icon from '../components/Icon.vue'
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
          <div class="brand-sub">Đào tạo nội bộ</div>
        </div>
      </div>

      <div>
        <h2>Tài liệu và kế hoạch đào tạo của bộ phận bạn, ở một nơi</h2>
        <ul>
          <li><Icon name="file" /> Tra cứu tài liệu tổng quan và chuyên môn</li>
          <li><Icon name="clipboard" /> Theo dõi từng việc trong kế hoạch đào tạo</li>
          <li><Icon name="alert" /> Biết ngay khi có việc sắp hoặc đã quá hạn</li>
        </ul>
        <TaskStrip :total="6" :done="4" />
      </div>

      <div class="small" style="color: rgba(255, 255, 255, .7)">Đăng nhập bằng mã nhân viên được cấp.</div>
    </section>

    <section class="login-form-wrap">
      <form class="login-card" @submit.prevent="submit">
        <h1>Đăng nhập</h1>
        <p class="muted" style="margin: 0 0 22px">Nhập mã nhân viên và mật khẩu của bạn.</p>

        <div v-if="error" class="alert alert-error" role="alert">{{ error }}</div>

        <div class="field">
          <label for="code">Mã nhân viên</label>
          <input id="code" v-model="code" autocomplete="username" autofocus required />
        </div>
        <div class="field">
          <label for="pwd">Mật khẩu</label>
          <input id="pwd" v-model="password" type="password" autocomplete="current-password" required />
        </div>
        <button class="btn" style="width: 100%; height: 42px; margin-top: 4px" :disabled="loading">
          {{ loading ? 'Đang đăng nhập...' : 'Đăng nhập' }}
        </button>

        <div class="login-hint">
          Tài khoản mẫu: ADMIN01, MGR01, MEN01, IDL01, IDL02. Mật khẩu <strong>Password@123</strong>.
        </div>
      </form>
    </section>
  </div>
</template>
