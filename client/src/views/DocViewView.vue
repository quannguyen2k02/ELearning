<script setup>
import { ref, computed, onMounted } from 'vue'
import readXlsxFile, { readSheetNames } from 'read-excel-file'
import { documentApi } from '../api'
import { errorMessage } from '../api/http'
import { parseCsv } from '../utils/csv'
import { formatSize } from '../utils/format'

const props = defineProps({ id: String })

const MAX_BYTES = 15 * 1024 * 1024 // file lớn hơn thì nên tải về
const MAX_ROWS = 2000

const doc = ref(null)
const sheets = ref([]) // [{ name, rows, truncated }]
const active = ref(0)
const loading = ref(true)
const error = ref('')

const current = computed(() => sheets.value[active.value])
const maxCols = computed(() => Math.max(0, ...(current.value?.rows ?? []).map((r) => r.length)))

function cellText(v) {
  if (v === null || v === undefined) return ''
  if (v instanceof Date) return v.toLocaleDateString('vi-VN')
  return String(v)
}

function pack(name, rows) {
  const truncated = rows.length > MAX_ROWS
  return { name, rows: (truncated ? rows.slice(0, MAX_ROWS) : rows).map((r) => r.map(cellText)), truncated }
}

onMounted(async () => {
  try {
    doc.value = await documentApi.get(props.id)
    document.title = doc.value.name

    const ext = doc.value.fileName.split('.').pop().toLowerCase()
    if (doc.value.fileSize > MAX_BYTES) throw new Error('File quá lớn để xem trực tiếp (trên 15 MB). Vui lòng tải về.')
    if (!['csv', 'xlsx', 'xlsm'].includes(ext))
      throw new Error(`Định dạng .${ext} không xem trực tiếp được. Vui lòng tải về.`)

    const buffer = await documentApi.fileBuffer(props.id)

    if (ext === 'csv') {
      sheets.value = [pack('Dữ liệu', parseCsv(new TextDecoder('utf-8').decode(buffer)))]
    } else {
      const blob = new Blob([buffer])
      const names = await readSheetNames(blob)
      for (const name of names) {
        const rows = await readXlsxFile(blob, { sheet: name })
        sheets.value.push(pack(name, rows))
      }
    }
  } catch (e) {
    error.value = e?.response ? errorMessage(e) : e?.message || 'Không đọc được file.'
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <div class="viewer-page">
    <header class="viewer-head">
      <div>
        <h1>{{ doc?.name || 'Đang tải...' }}</h1>
        <div v-if="doc" class="muted small">{{ doc.code }} · {{ doc.fileName }} · {{ formatSize(doc.fileSize) }}</div>
      </div>
      <a v-if="doc" class="btn-secondary" style="padding: 8px 14px; border: 1px solid #d1d5db; border-radius: 8px; color: inherit"
         :href="documentApi.fileUrl(doc.id, true)">Tải về</a>
    </header>

    <div v-if="loading" class="muted">Đang đọc file...</div>
    <div v-else-if="error" class="alert alert-error">{{ error }}</div>

    <template v-else>
      <div v-if="sheets.length > 1" class="sheet-tabs">
        <button v-for="(s, i) in sheets" :key="s.name" :class="{ active: i === active }" @click="active = i">{{ s.name }}</button>
      </div>

      <div v-if="current" class="card" style="padding: 0">
        <div class="sheet-wrap">
          <table class="sheet">
            <thead>
              <tr>
                <th class="rownum">#</th>
                <th v-for="c in maxCols" :key="c">{{ c }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(row, r) in current.rows" :key="r">
                <td class="rownum">{{ r + 1 }}</td>
                <td v-for="c in maxCols" :key="c">{{ row[c - 1] }}</td>
              </tr>
              <tr v-if="!current.rows.length"><td :colspan="maxCols + 1" class="empty">Trang tính trống.</td></tr>
            </tbody>
          </table>
        </div>
        <div v-if="current.truncated" class="alert alert-info" style="margin: 10px">
          Chỉ hiển thị {{ MAX_ROWS }} dòng đầu. Hãy tải file về để xem đầy đủ.
        </div>
      </div>
    </template>
  </div>
</template>
