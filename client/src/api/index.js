import http, { API_BASE, TOKEN_KEY } from './http'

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
  /** Duyệt thư mục: thư mục con + tài liệu của thư mục hiện tại (hoặc tìm kiếm trong tab). */
  browse: (params) => http.get('/documents/browse', { params }).then((r) => r.data),
  createFolder: (body) => http.post('/documents/folders', body).then((r) => r.data),
  updateFolder: (id, body) => http.put(`/documents/folders/${id}`, body).then((r) => r.data),
  removeFolder: (id) => http.delete(`/documents/folders/${id}`),
  get: (id) => http.get(`/documents/${id}`).then((r) => r.data),
  /** Tải nội dung file (kèm header Authorization) để trình xem csv/xlsx tự phân tích. */
  fileBuffer: (id) => http.get(`/documents/${id}/file`, { responseType: 'arraybuffer' }).then((r) => r.data),
  upload: (formData, onProgress) =>
    http
      .post('/documents', formData, {
        silent: true, // có thanh tiến độ riêng, không bật loading toàn trang
        onUploadProgress: (e) => e.total && onProgress?.(Math.round((e.loaded * 100) / e.total))
      })
      .then((r) => r.data),
  remove: (id) => http.delete(`/documents/${id}`),
  /** URL dùng cho <video>, <a>, window.open (không gửi được header nên truyền token qua query). */
  fileUrl: (id, download = false) =>
    `${API_BASE}/documents/${id}/file?download=${download}&access_token=${encodeURIComponent(
      localStorage.getItem(TOKEN_KEY) || ''
    )}`
}

export const planApi = {
  list: (params) => http.get('/training-plans', { params }).then((r) => r.data),
  /** Dashboard: số kế hoạch được giao / đã hoàn thành / còn lại (theo quyền xem). */
  stats: (params) => http.get('/training-plans/stats', { params }).then((r) => r.data),
  /** Trang Tổng quan: biểu đồ tròn + theo bộ phận/nhân viên, lọc theo khoảng ngày giao from…to. */
  dashboard: (params) => http.get('/training-plans/dashboard', { params }).then((r) => r.data),
  notifications: () => http.get('/training-plans/notifications').then((r) => r.data),
  extendPlanDeadline: (id, body) => http.put(`/training-plans/${id}/deadline`, body).then((r) => r.data),
  assignees: () => http.get('/training-plans/assignees').then((r) => r.data),
  get: (id) => http.get(`/training-plans/${id}`).then((r) => r.data),
  create: (body) => http.post('/training-plans', body).then((r) => r.data),
  /** Hoàn thành / bỏ hoàn thành một hạng mục. Ghi chú và tệp đính kèm không bắt buộc. */
  setCompletion: (id, taskId, { completed, note, files = [] }) => {
    const fd = new FormData()
    fd.append('Completed', completed)
    if (note) fd.append('Note', note)
    files.forEach((f) => fd.append('Files', f))
    return http.put(`/training-plans/${id}/tasks/${taskId}/completion`, fd).then((r) => r.data)
  },
  removeAttachment: (id, taskId, attachmentId) =>
    http.delete(`/training-plans/${id}/tasks/${taskId}/attachments/${attachmentId}`).then((r) => r.data),
  attachmentUrl: (id, taskId, attachmentId, download = false) =>
    `${API_BASE}/training-plans/${id}/tasks/${taskId}/attachments/${attachmentId}?download=${download}&access_token=${encodeURIComponent(
      localStorage.getItem(TOKEN_KEY) || ''
    )}`,
  extendDeadline: (id, taskId, body) =>
    http.put(`/training-plans/${id}/tasks/${taskId}/deadline`, body).then((r) => r.data),
  /** Mentor quản lý hạng mục sau khi kế hoạch đã được giao. */
  addTask: (id, body) => http.post(`/training-plans/${id}/tasks`, body).then((r) => r.data),
  updateTask: (id, taskId, body) => http.put(`/training-plans/${id}/tasks/${taskId}`, body).then((r) => r.data),
  removeTask: (id, taskId) => http.delete(`/training-plans/${id}/tasks/${taskId}`).then((r) => r.data),
  /** Đánh giá Đạt / Không đạt một hạng mục đã hoàn thành. */
  evaluateTask: (id, taskId, body) => http.post(`/training-plans/${id}/tasks/${taskId}/evaluation`, body).then((r) => r.data),
  /** Đánh Fail cả kế hoạch lớn (kèm lý do) bất cứ lúc nào. */
  failPlan: (id, body) => http.post(`/training-plans/${id}/fail`, body).then((r) => r.data),
  remove: (id) => http.delete(`/training-plans/${id}`)
}
