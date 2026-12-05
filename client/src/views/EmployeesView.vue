<script setup>
import { ref, reactive, onMounted, watch } from 'vue'
import { employeeApi, departmentApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import { GENDER_LABELS, ROLE_LABELS, formatDate, initials } from '../utils/format'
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
  const action = e.isActive ? 'vô hiệu hóa' : 'kích hoạt lại'
  if (!confirm(`Bạn muốn ${action} tài khoản ${e.employeeCode}?`)) return
  try { await employeeApi.setActive(e.id, !e.isActive); await load() } catch (err) { error.value = errorMessage(err) }
}

async function resetPassword(e) {
  const pwd = prompt(`Nhập mật khẩu mới cho ${e.employeeCode} (tối thiểu 6 ký tự):`)
  if (!pwd) return
  try { await employeeApi.resetPassword(e.id, pwd); alert('Đã đặt lại mật khẩu.') } catch (err) { error.value = errorMessage(err) }
}
</script>

<template>
  <div class="page-head">
    <div>
      <h1>Hồ sơ nhân viên</h1>
      <div class="page-sub">{{ auth.isAdmin ? 'Nhân viên của tất cả bộ phận' : `Nhân viên bộ phận ${auth.user.departmentName}` }}</div>
    </div>
    <button v-if="auth.isAdmin" class="btn" @click="openForm()"><Icon name="plus" :size="16" /> Thêm nhân viên</button>
  </div>

  <div class="card">
    <div class="toolbar">
      <div class="search">
        <Icon name="search" :size="16" />
        <input v-model="filter.keyword" placeholder="Tìm theo tên hoặc mã nhân viên" aria-label="Tìm nhân viên" />
      </div>
      <select v-if="auth.isAdmin" v-model="filter.departmentId">
        <option value="">Tất cả bộ phận</option>
        <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.name }}</option>
      </select>
      <select v-model="filter.role">
        <option value="">Tất cả chức vụ</option>
        <option v-for="(label, key) in ROLE_LABELS" :key="key" :value="key">{{ label }}</option>
      </select>
    </div>

    <div v-if="error" class="alert alert-error">{{ error }}</div>

    <div class="table-wrap">
      <table v-if="result.items.length">
        <thead>
          <tr><th>Mã NV</th><th>Họ tên</th><th>Bộ phận</th><th>Chức vụ</th><th>Liên hệ</th><th>Ngày sinh</th><th>Trạng thái</th><th v-if="auth.isAdmin"></th></tr>
        </thead>
        <tbody>
          <tr v-for="e in result.items" :key="e.id">
            <td><span class="code-tag">{{ e.employeeCode }}</span></td>
            <td>
              <div class="person">
                <span class="avatar">{{ initials(e.fullName) }}</span>
                <div>
                  <strong>{{ e.fullName }}</strong>
                  <div class="muted small">{{ GENDER_LABELS[e.gender] }}<template v-if="e.address">, {{ e.address }}</template></div>
                </div>
              </div>
            </td>
            <td>{{ e.departmentName }}</td>
            <td><span class="badge badge-blue">{{ e.role }}</span></td>
            <td>
              <div>{{ e.phone }}</div>
              <div class="muted small">{{ e.email }}</div>
            </td>
            <td>{{ formatDate(e.dateOfBirth) }}</td>
            <td><span class="badge" :class="e.isActive ? 'badge-green' : 'badge-gray'">{{ e.isActive ? 'Đang làm' : 'Vô hiệu' }}</span></td>
            <td v-if="auth.isAdmin">
              <div class="actions">
                <button class="btn-secondary btn-sm" @click="openForm(e)">Sửa</button>
                <button class="btn-secondary btn-sm" @click="resetPassword(e)">Đặt lại MK</button>
                <button class="btn-sm" :class="e.isActive ? 'btn-danger' : 'btn-success'" @click="toggleActive(e)">
                  {{ e.isActive ? 'Vô hiệu' : 'Kích hoạt' }}
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <EmptyState v-else icon="users" title="Không tìm thấy nhân viên" text="Thử từ khóa khác hoặc bỏ bộ lọc." />
    </div>

    <div v-if="result.total > result.pageSize" class="pager">
      <span class="muted">{{ result.total }} nhân viên</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page <= 1" aria-label="Trang trước" @click="go(filter.page - 1)"><Icon name="left" :size="15" /></button>
      <span>{{ filter.page }} / {{ totalPages() }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page >= totalPages()" aria-label="Trang sau" @click="go(filter.page + 1)"><Icon name="right" :size="15" /></button>
    </div>
  </div>

  <Modal v-if="showForm" :title="editingId ? 'Sửa hồ sơ nhân viên' : 'Thêm nhân viên'" @close="showForm = false">
    <form @submit.prevent="save">
      <div v-if="formError" class="alert alert-error">{{ formError }}</div>
      <div class="grid-2">
        <div class="field"><label>Mã nhân viên</label><input v-model="form.employeeCode" required maxlength="30" /></div>
        <div class="field"><label>Họ tên</label><input v-model="form.fullName" required maxlength="200" /></div>
        <div class="field">
          <label>Bộ phận</label>
          <select v-model="form.departmentId" required>
            <option value="" disabled>-- Chọn --</option>
            <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.name }}</option>
          </select>
        </div>
        <div class="field">
          <label>Chức vụ</label>
          <select v-model="form.role" required>
            <option v-for="(label, key) in ROLE_LABELS" :key="key" :value="key">{{ label }}</option>
          </select>
        </div>
        <div class="field"><label>Ngày sinh</label><input v-model="form.dateOfBirth" type="date" /></div>
        <div class="field">
          <label>Giới tính</label>
          <select v-model="form.gender">
            <option v-for="(label, key) in GENDER_LABELS" :key="key" :value="key">{{ key === 'Unspecified' ? 'Không xác định' : label }}</option>
          </select>
        </div>
        <div class="field"><label>Điện thoại</label><input v-model="form.phone" maxlength="30" /></div>
        <div class="field"><label>Email</label><input v-model="form.email" type="email" maxlength="200" /></div>
        <div class="field"><label>Ngày vào làm</label><input v-model="form.joinDate" type="date" /></div>
        <div v-if="!editingId" class="field"><label>Mật khẩu ban đầu</label><input v-model="form.password" type="password" required minlength="6" /></div>
      </div>
      <div class="field"><label>Địa chỉ</label><input v-model="form.address" maxlength="500" /></div>
      <div class="modal-foot">
        <button type="button" class="btn-secondary" @click="showForm = false">Hủy</button>
        <button class="btn">Lưu</button>
      </div>
    </form>
  </Modal>
</template>
