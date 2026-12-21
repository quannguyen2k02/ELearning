<script setup>
import { confirmDialog, promptDialog } from '../composables/dialog'
import { ref, reactive, computed, onMounted, watch } from 'vue'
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
const folders = ref([])
const breadcrumb = ref([])
const currentFolder = ref(null)
const currentFolderId = ref(null)
const loading = ref(false)
const error = ref('')

const filter = reactive({ category: 'Overview', keyword: '', departmentId: '', kind: '', page: 1 })
const searching = computed(() => !!filter.keyword.trim())

async function load() {
  loading.value = true
  error.value = ''
  try {
    const data = await documentApi.browse({
      category: filter.category,
      folderId: currentFolderId.value || undefined,
      departmentId: filter.departmentId || undefined,
      keyword: filter.keyword || undefined,
      kind: filter.kind || undefined,
      page: filter.page,
      pageSize: 15
    })
    result.value = data.documents
    folders.value = data.folders
    breadcrumb.value = data.breadcrumb
    currentFolder.value = data.currentFolder
  } catch (e) {
    error.value = errorMessage(e)
    // Thư mục không còn tồn tại (bị xóa, đổi bộ phận...): quay về gốc.
    if (currentFolderId.value) {
      currentFolderId.value = null
      currentFolder.value = null
      await load()
    }
  } finally {
    loading.value = false
  }
}

let timer
watch(() => filter.keyword, () => {
  clearTimeout(timer)
  timer = setTimeout(() => { filter.page = 1; load() }, 300)
})
// Đổi tab / bộ phận thì quay về thư mục gốc của phạm vi mới.
watch(() => filter.category, () => { currentFolderId.value = null; filter.page = 1; load() })
watch(() => filter.departmentId, () => { currentFolderId.value = null; filter.page = 1; load() })
watch(() => filter.kind, () => { filter.page = 1; load() })

onMounted(async () => {
  // Chỉ Admin được xem danh sách bộ phận; vai trò khác bị giới hạn ở bộ phận của mình.
  if (auth.canViewDepartments) departments.value = await departmentApi.list()
  load()
})

const totalPages = () => Math.max(1, Math.ceil(result.value.total / result.value.pageSize))
function go(p) { filter.page = p; load() }

// ---------- Điều hướng thư mục ----------
function openFolder(f) { currentFolderId.value = f.id; filter.page = 1; load() }
function goToFolder(f) { currentFolderId.value = f ? f.id : null; filter.page = 1; load() }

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
    category: currentFolder.value?.category ?? filter.category,
    departmentId: currentFolder.value?.departmentId ?? (auth.isAdmin ? filter.departmentId || '' : auth.user.departmentId),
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
  if (currentFolderId.value) fd.append('FolderId', currentFolderId.value)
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

async function remove(doc) {
  if (!(await confirmDialog({ message: t('doc.confirmDelete', { code: doc.code, name: doc.name }), confirmText: t('common.delete'), danger: true }))) return
  try {
    await documentApi.remove(doc.id)
    await load()
  } catch (e) {
    error.value = errorMessage(e)
  }
}

// ---------- Tạo / đổi tên / xóa thư mục ----------
const showFolder = ref(false)
const folderForm = reactive({ name: '', description: '', departmentId: '' })
const folderError = ref('')
const folderSaving = ref(false)

function openFolderForm() {
  Object.assign(folderForm, {
    name: '',
    description: '',
    departmentId: currentFolder.value?.departmentId ?? (auth.isAdmin ? filter.departmentId || '' : auth.user.departmentId)
  })
  folderError.value = ''
  showFolder.value = true
}

async function createFolder() {
  folderError.value = ''
  folderSaving.value = true
  try {
    await documentApi.createFolder({
      name: folderForm.name,
      description: folderForm.description || null,
      parentId: currentFolderId.value || null,
      category: currentFolder.value?.category ?? filter.category,
      departmentId: folderForm.departmentId
    })
    showFolder.value = false
    await load()
  } catch (e) {
    folderError.value = errorMessage(e)
  } finally {
    folderSaving.value = false
  }
}

async function renameFolder(f) {
  const name = await promptDialog({ title: t('folder.renameTitle'), message: t('folder.renamePrompt', { name: f.name }), label: t('folder.name'), defaultValue: f.name, maxLength: 200, confirmText: t('common.save') })
  if (!name || name === f.name) return
  try {
    await documentApi.updateFolder(f.id, { name, description: f.description })
    await load()
  } catch (e) {
    error.value = errorMessage(e)
  }
}

