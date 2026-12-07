<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { planApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
<<<<<<< HEAD
import { endOfDayIso, todayStr } from '../utils/format'
import Icon from '../components/Icon.vue'
=======
import { endOfDayIso, todayStr, roleLabel } from '../utils/format'
import { t } from '../i18n'
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94

const router = useRouter()
const auth = useAuthStore()
const employees = ref([])
const error = ref('')
const saving = ref(false)

const form = reactive({
  title: '',
  description: '',
  employeeId: '',
  deadline: '',
  tasks: [{ title: '', description: '', deadline: '' }]
})

onMounted(async () => {
  // Cấp dưới của bạn (Admin: mọi bộ phận; còn lại: cùng bộ phận)
  employees.value = await planApi.assignees()
})

const addTask = () => form.tasks.push({ title: '', description: '', deadline: '' })
const removeTask = (i) => form.tasks.splice(i, 1)

async function save() {
  error.value = ''
  saving.value = true
  try {
    const plan = await planApi.create({
      title: form.title,
      description: form.description || null,
      employeeId: Number(form.employeeId),
      deadline: endOfDayIso(form.deadline),
      tasks: form.tasks.map((task) => ({
        title: task.title,
        description: task.description || null,
        deadline: endOfDayIso(task.deadline)
      }))
    })
    router.push(`/plans/${plan.id}`)
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="page-head">
<<<<<<< HEAD
    <h1>Giao kế hoạch đào tạo</h1>
    <router-link to="/plans" class="btn-secondary btn-sm"><Icon name="left" :size="15" /> Danh sách kế hoạch</router-link>
=======
    <h1>{{ t('pc.title') }}</h1>
    <router-link to="/plans">{{ t('common.back') }}</router-link>
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94
  </div>

  <form class="card" @submit.prevent="save">
    <div v-if="error" class="alert alert-error">{{ error }}</div>

    <div class="grid-2">
      <div class="field"><label>{{ t('pc.name') }}</label><input v-model="form.title" required maxlength="300" /></div>
      <div class="field">
        <label>{{ t('pc.assignTo') }}</label>
        <select v-model="form.employeeId" required>
          <option value="" disabled>{{ t('pc.chooseEmployee') }}</option>
          <option v-for="e in employees" :key="e.id" :value="e.id">{{ e.employeeCode }} - {{ e.fullName }} ({{ roleLabel(e.role) }} · {{ e.departmentName }})</option>
        </select>
      </div>
    </div>
    <div class="grid-2">
      <div class="field">
        <label>{{ t('pc.deadline') }}</label>
        <input v-model="form.deadline" type="date" :min="todayStr()" required />
      </div>
    </div>
    <div class="field"><label>{{ t('common.description') }}</label><textarea v-model="form.description" maxlength="2000" /></div>

<<<<<<< HEAD
    <h2 style="margin-top: 20px">Các kế hoạch nhỏ</h2>
    <div class="muted small" style="margin-bottom: 8px">Deadline mỗi kế hoạch nhỏ không được vượt quá deadline của kế hoạch.</div>
    <div v-for="(t, i) in form.tasks" :key="i" class="task-row-form">
      <input v-model="t.title" placeholder="Nội dung công việc" required maxlength="300" />
      <input v-model="t.description" placeholder="Ghi chú (tùy chọn)" maxlength="1000" />
      <input v-model="t.deadline" type="date" :min="todayStr()" :max="form.deadline || undefined" required
             title="Deadline của kế hoạch nhỏ (không vượt quá deadline kế hoạch)" />
      <button type="button" class="btn-secondary btn-sm" :disabled="form.tasks.length === 1" title="Xóa dòng" aria-label="Xóa dòng" @click="removeTask(i)"><Icon name="x" :size="15" /></button>
    </div>
    <button type="button" class="btn-secondary btn-sm" @click="addTask"><Icon name="plus" :size="15" /> Thêm kế hoạch nhỏ</button>

    <div class="modal-foot">
      <router-link to="/plans" class="btn-secondary">Hủy</router-link>
      <button class="btn" :disabled="saving">{{ saving ? 'Đang lưu...' : 'Giao kế hoạch' }}</button>
=======
    <h2 style="margin-top: 20px">{{ t('pc.tasksTitle') }}</h2>
    <div class="muted small" style="margin-bottom: 8px">{{ t('pc.tasksHint') }}</div>
    <div v-for="(task, i) in form.tasks" :key="i" class="task-row-form">
      <input v-model="task.title" :placeholder="t('pc.taskTitlePh')" required maxlength="300" />
      <input v-model="task.description" :placeholder="t('pc.taskNotePh')" maxlength="1000" />
      <input v-model="task.deadline" type="date" :min="todayStr()" :max="form.deadline || undefined" required
             :title="t('pc.taskDeadlineTip')" />
      <button type="button" class="btn-secondary btn-sm" :disabled="form.tasks.length === 1" @click="removeTask(i)">✕</button>
    </div>
    <button type="button" class="btn-secondary btn-sm" @click="addTask">{{ t('pc.addTask') }}</button>

    <div class="modal-foot">
      <router-link to="/plans" class="btn-secondary" style="padding: 8px 14px; border: 1px solid #d1d5db; border-radius: 8px; color: inherit">{{ t('common.cancel') }}</router-link>
      <button class="btn" :disabled="saving">{{ saving ? t('common.saving') : t('pc.submit') }}</button>
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94
    </div>
  </form>
</template>
