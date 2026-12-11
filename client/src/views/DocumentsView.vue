<script setup>
import { ref, reactive, onMounted, watch } from 'vue'
import { useRouter } from 'vue-router'
import { documentApi, departmentApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import { CATEGORY_KEYS, KIND_KEYS, categoryLabel, kindLabel, fileExt, formatDateTime, formatSize } from '../utils/format'
import { t } from '../i18n'
import Modal from '../components/Modal.vue'
import Icon from '../components/Icon.vue'
import EmptyState from '../components/EmptyState.vue'

const auth = useAuthStore()
const router = useRouter()

const departments = ref([])
const result = ref({ items: [], total: 0, page: 1, pageSize: 15 })
const loading = ref(false)
const error = ref('')

const filter = reactive({ category: 'Overview', keyword: '', departmentId: '', kind: '', page: 1 })

async function load() {
  loading.value = true
  error.value = ''
  try {
    result.value = await documentApi.search({
      category: filter.category,
      keyword: filter.keyword || undefined,
      departmentId: filter.departmentId || undefined,
      kind: filter.kind || undefined,
      page: filter.page,
      pageSize: 15
    })
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    loading.value = false
  }
}

let timer
watch(() => filter.keyword, () => {
  clearTimeout(timer)
  timer = setTimeout(() => { filter.page = 1; load() }, 300)
})
watch(() => [filter.category, filter.departmentId, filter.kind], () => { filter.page = 1; load() })

onMounted(async () => {
  // Chỉ Admin được xem danh sách bộ phận; vai trò khác bị giới hạn ở bộ phận của mình.
  if (auth.canViewDepartments) departments.value = await departmentApi.list()
  load()
})

const totalPages = () => Math.max(1, Math.ceil(result.value.total / result.value.pageSize))
function go(p) { filter.page = p; load() }

// ---------- Xem / tải ----------
// - PDF, video, âm thanh, ảnh, txt: trình duyệt tự hiển thị -> mở file ở tab mới.
// - csv, xlsx, xlsm: mở trang xem bảng của hệ thống (/view/:id) ở tab mới.
// - xls cũ, Word, PowerPoint: trình duyệt không hiển thị được -> chỉ tải về.
const isSheet = (doc) => doc.kind === 'Excel' && /\.(csv|xlsx|xlsm)$/i.test(doc.fileName)
const canPreview = (doc) => ['Pdf', 'Video', 'Audio', 'Image', 'Text'].includes(doc.kind) || isSheet(doc)
const viewUrl = (doc) =>
  isSheet(doc) ? router.resolve({ name: 'doc-view', params: { id: doc.id } }).href : documentApi.fileUrl(doc.id)

// ---------- Upload ----------
const showUpload = ref(false)
const form = reactive({ title: '', description: '', category: 'Overview', departmentId: '', file: null })
const uploading = ref(false)
const progress = ref(0)
const uploadError = ref('')

function openUpload() {
  Object.assign(form, {
    title: '',
    description: '',
    category: filter.category,
    departmentId: auth.isAdmin ? filter.departmentId || '' : auth.user.departmentId,
    file: null
  })
  uploadError.value = ''
  progress.value = 0
  showUpload.value = true
}

function onFile(e) {
  const f = e.target.files[0]
  form.file = f || null
  if (f && !form.title) form.title = f.name.replace(/\.[^.]+$/, '')
}

async function upload() {
  uploadError.value = ''
  if (!form.file) { uploadError.value = t('doc.pickFile'); return }
  const fd = new FormData()
  fd.append('Title', form.title)
  fd.append('Description', form.description || '')
  fd.append('DepartmentId', form.departmentId)
  fd.append('Category', form.category)
  fd.append('File', form.file)
  uploading.value = true
  try {
    await documentApi.upload(fd, (p) => (progress.value = p))
    showUpload.value = false
    filter.page = 1
    await load()
  } catch (e) {
    uploadError.value = errorMessage(e)
  } finally {
    uploading.value = false
  }
}

// ---------- Xóa ----------
const deleting = ref(null)
const deleteBusy = ref(false)
const deleteError = ref('')

function askRemove(doc) {
  deleting.value = doc
  deleteError.value = ''
}

function closeRemove() {
  if (!deleteBusy.value) deleting.value = null
}

async function remove() {
  deleteBusy.value = true
  deleteError.value = ''
  try {
    await documentApi.remove(deleting.value.id)
    deleting.value = null
    // Xóa phần tử cuối của trang hiện tại thì lùi về trang trước
    if (result.value.items.length === 1 && filter.page > 1) filter.page--
    await load()
  } catch (e) {
    deleteError.value = errorMessage(e)
  } finally {
    deleteBusy.value = false
  }
}
</script>

<template>
  <div class="page-head">
    <div>
      <h1>{{ t('doc.title') }}</h1>
      <div class="page-sub">
        {{ auth.isAdmin ? t('doc.subAll') : t('doc.subDept', { name: auth.user.departmentName }) }}
      </div>
    </div>
    <button v-if="auth.canUploadDocuments" class="btn" @click="openUpload"><Icon name="upload" :size="16" /> {{ t('doc.addBtn') }}</button>
  </div>

  <div class="tabs" role="tablist">
    <button
      v-for="key in CATEGORY_KEYS" :key="key" role="tab" :aria-selected="filter.category === key"
      :class="{ active: filter.category === key }" @click="filter.category = key"
    >
      {{ categoryLabel(key) }}
    </button>
  </div>

  <div class="card">
    <div class="toolbar">
      <div class="search">
        <Icon name="search" :size="16" />
        <input
          v-model="filter.keyword"
          :placeholder="t('doc.searchPh2', { category: categoryLabel(filter.category).toLowerCase() })"
          :aria-label="t('doc.searchAria')"
        />
      </div>
      <select v-if="auth.isAdmin" v-model="filter.departmentId" :aria-label="t('doc.filterDeptAria')">
        <option value="">{{ t('common.allDepartments') }}</option>
        <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.name }}</option>
      </select>
      <select v-model="filter.kind" :aria-label="t('doc.filterKindAria')">
        <option value="">{{ t('doc.allKinds') }}</option>
        <option v-for="key in KIND_KEYS" :key="key" :value="key">{{ kindLabel(key) }}</option>
      </select>
    </div>

    <div v-if="error" class="alert alert-error" role="alert">{{ error }}</div>

    <div class="table-wrap">
      <table v-if="result.items.length">
        <thead>
          <tr>
            <th>{{ t('doc.colCode') }}</th><th>{{ t('doc.colName') }}</th><th v-if="auth.isAdmin">{{ t('common.department') }}</th><th>{{ t('doc.colSize') }}</th><th>{{ t('doc.colUploadedBy') }}</th><th></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="d in result.items" :key="d.id">
            <td><span class="code-tag">{{ d.code }}</span></td>
            <td>
              <div class="doc-cell">
                <span class="ftile" :class="'ft-' + d.kind.toLowerCase()" :title="kindLabel(d.kind)">{{ fileExt(d.fileName) }}</span>
                <div style="min-width: 0">
                  <a v-if="canPreview(d)" class="doc-name" :href="viewUrl(d)" target="_blank" rel="noopener">{{ d.name }}</a>
                  <span v-else class="doc-name">{{ d.name }}</span>
                  <div v-if="d.description" class="muted small">{{ d.description }}</div>
                  <div class="muted small">{{ d.fileName }}</div>
                </div>
              </div>
            </td>
            <td v-if="auth.isAdmin">{{ d.departmentName }}</td>
            <td class="mono">{{ formatSize(d.fileSize) }}</td>
            <td>
              <div>{{ d.uploadedByName }}</div>
              <div class="muted small">{{ formatDateTime(d.uploadedAt) }}</div>
            </td>
            <td>
              <div class="actions">
                <a v-if="canPreview(d)" class="btn btn-sm" :href="viewUrl(d)" target="_blank" rel="noopener" :title="t('common.view')" :aria-label="t('common.view')"><Icon name="eye" :size="15" /></a>
                <a class="btn-secondary btn-sm" :href="documentApi.fileUrl(d.id, true)" :title="t('common.download')" :aria-label="t('common.download')"><Icon name="download" :size="15" /></a>
                <button v-if="auth.canManageDocuments" class="btn-danger btn-sm" :title="t('doc.deleteTip')" :aria-label="t('doc.deleteTip')" @click="askRemove(d)">
                  <Icon name="trash" :size="15" />
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>

      <EmptyState
        v-else-if="!loading"
        icon="file"
        :title="filter.keyword ? t('doc.emptyNoMatch') : t('doc.emptyNone', { category: categoryLabel(filter.category).toLowerCase() })"
        :text="filter.keyword ? t('common.emptyFilterHint') : auth.canUploadDocuments ? t('doc.emptyAddHint') : ''"
      />
    </div>

    <div v-if="result.total > result.pageSize" class="pager">
      <span class="muted">{{ t('doc.count', { n: result.total }) }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page <= 1" :aria-label="t('common.prevPage')" @click="go(filter.page - 1)"><Icon name="left" :size="15" /></button>
      <span>{{ filter.page }} / {{ totalPages() }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page >= totalPages()" :aria-label="t('common.nextPage')" @click="go(filter.page + 1)"><Icon name="right" :size="15" /></button>
    </div>
  </div>

  <!-- Xóa -->
  <Modal v-if="deleting" :title="t('doc.deleteTip')" @close="closeRemove">
    <form @submit.prevent="remove">
      <div v-if="deleteError" class="alert alert-error" role="alert">{{ deleteError }}</div>
      <p>{{ t('doc.confirmDelete', { code: deleting.code, name: deleting.name }) }}</p>
      <div class="modal-foot">
        <button type="button" class="btn-secondary" :disabled="deleteBusy" @click="closeRemove">{{ t('common.cancel') }}</button>
        <button class="btn-danger" :disabled="deleteBusy">{{ t('common.delete') }}</button>
      </div>
    </form>
  </Modal>

  <!-- Upload -->
  <Modal v-if="showUpload" :title="t('doc.addTitle')" @close="!uploading && (showUpload = false)">
    <form @submit.prevent="upload">
      <div v-if="uploadError" class="alert alert-error">{{ uploadError }}</div>
      <div class="field">
        <label>{{ t('doc.fileLabel') }}</label>
        <input type="file" required @change="onFile" />
      </div>
      <div class="field">
        <label>{{ t('doc.categoryLabel') }}</label>
        <select v-model="form.category" required>
          <option v-for="key in CATEGORY_KEYS" :key="key" :value="key">{{ categoryLabel(key) }}</option>
        </select>
      </div>
      <div class="field">
        <label>{{ t('doc.nameLabel') }}</label>
        <input v-model="form.title" required maxlength="300" />
        <div class="muted small">{{ t('doc.nameHint') }}</div>
      </div>
      <div v-if="!auth.isAdmin" class="field">
        <label>{{ t('common.department') }}</label>
        <input :value="auth.user.departmentName" disabled />
      </div>
      <div v-else class="field">
        <label>{{ t('common.department') }}</label>
        <select v-model="form.departmentId" required>
          <option value="" disabled>{{ t('doc.chooseDept') }}</option>
          <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.name }}</option>
        </select>
      </div>
      <div class="field">
        <label>{{ t('common.description') }}</label>
        <textarea v-model="form.description" maxlength="2000" />
      </div>
      <div v-if="uploading" class="progress"><div :style="{ width: progress + '%' }" /></div>
      <div class="modal-foot">
        <button type="button" class="btn-secondary" :disabled="uploading" @click="showUpload = false">{{ t('common.cancel') }}</button>
        <button class="btn" :disabled="uploading">{{ uploading ? t('doc.uploadingPct', { p: progress }) : t('doc.addBtn') }}</button>
      </div>
    </form>
  </Modal>
</template>
