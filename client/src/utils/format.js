export const ROLE_LABELS = {
  Manager: 'Manager',
  IDL: 'IDL',
  Mentor: 'Mentor',
  Admin: 'Admin'
}

export const GENDER_LABELS = { Unspecified: '—', Male: 'Nam', Female: 'Nữ', Other: 'Khác' }

export const CATEGORY_LABELS = { Overview: 'Tổng quan', Professional: 'Chuyên môn' }

export const KIND_LABELS = {
  Pdf: 'PDF',
  Video: 'Video',
  Excel: 'Excel',
  Word: 'Word',
  PowerPoint: 'PowerPoint',
  Image: 'Hình ảnh',
  Audio: 'Âm thanh',
  Archive: 'Nén',
  Text: 'Văn bản',
  Other: 'Khác'
}

export const PLAN_STATUS = {
  InProgress: { label: 'Đang thực hiện', cls: 'badge-blue' },
  AwaitingEvaluation: { label: 'Chờ đánh giá', cls: 'badge-amber' },
  Passed: { label: 'Pass', cls: 'badge-green' },
  Failed: { label: 'Fail', cls: 'badge-red' }
}

export function formatDate(value) {
  if (!value) return '—'
  return new Date(value).toLocaleDateString('vi-VN')
}

export function formatDateTime(value) {
  if (!value) return '—'
  return new Date(value).toLocaleString('vi-VN')
}

export function formatSize(bytes) {
  if (bytes == null) return ''
  const units = ['B', 'KB', 'MB', 'GB']
  let i = 0
  let n = bytes
  while (n >= 1024 && i < units.length - 1) {
    n /= 1024
    i++
  }
  return `${n.toFixed(i === 0 ? 0 : 1)} ${units[i]}`
}

/** <input type="date"> (yyyy-MM-dd) -> ISO UTC của 00:00:00 đầu ngày theo giờ máy người dùng. */
export function startOfDayIso(dateStr) {
  const [y, m, d] = dateStr.split('-').map(Number)
  return new Date(y, m - 1, d, 0, 0, 0).toISOString()
}

/** <input type="date"> (yyyy-MM-dd) -> ISO UTC của 23:59:59 cuối ngày theo giờ máy người dùng. */
export function endOfDayIso(dateStr) {
  const [y, m, d] = dateStr.split('-').map(Number)
  return new Date(y, m - 1, d, 23, 59, 59).toISOString()
}

/** ISO (UTC) -> yyyy-MM-dd theo giờ máy người dùng, dùng cho <input type="date">. */
export function toDateStr(iso) {
  const d = new Date(iso)
  const pad = (n) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
}

export function todayStr() {
  const d = new Date()
  const pad = (n) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
}
