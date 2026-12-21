<script setup>
import { confirmDialog } from '../composables/dialog'
import { ref, reactive, onMounted } from 'vue'
import { departmentApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import { t } from '../i18n'
import Modal from '../components/Modal.vue'
import Icon from '../components/Icon.vue'
import EmptyState from '../components/EmptyState.vue'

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
  if (!(await confirmDialog({ message: t('dept.confirmDelete', { name: d.name }), confirmText: t('common.delete'), danger: true }))) return
  try { await departmentApi.remove(d.id); await load() } catch (e) { error.value = errorMessage(e) }
}
</script>

<template>
  <div class="page-head">
    <div>
      <h1>{{ t('dept.title') }}</h1>
      <div class="page-sub">{{ t('dept.sub') }}</div>
    </div>
    <button v-if="auth.isAdmin" class="btn" @click="openForm()"><Icon name="plus" :size="16" /> {{ t('dept.addBtn') }}</button>
  </div>

  <div class="card">
    <div v-if="error" class="alert alert-error">{{ error }}</div>
    <div class="table-wrap">
      <table v-if="items.length">
        <thead><tr><th>{{ t('dept.colCode') }}</th><th>{{ t('dept.colName') }}</th><th>{{ t('dept.colDesc') }}</th><th>{{ t('dept.colEmployees') }}</th><th>{{ t('dept.colDocuments') }}</th><th v-if="auth.isAdmin"></th></tr></thead>
        <tbody>
          <tr v-for="d in items" :key="d.id">
            <td><span class="code-tag">{{ d.code }}</span></td>
            <td><strong>{{ d.name }}</strong></td>
            <td class="muted">{{ d.description }}</td>
            <td>{{ d.employeeCount }}</td>
            <td>{{ d.documentCount }}</td>
            <td v-if="auth.isAdmin">
              <div class="actions">
                <button class="btn-secondary btn-sm" @click="openForm(d)"><Icon name="edit" :size="15" /> {{ t('common.edit') }}</button>
                <button class="btn-danger btn-sm" :title="t('dept.deleteTip')" :aria-label="t('dept.deleteTip')" @click="remove(d)"><Icon name="trash" :size="15" /></button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <EmptyState v-else icon="building" :title="t('dept.emptyTitle')" :text="t('dept.emptyText')" />
    </div>
  </div>

  <Modal v-if="showForm" :title="editingId ? t('dept.editTitle') : t('dept.addTitle')" @close="showForm = false">
    <form @submit.prevent="save">
      <div v-if="formError" class="alert alert-error">{{ formError }}</div>
      <div class="field"><label>{{ t('dept.fieldCode') }}</label><input v-model="form.code" required maxlength="20" /></div>
      <div class="field"><label>{{ t('dept.fieldName') }}</label><input v-model="form.name" required maxlength="200" /></div>
      <div class="field"><label>{{ t('common.description') }}</label><textarea v-model="form.description" maxlength="500" /></div>
      <div class="modal-foot">
        <button type="button" class="btn-secondary" @click="showForm = false">{{ t('common.cancel') }}</button>
        <button class="btn">{{ t('common.save') }}</button>
      </div>
    </form>
  </Modal>
</template>
