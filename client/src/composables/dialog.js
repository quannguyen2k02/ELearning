import { reactive } from 'vue'

// Hộp thoại dùng chung thay cho alert / confirm / prompt của trình duyệt.
// Mọi hộp thoại đều hiển thị qua <DialogHost /> (đặt một lần trong App.vue) nên giao diện đồng bộ.
//
//   if (await confirmDialog({ message: '...', danger: true })) { ... }
//   const name = await promptDialog({ title: '...', label: '...', defaultValue: '...' })   // null nếu hủy
//   await alertDialog({ message: '...' })

export const dialogState = reactive({ current: null })
const queue = []

function open(spec) {
  return new Promise((resolve) => {
    queue.push({ ...spec, resolve })
    if (!dialogState.current) next()
  })
}

function next() {
  dialogState.current = queue.shift() ?? null
}

/** Được gọi bởi DialogHost khi người dùng đóng hộp thoại. */
export function settleDialog(value) {
  const cur = dialogState.current
  if (!cur) return
  dialogState.current = null
  cur.resolve(value)
  next()
}

/** Xác nhận Có / Không. Trả về true / false. */
export function confirmDialog({ title, message, confirmText, cancelText, danger = false } = {}) {
  return open({ kind: 'confirm', title, message, confirmText, cancelText, danger }).then(Boolean)
}

/** Thông báo một nút Đóng. */
export function alertDialog({ title, message, okText } = {}) {
  return open({ kind: 'alert', title, message, okText }).then(() => undefined)
}

/**
 * Nhập một giá trị. Trả về chuỗi (đã cắt khoảng trắng) hoặc null nếu người dùng hủy.
 * type: 'text' | 'password' | 'textarea'
 */
export function promptDialog({
  title, message, label, placeholder, defaultValue = '', type = 'text',
  required = true, minLength, maxLength, confirmText, cancelText, danger = false
} = {}) {
  return open({
    kind: 'prompt', title, message, label, placeholder, defaultValue, type,
    required, minLength, maxLength, confirmText, cancelText, danger
  })
}
