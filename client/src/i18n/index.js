import { ref } from 'vue'
import vi from './locales/vi'
import en from './locales/en'
import zh from './locales/zh'

export const LOCALES = [
  { code: 'vi', label: 'Tiếng Việt', tag: 'vi-VN' },
  { code: 'en', label: 'English', tag: 'en-US' },
  { code: 'zh', label: '简体中文', tag: 'zh-CN' }
]

const messages = { vi, en, zh }
const STORAGE_KEY = 'elearning_locale'

function initial() {
  try {
    const saved = localStorage.getItem(STORAGE_KEY)
    if (saved && messages[saved]) return saved
  } catch { /* bỏ qua */ }
  return 'vi'
}

export const locale = ref(initial())
document.documentElement.lang = locale.value === 'zh' ? 'zh-CN' : locale.value

export function setLocale(code) {
  if (!messages[code]) return
  locale.value = code
  document.documentElement.lang = code === 'zh' ? 'zh-CN' : code
  try { localStorage.setItem(STORAGE_KEY, code) } catch { /* bỏ qua */ }
}

/** Dịch theo ngôn ngữ hiện tại; thiếu khóa thì lùi về tiếng Việt, rồi tới chính khóa. */
export function t(key, params) {
  let text = messages[locale.value]?.[key] ?? messages.vi[key] ?? key
  if (params) for (const [k, v] of Object.entries(params)) text = text.replaceAll(`{${k}}`, v)
  return text
}

export const localeTag = () => LOCALES.find((l) => l.code === locale.value).tag
