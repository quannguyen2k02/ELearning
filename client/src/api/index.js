import http, { TOKEN_KEY } from './http'

export const authApi = {
  login: (body) => http.post('/auth/login', body).then((r) => r.data),
  me: () => http.get('/auth/me').then((r) => r.data),
  changePassword: (body) => http.post('/auth/change-password', body)
}

export const departmentApi = {
  list: () => http.get('/departments').then((r) => r.data),
  create: (body) => http.post('/departments', body).then((r) => r.data),
  update: (id, body) => http.put(`/departments/${id}`, body).then((r) => r.data),
  remove: (id) => http.delete(`/departments/${id}`)
}

export const employeeApi = {
  list: (params) => http.get('/employees', { params }).then((r) => r.data),
  create: (body) => http.post('/employees', body).then((r) => r.data),
  update: (id, body) => http.put(`/employees/${id}`, body).then((r) => r.data),
  setActive: (id, isActive) => http.put(`/employees/${id}/active`, { isActive }),
  resetPassword: (id, newPassword) => http.post(`/employees/${id}/reset-password`, { newPassword })
}

export const documentApi = {
  search: (params) => http.get('/documents', { params }).then((r) => r.data),
  upload: (formData, onProgress) =>
    http
      .post('/documents', formData, {
        onUploadProgress: (e) => e.total && onProgress?.(Math.round((e.loaded * 100) / e.total))
      })
      .then((r) => r.data),
  remove: (id) => http.delete(`/documents/${id}`),
  /** URL dùng cho <video>, <a>, window.open (không gửi được header nên truyền token qua query). */
  fileUrl: (id, download = false) =>
    `/api/documents/${id}/file?download=${download}&access_token=${encodeURIComponent(
      localStorage.getItem(TOKEN_KEY) || ''
    )}`
}

export const planApi = {
  list: (params) => http.get('/training-plans', { params }).then((r) => r.data),
  notifications: () => http.get('/training-plans/notifications').then((r) => r.data),
  extendPlanDeadline: (id, body) => http.put(`/training-plans/${id}/deadline`, body).then((r) => r.data),
  assignees: () => http.get('/training-plans/assignees').then((r) => r.data),
  get: (id) => http.get(`/training-plans/${id}`).then((r) => r.data),
  create: (body) => http.post('/training-plans', body).then((r) => r.data),
  setCompletion: (id, taskId, completed) =>
    http.put(`/training-plans/${id}/tasks/${taskId}/completion`, { completed }).then((r) => r.data),
  extendDeadline: (id, taskId, body) =>
    http.put(`/training-plans/${id}/tasks/${taskId}/deadline`, body).then((r) => r.data),
  evaluate: (id, body) => http.post(`/training-plans/${id}/evaluation`, body).then((r) => r.data),
  remove: (id) => http.delete(`/training-plans/${id}`)
}