async function removeFolder(f) {
  if (!(await confirmDialog({ message: t('folder.confirmDelete', { name: f.name }), confirmText: t('common.delete'), danger: true }))) return
  try {
    await documentApi.removeFolder(f.id)
    await load()
  } catch (e) {
    error.value = errorMessage(e)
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
    <div class="actions">
      <button v-if="auth.canManageDocuments" class="btn-secondary" @click="openFolderForm">
        <Icon name="folder" :size="16" /> {{ t('folder.new') }}
      </button>
      <button v-if="auth.canManageDocuments" class="btn" @click="openUpload">
        <Icon name="upload" :size="16" /> {{ t('doc.addBtn') }}
      </button>
    </div>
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
    <!-- Đường dẫn thư mục -->
    <nav v-if="!searching && breadcrumb.length" class="crumbs" :aria-label="t('folder.path')">
      <button class="crumb" @click="goToFolder(null)"><Icon name="home" :size="14" /> {{ t('folder.root') }}</button>
      <template v-for="(c, i) in breadcrumb" :key="c.id">
        <span class="crumb-sep">/</span>
        <button class="crumb" :class="{ current: i === breadcrumb.length - 1 }" :disabled="i === breadcrumb.length - 1" @click="goToFolder(c)">
          {{ c.name }}
        </button>
      </template>
    </nav>

    <!-- Thống kê nhanh nội dung thư mục hiện tại -->
    <div v-if="folders.length || result.total" class="list-meta">
      <span class="chip"><Icon name="folder" :size="14" /> {{ t('folder.items', { folders: folders.length, docs: result.total }) }}</span>
      <span v-if="searching" class="chip">{{ t('doc.searchingIn', { keyword: filter.keyword }) }}</span>
    </div>

    <div class="toolbar">
      <div class="search">
        <Icon name="search" :size="16" />
        <input
          v-model="filter.keyword"
          :placeholder="t('doc.searchPh2', { category: categoryLabel(filter.category).toLowerCase() })"
          :aria-label="t('doc.searchAria')"
        />
      </div>
      <select v-if="auth.isAdmin && !currentFolderId" v-model="filter.departmentId" :aria-label="t('doc.filterDeptAria')">
        <option value="">{{ t('common.allDepartments') }}</option>
        <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.name }}</option>
      </select>
      <select v-model="filter.kind" :aria-label="t('doc.filterKindAria')">
        <option value="">{{ t('doc.allKinds') }}</option>
        <option v-for="key in KIND_KEYS" :key="key" :value="key">{{ kindLabel(key) }}</option>
      </select>
    </div>

    <div v-if="error" class="alert alert-error" role="alert">{{ error }}</div>

    <!-- Thư mục con (kiểu folder của Windows) -->
    <div v-if="folders.length" class="folder-grid">
      <div v-for="f in folders" :key="f.id" class="folder-tile">
        <button class="folder-open" :title="t('folder.open')" @click="openFolder(f)">
          <span class="folder-icon"><Icon name="folder" :size="20" /></span>
          <span class="folder-info">
            <span class="folder-name">{{ f.name }}</span>
            <span class="muted small">{{ t('folder.items', { folders: f.folderCount, docs: f.documentCount }) }}</span>
          </span>
        </button>
        <span v-if="auth.canManageDocuments" class="folder-actions">
          <button class="link-btn" :title="t('folder.rename')" :aria-label="t('folder.rename')" @click="renameFolder(f)"><Icon name="edit" :size="14" /></button>
          <button class="link-btn" :title="t('common.delete')" :aria-label="t('common.delete')" @click="removeFolder(f)"><Icon name="trash" :size="14" /></button>
        </span>
      </div>
    </div>

    <div class="table-wrap">
      <table v-if="result.items.length">
        <thead>
          <tr>
            <th>{{ t('doc.colCode') }}</th><th>{{ t('doc.colName') }}</th><th v-if="auth.isAdmin && !currentFolderId">{{ t('common.department') }}</th><th>{{ t('doc.colSize') }}</th><th>{{ t('doc.colUploadedBy') }}</th><th></th>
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
            <td v-if="auth.isAdmin && !currentFolderId">{{ d.departmentName }}</td>
            <td class="mono">{{ formatSize(d.fileSize) }}</td>
            <td>
              <div>{{ d.uploadedByName }}</div>
              <div class="muted small">{{ formatDateTime(d.uploadedAt) }}</div>
            </td>
            <td>
              <div class="actions">
                <a v-if="canPreview(d)" class="btn btn-sm" :href="viewUrl(d)" target="_blank" rel="noopener"><Icon name="eye" :size="15" /> {{ t('common.view') }}</a>
                <a class="btn-secondary btn-sm" :href="documentApi.fileUrl(d.id, true)"><Icon name="download" :size="15" /> {{ t('common.download') }}</a>
                <button v-if="auth.canManageDocuments" class="btn-danger btn-sm" :title="t('doc.deleteTip')" :aria-label="t('doc.deleteTip')" @click="remove(d)">
                  <Icon name="trash" :size="15" />
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>

      <EmptyState
        v-else-if="!loading && !folders.length"
        :icon="currentFolder ? 'folder' : 'file'"
        :title="searching
          ? t('doc.emptyNoMatch')
          : currentFolder
            ? t('folder.emptyTitle')
            : t('doc.emptyNone', { category: categoryLabel(filter.category).toLowerCase() })"
        :text="searching
          ? t('common.emptyFilterHint')
          : currentFolder
            ? t('folder.emptyText')
            : auth.canManageDocuments ? t('doc.emptyAddHint') : ''"
      />
    </div>

    <div v-if="result.total > result.pageSize" class="pager">
      <span class="muted">{{ t('doc.count', { n: result.total }) }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page <= 1" :aria-label="t('common.prevPage')" @click="go(filter.page - 1)"><Icon name="left" :size="15" /></button>
      <span>{{ filter.page }} / {{ totalPages() }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page >= totalPages()" :aria-label="t('common.nextPage')" @click="go(filter.page + 1)"><Icon name="right" :size="15" /></button>
    </div>
  </div>

  <!-- Upload -->
  <Modal v-if="showUpload" :title="t('doc.addTitle')" @close="!uploading && (showUpload = false)">
    <form @submit.prevent="upload">
      <div v-if="uploadError" class="alert alert-error">{{ uploadError }}</div>
      <div v-if="currentFolder" class="folder-target">
        <Icon name="folder" :size="15" /> {{ t('folder.inside', { name: currentFolder.name }) }}
      </div>
      <div class="field">
        <label>{{ t('doc.fileLabel') }}</label>
        <input type="file" required @change="onFile" />
      </div>
      <div class="field">
        <label>{{ t('doc.categoryLabel') }}</label>
        <select v-model="form.category" :disabled="!!currentFolder" required>
          <option v-for="key in CATEGORY_KEYS" :key="key" :value="key">{{ categoryLabel(key) }}</option>
        </select>
      </div>
      <div class="field">
        <label>{{ t('doc.nameLabel') }}</label>
        <input v-model="form.title" required maxlength="300" />
        <div class="muted small">{{ t('doc.nameHint') }}</div>
      </div>
      <div v-if="currentFolder" class="field">
        <label>{{ t('common.department') }}</label>
        <input :value="currentFolder.departmentName" disabled />
      </div>
      <div v-else-if="!auth.isAdmin" class="field">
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

  <!-- Tạo thư mục -->
  <Modal v-if="showFolder" :title="t('folder.createTitle')" @close="!folderSaving && (showFolder = false)">
    <form @submit.prevent="createFolder">
      <div v-if="folderError" class="alert alert-error">{{ folderError }}</div>
      <div v-if="currentFolder" class="folder-target">
        <Icon name="folder" :size="15" /> {{ t('folder.inside', { name: currentFolder.name }) }}
      </div>
      <div class="field">
        <label>{{ t('folder.name') }}</label>
        <input v-model="folderForm.name" required maxlength="200" :placeholder="t('folder.namePh')" />
      </div>
      <div v-if="!currentFolder && auth.isAdmin" class="field">
        <label>{{ t('common.department') }}</label>
        <select v-model="folderForm.departmentId" required>
          <option value="" disabled>{{ t('doc.chooseDept') }}</option>
          <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.name }}</option>
        </select>
      </div>
      <div class="field">
        <label>{{ t('folder.description') }}</label>
        <textarea v-model="folderForm.description" maxlength="500" />
      </div>
      <div class="modal-foot">
        <button type="button" class="btn-secondary" :disabled="folderSaving" @click="showFolder = false">{{ t('common.cancel') }}</button>
        <button class="btn" :disabled="folderSaving">{{ t('folder.create') }}</button>
      </div>
    </form>
  </Modal>
</template>
