<script setup>
import { computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from './stores/auth'
import { useNotificationStore } from './stores/notifications'
import { initials } from './utils/format'
import Icon from './components/Icon.vue'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const notif = useNotificationStore()

const showShell = computed(() => !route.meta.public && !route.meta.bare)

// Bật / tắt chấm đỏ theo trạng thái đăng nhập; cập nhật lại mỗi lần chuyển trang
watch(() => auth.user, (u) => (u ? notif.start() : notif.stop()), { immediate: true })
watch(() => route.fullPath, () => auth.user && notif.refresh())

function logout() {
  auth.logout()
  router.push('/login')
}
</script>

<template>
  <router-view v-if="!showShell" />

  <div v-else class="shell">
    <aside class="sidebar">
      <div class="brand">
        <span class="brand-mark"><Icon name="book" :size="19" /></span>
        <div>
          <div class="brand-name">E-Learning</div>
          <div class="brand-sub">Đào tạo nội bộ</div>
        </div>
      </div>

      <nav>
        <router-link to="/documents"><Icon name="file" /><span>Tài liệu</span></router-link>
        <router-link v-if="auth.canViewEmployees" to="/employees"><Icon name="users" /><span>Hồ sơ nhân viên</span></router-link>
        <router-link v-if="auth.canViewDepartments" to="/departments"><Icon name="building" /><span>Bộ phận</span></router-link>
        <router-link to="/plans">
          <Icon name="clipboard" /><span>Kế hoạch đào tạo</span>
          <span v-if="notif.hasAlert" class="dot-red" :title="notif.message" />
        </router-link>
      </nav>

      <div v-if="auth.user" class="user">
        <span class="avatar">{{ initials(auth.user.fullName) }}</span>
        <div class="user-info">
          <div class="name">{{ auth.user.fullName }}</div>
          <div class="meta">{{ auth.user.role }}, {{ auth.user.departmentName }}</div>
        </div>
        <button class="icon-btn" title="Đăng xuất" aria-label="Đăng xuất" @click="logout"><Icon name="logout" /></button>
      </div>
    </aside>

    <main class="content">
      <router-view :key="route.fullPath" />
    </main>
  </div>
</template>
