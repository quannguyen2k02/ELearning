import { t, localeTag } from '../i18n'

// Khóa (giá trị enum từ API) theo thứ tự hiển thị; nhãn lấy từ i18n để đổi được ngôn ngữ.
export const ROLE_KEYS = ['Manager', 'IDL', 'Mentor', 'Admin']
export const GENDER_KEYS = ['Unspecified', 'Male', 'Female', 'Other']
export const CATEGORY_KEYS = ['Overview', 'Professional']
export const KIND_KEYS = ['Pdf', 'Video', 'Excel', 'Word', 'PowerPoint', 'Image', 'Audio', 'Archive', 'Text', 'Other']
export const PLAN_STATUS_KEYS = ['InProgress', 'AwaitingEvaluation', 'Passed', 'Failed']

export const roleLabel = (k) => t(`role.${k}`)
export const genderLabel = (k) => t(`gender.${k}`)
export const categoryLabel = (k) => t(`cat.${k}`)
export const kindLabel = (k) => t(`kind.${k}`)
export const statusLabel = (k) => t(`status.${k}`)

export const STATUS_CLASS = {
  InProgress: 'badge-blue',
  AwaitingEvaluation: 'badge-amber',
  Passed: 'badge-green',
  Failed: 'badge-red'
}

export function formatDate(value) {
  if (!value) return '—'
  return new Date(value).toLocaleDateString(localeTag())
}

export function formatDateTime(value) {
  if (!value) return '—'
  return new Date(value).toLocaleString(localeTag())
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

/** Chữ cái đầu của tên (tối đa 2) cho avatar. */
export function initials(name) {
  const parts = (name || '').trim().split(/\s+/).filter(Boolean)
  if (!parts.length) return '?'
  const first = parts[0][0]
  const last = parts.length > 1 ? parts[parts.length - 1][0] : ''
  return (first + last).toUpperCase()
}

/** Đuôi file (viết hoa, tối đa 4 ký tự) cho ô loại file. */
export function fileExt(fileName) {
  const i = (fileName || '').lastIndexOf('.')
  return i < 0 ? 'FILE' : fileName.slice(i + 1).toUpperCase().slice(0, 4)
}
