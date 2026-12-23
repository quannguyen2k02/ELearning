import { reactive, watch } from 'vue'

// Theo dõi các lời gọi API đang chờ để hiện hiệu ứng loading.
//  - pending : tổng số request đang chạy (trừ request đánh dấu silent như upload có thanh tiến độ riêng)
//  - reads   : số request GET đang chạy (tải dữ liệu)
//  - showBar     : hiện thanh tiến trình trên cùng (sau 150ms để tránh nhấp nháy với request nhanh)
//  - showOverlay : làm mờ vùng nội dung + hiện vòng quay khi đang tải dữ liệu lâu hơn 300ms
export const loadingState = reactive({ pending: 0, reads: 0, showBar: false, showOverlay: false })

export function trackRequestStart(config) {
  if (config.silent) return
  config.__tracked = true
  loadingState.pending++
  if ((config.method || 'get').toLowerCase() === 'get') {
    config.__trackedRead = true
    loadingState.reads++
  }
}

export function trackRequestEnd(config) {
  if (!config?.__tracked) return
  config.__tracked = false
  loadingState.pending = Math.max(0, loadingState.pending - 1)
  if (config.__trackedRead) {
    config.__trackedRead = false
    loadingState.reads = Math.max(0, loadingState.reads - 1)
  }
}

function debounced(getter, setter, showDelay, hideDelay) {
  let timer
  watch(getter, (active) => {
    clearTimeout(timer)
    timer = setTimeout(() => setter(active), active ? showDelay : hideDelay)
  })
}

debounced(() => loadingState.pending > 0, (v) => (loadingState.showBar = v), 150, 250)
debounced(() => loadingState.reads > 0, (v) => (loadingState.showOverlay = v), 300, 120)
