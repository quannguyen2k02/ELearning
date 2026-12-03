<script setup>
import { ref, reactive, onMounted } from 'vue'
import { departmentApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import Modal from '../components/Modal.vue'

const auth = useAuthStore()
const items = ref([])
const error = ref('')
const showForm = ref(false)
const editingId = ref(null)
const form = reactive({ code: '', name: '', description: '' })
const formError = ref('')

async function load() {
  try { items.value = await departmentApi.list() } catch (e) { error.value = errorMessage(e) }
}
onMounted(load)

function openForm(d) {
  editingId.value = d?.id ?? null
  Object.assign(form, { code: d?.code ?? '', name: d?.name ?? '', description: d?.description ?? '' })
  formError.value = ''
  showForm.value = true
}

async function save() {
  formError.value = ''
  try {
    if (editingId.value) await departmentApi.update(editingId.value, form)
    else await departmentApi.create(form)
    showForm.value = false
    await load()
  } catch (e) { formError.value = errorMessage(e) }
}

async function remove(d) {
  if (!confirm(`Xóa bộ phận "${d.name}"?`)) return
  try { await departmentApi.remove(d.id); await load() } catch (e) { error.value = errorMessage(e) }
}
</script>

<template>
  <div class="page-head">
    <h1>Bộ phận</h1>
    <button v-if="auth.isAdmin" class="btn" @click="openForm()">+ Thêm bộ phận</button>
  </div>

  <div class="card">
    <div v-if="error" class="alert alert-error">{{ error }}</div>
    <div class="table-wrap">
      <table>
        <thead><tr><th>Mã</th><th>Tên bộ phận</th><th>Mô tả</th><th>Nhân viên</th><th>Tài liệu</th><th v-if="auth.isAdmin"></th></tr></thead>
        <tbody>
          <tr v-for="d in items" :key="d.id">
            <td class="mono">{{ d.code }}</td>
            <td><strong>{{ d.name }}</strong></td>
            <td class="muted">{{ d.description }}</td>
            <td>{{ d.employeeCount }}</td>
            <td>{{ d.documentCount }}</td>
            <td v-if="auth.isAdmin">
              <div class="actions">
                <button class="btn-secondary btn-sm" @click="openForm(d)">Sửa</button>
                <button class="btn-danger btn-sm" @click="remove(d)">Xóa</button>
              </div>
            </td>
          </tr>
          <tr v-if="!items.length"><td colspan="6" class="empty">Chưa có bộ phận.</td></tr>
        </tbody>
      </table>
    </div>
  </div>

  <Modal v-if="showForm" :title="editingId ? 'Sửa bộ phận' : 'Thêm bộ phận'" @close="showForm = false">
    <form @submit.prevent="save">
      <div v-if="formError" class="alert alert-error">{{ formError }}</div>
      <div class="field"><label>Mã bộ phận</label><input v-model="form.code" required maxlength="20" /></div>
      <div class="field"><label>Tên bộ phận</label><input v-model="form.name" required maxlength="200" /></div>
      <div class="field"><label>Mô tả</label><textarea v-model="form.description" maxlength="500" /></div>
      <div class="modal-foot">
        <button type="button" class="btn-secondary" @click="showForm = false">Hủy</button>
        <button class="btn">Lưu</button>
      </div>
    </form>
  </Modal>
</template>
