import axios from 'axios'

import { t, locale } from '../i18n'
import { trackRequestStart, trackRequestEnd } from '../composables/loading'

export const TOKEN_KEY = 'elearning_token'

// Mặc định gọi /api cùng origin (qua proxy của Vite hoặc khi API tự phục vụ giao diện).
// Khi giao diện đặt ở port riêng, khai báo VITE_API_URL (ví dụ http://10.69.230.66:8075) trong .env.production
// để gọi thẳng API, không đi qua proxy (tải file lớn ổn định hơn). API cần khai báo origin này ở Cors:Origins.
export const API_BASE = ((import.meta.env.VITE_API_URL || '').replace(/\/+$/, '')) + '/api'

const http = axios.create({ baseURL: API_BASE })

http.interceptors.request.use((config) => {
  const token = localStorage.getItem(TOKEN_KEY)
  if (token) config.headers.Authorization = `Bearer ${token}`
  config.headers['Accept-Language'] = locale.value === 'zh' ? 'zh-CN' : locale.value
  trackRequestStart(config)
  return config
})

http.interceptors.response.use(
  (res) => {
    trackRequestEnd(res.config)
    return res
  },
  (error) => {
    trackRequestEnd(error.config)
    const isLogin = error.config?.url?.includes('/auth/login')
    if (error.response?.status === 401 && !isLogin) {
      localStorage.removeItem(TOKEN_KEY)
      if (location.pathname !== '/login') location.href = '/login'
    }
    return Promise.reject(error)
  }
)

/** Lấy thông báo lỗi dễ đọc từ ProblemDetails / ValidationProblemDetails. */
export function errorMessage(error) {
  const data = error?.response?.data
  if (data?.errors) return Object.values(data.errors).flat().join(' ')
  if (data?.detail) return data.detail
  if (error?.response?.status === 403) return t('err.forbidden')
  if (error?.response?.status === 413) return t('err.tooLarge')
  if (error?.response?.status === 429) return t('err.busy')
  return error?.message || t('err.generic')
}

export default http
