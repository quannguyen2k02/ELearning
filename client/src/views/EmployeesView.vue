<script setup>
import { alertDialog, confirmDialog, promptDialog } from '../composables/dialog'
import { ref, reactive, onMounted, watch } from 'vue'
import { employeeApi, departmentApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import { GENDER_KEYS, ROLE_KEYS, genderLabel, roleLabel, formatDate, initials } from '../utils/format'
import { t } from '../i18n'
import Modal from '../components/Modal.vue'
import Icon from '../components/Icon.vue'
import EmptyState from '../components/EmptyState.vue'

const auth = useAuthStore()
const departments = ref([])
const result = ref({ items: [], total: 0, page: 1, pageSize: 15 })
const error = ref('')
const filter = reactive({ keyword: '', departmentId: '', role: '', page: 1 })

async function load() {
  error.value = ''
  try {
    result.value = await employeeApi.list({
      keyword: filter.keyword || undefined,
      departmentId: filter.departmentId || undefined,
      role: filter.role || undefined,
      page: filter.page,
      pageSize: 15
    })
  } catch (e) { error.value = errorMessage(e) }
}

let timer
watch(() => filter.keyword, () => { clearTimeout(timer); timer = setTimeout(() => { filter.page = 1; load() }, 300) })
watch(() => [filter.departmentId, filter.role], () => { filter.page = 1; load() })
onMounted(async () => {
  if (auth.canViewDepartments) departments.value = await departmentApi.list() // chỉ Admin
  load()
})

const totalPages = () => Math.max(1, Math.ceil(result.value.total / result.value.pageSize))
function go(p) { filter.page = p; load() }

// ---------- Form ----------
const showForm = ref(false)
const editingId = ref(null)
const formError = ref('')
const emptyForm = () => ({
  employeeCode: '', fullName: '', dateOfBirth: '', gender: 'Unspecified', phone: '', email: '',
  address: '', joinDate: '', role: 'IDL', departmentId: '', password: ''
})
const form = reactive(emptyForm())

function openForm(e) {
  editingId.value = e?.id ?? null
  Object.assign(form, emptyForm(), e ? {
    employeeCode: e.employeeCode, fullName: e.fullName, dateOfBirth: e.dateOfBirth ?? '',
    gender: e.gender, phone: e.phone ?? '', email: e.email ?? '', address: e.address ?? '',
    joinDate: e.joinDate ?? '', role: e.role, departmentId: e.departmentId
  } : {})
  formError.value = ''
  showForm.value = true
}

async function save() {
  formError.value = ''
  const body = {
    ...form,
    dateOfBirth: form.dateOfBirth || null,
    joinDate: form.joinDate || null,
    phone: form.phone || null,
    email: form.email || null,
    address: form.address || null,
    password: editingId.value ? null : form.password
  }
  try {
    if (editingId.value) await employeeApi.update(editingId.value, body)
    else await employeeApi.create(body)
    showForm.value = false
    await load()
  } catch (e) { formError.value = errorMessage(e) }
}

async function toggleActive(e) {
  if (!(await confirmDialog({ message: t(e.isActive ? 'emp.confirmDeactivate' : 'emp.confirmActivate', { code: e.employeeCode }), danger: e.isActive }))) return
  try { await employeeApi.setActive(e.id, !e.isActive); await load() } catch (err) { error.value = errorMessage(err) }
}

async function resetPassword(e) {
  const pwd = await promptDialog({ title: t('emp.resetTitle'), message: t('emp.promptPassword', { code: e.employeeCode }), label: t('pwd.new'), type: 'password', minLength: 6, confirmText: t('common.save') })
  if (!pwd) return
  try { await employeeApi.resetPassword(e.id, pwd); await alertDialog({ message: t('emp.passwordReset') }) } catch (err) { error.value = errorMessage(err) }
}
</script>

<template>
  <div class="page-head">
    <div>
      <h1>{{ t('emp.title') }}</h1>
      <div class="page-sub">{{ auth.isAdmin ? t('emp.subAll') : t('emp.subDept', { name: auth.user.departmentName }) }}</div>
    </div>
    <button v-if="auth.isAdmin" class="btn" @click="openForm()"><Icon name="plus" :size="16" /> {{ t('emp.addBtn') }}</button>
  </div>

  <div class="card">
    <div class="toolbar">
      <div class="search">
        <Icon name="search" :size="16" />
        <input v-model="filter.keyword" :placeholder="t('emp.searchPh')" :aria-label="t('emp.searchAria')" />
      </div>
      <select v-if="auth.isAdmin" v-model="filter.departmentId">
        <option value="">{{ t('common.allDepartments') }}</option>
        <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.name }}</option>
      </select>
      <select v-model="filter.role">
        <option value="">{{ t('emp.allRoles') }}</option>
        <option v-for="key in ROLE_KEYS" :key="key" :value="key">{{ roleLabel(key) }}</option>
      </select>
    </div>

    <div v-if="error" class="alert alert-error">{{ error }}</div>

    <div class="table-wrap">
      <table v-if="result.items.length">
        <thead>
          <tr><th>{{ t('emp.colCode') }}</th><th>{{ t('emp.colName') }}</th><th>{{ t('common.department') }}</th><th>{{ t('emp.colRole') }}</th><th>{{ t('emp.colContact') }}</th><th>{{ t('emp.colDob') }}</th><th>{{ t('emp.colStatus') }}</th><th v-if="auth.isAdmin"></th></tr>
        </thead>
        <tbody>
          <tr v-for="e in result.items" :key="e.id">
            <td><span class="code-tag">{{ e.employeeCode }}</span></td>
            <td>
              <div class="person">
                <span class="avatar">{{ initials(e.fullName) }}</span>
                <div>
                  <strong>{{ e.fullName }}</strong>
                  <div class="muted small">{{ genderLabel(e.gender) }}<template v-if="e.address">, {{ e.address }}</template></div>
                </div>
              </div>
            </td>
            <td>{{ e.departmentName }}</td>
            <td><span class="badge badge-blue">{{ roleLabel(e.role) }}</span></td>
            <td>
              <div>{{ e.phone }}</div>
              <div class="muted small">{{ e.email }}</div>
            </td>
            <td>{{ formatDate(e.dateOfBirth) }}</td>
            <td><span class="badge" :class="e.isActive ? 'badge-green' : 'badge-gray'">{{ e.isActive ? t('emp.active') : t('emp.inactive') }}</span></td>
            <td v-if="auth.isAdmin">
              <div class="actions">
                <button class="btn-secondary btn-sm" @click="openForm(e)">{{ t('common.edit') }}</button>
                <button class="btn-secondary btn-sm" @click="resetPassword(e)">{{ t('emp.resetPw') }}</button>
                <button class="btn-sm" :class="e.isActive ? 'btn-danger' : 'btn-success'" @click="toggleActive(e)">
                  {{ e.isActive ? t('emp.deactivate') : t('emp.activate') }}
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <EmptyState v-else icon="users" :title="t('emp.emptyTitle')" :text="t('common.emptyFilterHint')" />
    </div>

    <div v-if="result.total > result.pageSize" class="pager">
      <span class="muted">{{ t('emp.count', { n: result.total }) }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page <= 1" :aria-label="t('common.prevPage')" @click="go(filter.page - 1)"><Icon name="left" :size="15" /></button>
      <span>{{ filter.page }} / {{ totalPages() }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page >= totalPages()" :aria-label="t('common.nextPage')" @click="go(filter.page + 1)"><Icon name="right" :size="15" /></button>
    </div>
  </div>

  <Modal v-if="showForm" :title="editingId ? t('emp.editTitle') : t('emp.addTitle')" @close="showForm = false">
    <form @submit.prevent="save">
      <div v-if="formError" class="alert alert-error">{{ formError }}</div>
      <div class="grid-2">
        <div class="field"><label>{{ t('emp.fieldCode') }}</label><input v-model="form.employeeCode" required maxlength="30" /></div>
        <div class="field"><label>{{ t('emp.fieldName') }}</label><input v-model="form.fullName" required maxlength="200" /></div>
        <div class="field">
          <label>{{ t('common.department') }}</label>
          <select v-model="form.departmentId" required>
            <option value="" disabled>{{ t('common.choose') }}</option>
            <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.name }}</option>
          </select>
        </div>
        <div class="field">
          <label>{{ t('emp.fieldRole') }}</label>
          <select v-model="form.role" required>
            <option v-for="key in ROLE_KEYS" :key="key" :value="key">{{ roleLabel(key) }}</option>
          </select>
        </div>
        <div class="field"><label>{{ t('emp.fieldDob') }}</label><input v-model="form.dateOfBirth" type="date" /></div>
        <div class="field">
          <label>{{ t('emp.fieldGender') }}</label>
          <select v-model="form.gender">
            <option v-for="key in GENDER_KEYS" :key="key" :value="key">{{ key === 'Unspecified' ? t('gender.UnspecifiedOption') : genderLabel(key) }}</option>
          </select>
        </div>
        <div class="field"><label>{{ t('emp.fieldPhone') }}</label><input v-model="form.phone" maxlength="30" /></div>
        <div class="field"><label>{{ t('emp.fieldEmail') }}</label><input v-model="form.email" type="email" maxlength="200" /></div>
        <div class="field"><label>{{ t('emp.fieldJoin') }}</label><input v-model="form.joinDate" type="date" /></div>
        <div v-if="!editingId" class="field"><label>{{ t('emp.fieldPassword') }}</label><input v-model="form.password" type="password" required minlength="6" /></div>
      </div>
      <div class="field"><label>{{ t('emp.fieldAddress') }}</label><input v-model="form.address" maxlength="500" /></div>
      <div class="modal-foot">
        <button type="button" class="btn-secondary" @click="showForm = false">{{ t('common.cancel') }}</button>
        <button class="btn">{{ t('common.save') }}</button>
      </div>
    </form>
  </Modal>
</template>
