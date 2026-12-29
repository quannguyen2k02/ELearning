import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const routes = [
  { path: '/login', name: 'login', component: () => import('../views/LoginView.vue'), meta: { public: true } },
  { path: '/', redirect: '/dashboard' },
  { path: '/dashboard', name: 'dashboard', component: () => import('../views/DashboardView.vue') },
  { path: '/documents', name: 'documents', component: () => import('../views/DocumentsView.vue') },
  // Trang xem trực tiếp csv / xlsx (mở ở tab mới, không có sidebar)
  { path: '/view/:id', name: 'doc-view', component: () => import('../views/DocViewView.vue'), props: true, meta: { bare: true } },
  {
    path: '/employees',
    name: 'employees',
    component: () => import('../views/EmployeesView.vue'),
    meta: { roles: ['Admin', 'Manager'] }
  },
  {
    path: '/departments',
    name: 'departments',
    component: () => import('../views/DepartmentsView.vue'),
    meta: { roles: ['Admin'] }
  },
  { path: '/plans', name: 'plans', component: () => import('../views/PlansView.vue') },
  {
    path: '/plans/new',
    name: 'plan-new',
    component: () => import('../views/PlanCreateView.vue'),
    meta: { roles: ['Admin', 'Manager', 'Mentor'] }
  },
  { path: '/plans/:id', name: 'plan-detail', component: () => import('../views/PlanDetailView.vue'), props: true },
  { path: '/:pathMatch(.*)*', redirect: '/' }
]

const router = createRouter({ history: createWebHistory(), routes })

router.beforeEach(async (to) => {
  const auth = useAuthStore()
  if (to.meta.public) return auth.isLoggedIn ? '/' : true
  if (!auth.isLoggedIn) return '/login'

  await auth.loadUser()
  if (!auth.isLoggedIn) return '/login'
  if (to.meta.roles && !to.meta.roles.includes(auth.role)) return '/'
  return true
})

export default router
