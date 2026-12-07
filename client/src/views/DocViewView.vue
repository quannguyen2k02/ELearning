<script setup>
import { ref, computed, onMounted } from 'vue'
import readXlsxFile, { readSheetNames } from 'read-excel-file'
import { documentApi } from '../api'
import { errorMessage } from '../api/http'
import { parseCsv } from '../utils/csv'
import { formatSize } from '../utils/format'
<<<<<<< HEAD
import Icon from '../components/Icon.vue'
=======
import { t, localeTag } from '../i18n'
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94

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
  if (v instanceof Date) return v.toLocaleDateString(localeTag())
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
    if (doc.value.fileSize > MAX_BYTES) throw new Error(t('view.tooLarge'))
    if (!['csv', 'xlsx', 'xlsm'].includes(ext))
      throw new Error(t('view.unsupported', { ext }))

    const buffer = await documentApi.fileBuffer(props.id)

    if (ext === 'csv') {
      sheets.value = [pack(t('view.sheetDefault'), parseCsv(new TextDecoder('utf-8').decode(buffer)))]
    } else {
      const blob = new Blob([buffer])
      const names = await readSheetNames(blob)
      for (const name of names) {
        const rows = await readXlsxFile(blob, { sheet: name })
        sheets.value.push(pack(name, rows))
      }
    }
  } catch (e) {
    error.value = e?.response ? errorMessage(e) : e?.message || t('view.readFail')
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <div class="viewer-page">
    <header class="viewer-head">
      <div>
        <h1>{{ doc?.name || t('view.loadingTitle') }}</h1>
        <div v-if="doc" class="muted small">{{ doc.code }} · {{ doc.fileName }} · {{ formatSize(doc.fileSize) }}</div>
      </div>
<<<<<<< HEAD
      <a v-if="doc" class="btn-secondary" :href="documentApi.fileUrl(doc.id, true)"><Icon name="download" :size="16" /> Tải về</a>
=======
      <a v-if="doc" class="btn-secondary" style="padding: 8px 14px; border: 1px solid #d1d5db; border-radius: 8px; color: inherit"
         :href="documentApi.fileUrl(doc.id, true)">{{ t('common.download') }}</a>
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94
    </header>

    <div v-if="loading" class="muted">{{ t('view.reading') }}</div>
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
              <tr v-if="!current.rows.length"><td :colspan="maxCols + 1" class="empty">{{ t('view.emptySheet') }}</td></tr>
            </tbody>
          </table>
        </div>
        <div v-if="current.truncated" class="alert alert-info" style="margin: 10px">
          {{ t('view.truncated', { n: MAX_ROWS }) }}
        </div>
      </div>
    </template>
  </div>
</template>
