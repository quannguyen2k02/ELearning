import axios from 'axios'

export const TOKEN_KEY = 'elearning_token'

const http = axios.create({ baseURL: '/api' })

http.interceptors.request.use((config) => {
  const token = localStorage.getItem(TOKEN_KEY)
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

http.interceptors.response.use(
  (res) => res,
  (error) => {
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
  if (error?.response?.status === 403) return 'Bạn không có quyền thực hiện thao tác này.'
  if (error?.response?.status === 413) return 'File quá lớn.'
  return error?.message || 'Đã xảy ra lỗi.'
}

export default http
