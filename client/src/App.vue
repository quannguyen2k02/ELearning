<script setup>
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from './stores/auth'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const showShell = computed(() => !route.meta.public)

function logout() {
  auth.logout()
  router.push('/login')
}
</script>

<template>
  <router-view v-if="!showShell" />

  <div v-else class="shell">
    <aside class="sidebar">
      <div class="brand">📚 E-Learning</div>
      <nav>
        <router-link to="/documents">Tài liệu</router-link>
        <router-link v-if="auth.canViewEmployees" to="/employees">Hồ sơ nhân viên</router-link>
        <router-link v-if="auth.canViewDepartments" to="/departments">Bộ phận</router-link>
        <router-link to="/plans">Kế hoạch đào tạo</router-link>
      </nav>
      <div v-if="auth.user" class="user">
        <div class="name">{{ auth.user.fullName }}</div>
        <div class="small">{{ auth.user.employeeCode }} · {{ auth.user.role }}</div>
        <button class="btn-secondary btn-sm" @click="logout">Đăng xuất</button>
      </div>
    </aside>
    <main class="content">
      <router-view :key="route.fullPath" />
    </main>
  </div>
</template>
