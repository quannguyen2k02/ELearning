<script setup>
import { computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from './stores/auth'
import { useNotificationStore } from './stores/notifications'
import { t } from './i18n'
import { roleLabel } from './utils/format'
import LanguageSwitcher from './components/LanguageSwitcher.vue'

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
        <router-link to="/documents">{{ t('nav.documents') }}</router-link>
        <router-link v-if="auth.canViewEmployees" to="/employees">{{ t('nav.employees') }}</router-link>
        <router-link v-if="auth.canViewDepartments" to="/departments">{{ t('nav.departments') }}</router-link>
        <router-link to="/plans">
          {{ t('nav.plans') }}
          <span v-if="notif.hasAlert" class="dot-red" :title="notif.message" />
        </router-link>
      </nav>

      <div v-if="auth.user" class="user">
        <div class="name">{{ auth.user.fullName }}</div>
        <div class="small">{{ auth.user.employeeCode }} · {{ roleLabel(auth.user.role) }}</div>
        <LanguageSwitcher class="lang-switch" />
        <button class="btn-secondary btn-sm" @click="logout">{{ t('nav.logout') }}</button>
      </div>
    </aside>

    <main class="content">
      <router-view :key="route.fullPath" />
    </main>
  </div>
</template>
