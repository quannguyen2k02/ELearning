<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from './stores/auth'
import { useNotificationStore } from './stores/notifications'
import { initials, roleLabel } from './utils/format'
import { t } from './i18n'
import LanguageSwitcher from './components/LanguageSwitcher.vue'
import Icon from './components/Icon.vue'
import DialogHost from './components/DialogHost.vue'
import GlobalLoading from './components/GlobalLoading.vue'
import ChangePasswordModal from './components/ChangePasswordModal.vue'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()
const notif = useNotificationStore()

const showPwd = ref(false)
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
    <header class="site-header">
      <!-- Tầng 1: thương hiệu + tiện ích -->
      <div class="site-header-top">
        <router-link to="/" class="brand" :aria-label="t('brand.sub')">
          <span class="brand-mark"><Icon name="book" :size="19" /></span>
          <div>
            <div class="brand-name">E-Learning</div>
            <div class="brand-sub">{{ t('brand.sub') }}</div>
          </div>
        </router-link>

        <div class="topbar-right">
          <LanguageSwitcher class="lang-switch" />
          <div v-if="auth.user" class="user">
            <span class="avatar">{{ initials(auth.user.fullName) }}</span>
            <div class="user-info">
              <div class="name">{{ auth.user.fullName }}</div>
              <div class="meta">{{ roleLabel(auth.user.role) }}, {{ auth.user.departmentName }}</div>
            </div>
            <button class="icon-btn" :title="t('nav.changePassword')" :aria-label="t('nav.changePassword')" @click="showPwd = true"><Icon name="lock" /></button>
            <button class="icon-btn" :title="t('nav.logout')" :aria-label="t('nav.logout')" @click="logout"><Icon name="logout" /></button>
          </div>
        </div>
      </div>

      <!-- Tầng 2: menu ngang -->
      <div class="site-header-nav">
        <nav class="topnav" :aria-label="t('brand.sub')">
          <router-link to="/dashboard"><Icon name="chart" /><span>{{ t('nav.dashboard') }}</span></router-link>
          <router-link to="/documents"><Icon name="file" /><span>{{ t('nav.documents') }}</span></router-link>
          <router-link v-if="auth.canViewEmployees" to="/employees"><Icon name="users" /><span>{{ t('nav.employees') }}</span></router-link>
          <router-link v-if="auth.canViewDepartments" to="/departments"><Icon name="building" /><span>{{ t('nav.departments') }}</span></router-link>
          <router-link to="/plans">
            <Icon name="clipboard" /><span>{{ t('nav.plans') }}</span>
            <span v-if="notif.hasAlert" class="dot-red" :title="notif.message" />
          </router-link>
        </nav>
      </div>
    </header>

    <main class="content">
      <router-view :key="route.fullPath" />
    </main>

    <ChangePasswordModal v-if="showPwd" @close="showPwd = false" />
  </div>

  <GlobalLoading />
  <DialogHost />
</template>
