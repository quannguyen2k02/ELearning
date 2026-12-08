<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from './stores/auth'
import { useNotificationStore } from './stores/notifications'
import { initials, roleLabel } from './utils/format'
import { t } from './i18n'
import LanguageSwitcher from './components/LanguageSwitcher.vue'
import Icon from './components/Icon.vue'
import ChangePasswordModal from './components/ChangePasswordModal.vue'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const notif = useNotificationStore()

const showShell = computed(() => !route.meta.public && !route.meta.bare)
const showChangePassword = ref(false)

// Bật / tắt chấm đỏ theo trạng thái đăng nhập; cập nhật lại mỗi lần chuyển trang
watch(() => auth.user, (u) => (u ? notif.start() : notif.stop()), { immediate: true })
watch(() => route.fullPath, () => auth.user && notif.refresh())

function logout() {
  showChangePassword.value = false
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
          <div class="brand-sub">{{ t('brand.sub') }}</div>
        </div>
      </div>

      <nav>
        <router-link to="/documents"><Icon name="file" /><span>{{ t('nav.documents') }}</span></router-link>
        <router-link v-if="auth.canViewEmployees" to="/employees"><Icon name="users" /><span>{{ t('nav.employees') }}</span></router-link>
        <router-link v-if="auth.canViewDepartments" to="/departments"><Icon name="building" /><span>{{ t('nav.departments') }}</span></router-link>
        <router-link to="/plans">
          <Icon name="clipboard" /><span>{{ t('nav.plans') }}</span>
          <span v-if="notif.hasAlert" class="dot-red" :title="notif.message" />
        </router-link>
      </nav>

      <div v-if="auth.user" class="user">
        <span class="avatar">{{ initials(auth.user.fullName) }}</span>
        <div class="user-info">
          <div class="name">{{ auth.user.fullName }}</div>
          <div class="meta">{{ roleLabel(auth.user.role) }}, {{ auth.user.departmentName }}</div>
        </div>
        <button class="icon-btn" :title="t('pwd.title')" :aria-label="t('pwd.title')" @click="showChangePassword = true"><Icon name="key" /></button>
        <button class="icon-btn" :title="t('nav.logout')" :aria-label="t('nav.logout')" @click="logout"><Icon name="logout" /></button>
      </div>
      <LanguageSwitcher class="lang-switch" />
    </aside>

    <main class="content">
      <router-view :key="route.fullPath" />
    </main>

    <ChangePasswordModal v-if="showChangePassword" @close="showChangePassword = false" />
  </div>
</template>
