import { defineStore } from 'pinia'
import { authApi } from '../api'
import { TOKEN_KEY } from '../api/http'

export const useAuthStore = defineStore('auth', {
  state: () => ({
    token: localStorage.getItem(TOKEN_KEY),
    user: null
  }),
  getters: {
    isLoggedIn: (s) => !!s.token,
    role: (s) => s.user?.role,
    isAdmin: (s) => s.user?.role === 'Admin',
    // Ai đăng nhập cũng được thêm tài liệu (không-Admin chỉ cho bộ phận mình)
    canUploadDocuments: (s) => !!s.user,
    // Manager & Admin được xóa tài liệu
    canManageDocuments: (s) => ['Manager', 'Admin'].includes(s.user?.role),
    // Cấp trên giao cho cấp dưới: Admin > Manager > Mentor > IDL
    canAssignPlans: (s) => ['Admin', 'Manager', 'Mentor'].includes(s.user?.role),
    canViewEmployees: (s) => ['Admin', 'Manager'].includes(s.user?.role),
    canViewDepartments: (s) => s.user?.role === 'Admin'
  },
  actions: {
    async login(employeeCode, password) {
      const res = await authApi.login({ employeeCode, password })
      this.token = res.token
      this.user = res.user
      localStorage.setItem(TOKEN_KEY, res.token)
    },
    async loadUser() {
      if (!this.token || this.user) return
      try {
        this.user = await authApi.me()
      } catch {
        this.logout()
      }
    },
    logout() {
      this.token = null
      this.user = null
      localStorage.removeItem(TOKEN_KEY)
    }
  }
})
