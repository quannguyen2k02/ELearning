import { defineStore } from 'pinia'
import { planApi } from '../api'
import { t } from '../i18n'

let timer = null

/** Chấm đỏ ở menu "Kế hoạch đào tạo": nhân viên có kế hoạch chưa hoàn thành hoặc quá hạn. */
export const useNotificationStore = defineStore('notifications', {
  state: () => ({ pendingPlans: 0, overduePlans: 0, overdueTasks: 0 }),
  getters: {
    hasAlert: (s) => s.pendingPlans > 0,
    message: (s) => {
      if (!s.pendingPlans) return ''
      return s.overduePlans
        ? t('notif.pendingOverdue', { n: s.pendingPlans, o: s.overduePlans })
        : t('notif.pending', { n: s.pendingPlans })
    }
  },
  actions: {
    async refresh() {
      try {
        this.$patch(await planApi.notifications())
      } catch {
        /* bỏ qua lỗi tạm thời */
      }
    },
    start() {
      this.refresh()
      if (!timer) timer = setInterval(() => this.refresh(), 60000)
    },
    stop() {
      if (timer) clearInterval(timer)
      timer = null
      this.$patch({ pendingPlans: 0, overduePlans: 0, overdueTasks: 0 })
    }
  }
})
