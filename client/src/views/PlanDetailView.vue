<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { planApi } from '../api'
import { confirmDialog } from '../composables/dialog'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import { useNotificationStore } from '../stores/notifications'
import Icon from '../components/Icon.vue'
import Modal from '../components/Modal.vue'
import TaskStrip from '../components/TaskStrip.vue'
import {
  STATUS_CLASS, statusLabel, endOfDayIso, formatDate, formatDateTime, formatSize, toDateStr, todayStr
} from '../utils/format'
import { t } from '../i18n'

const props = defineProps({ id: String })
const router = useRouter()
const auth = useAuthStore()
const notif = useNotificationStore()

const plan = ref(null)
const error = ref('')
const busy = ref(false)

const isAssignee = computed(() => plan.value && plan.value.employeeId === auth.user.id)
// Người giao (lưu ở mentorId) hoặc Admin được gia hạn / đánh giá / xóa
const canManage = computed(() => plan.value && (auth.isAdmin || plan.value.mentorId === auth.user.id))
const evaluated = computed(() => plan.value && ['Passed', 'Failed'].includes(plan.value.status))
const percent = computed(() => {
  const t = plan.value?.tasks ?? []
  return t.length ? Math.round((t.filter((x) => x.isCompleted).length * 100) / t.length) : 0
})

async function load() {
  try { plan.value = await planApi.get(props.id) } catch (e) { error.value = errorMessage(e) }
}
onMounted(load)

async function run(fn) {
  error.value = ''
  busy.value = true
  try {
    plan.value = await fn()
    notif.refresh()
    return true
  } catch (e) {
    error.value = errorMessage(e)
    return false
  } finally {
    busy.value = false
  }
}

// ---------- Hoàn thành kế hoạch nhỏ (ghi chú + tệp đính kèm, không bắt buộc) ----------
const completing = ref(null) // id kế hoạch nhỏ đang mở form
const complete = reactive({ note: '', files: [] })

function openComplete(task) {
  completing.value = task.id
  complete.note = task.completionNote ?? ''
  complete.files = []
}
function onFiles(e) { complete.files = Array.from(e.target.files) }

async function submitComplete(task) {
  const ok = await run(() =>
    planApi.setCompletion(plan.value.id, task.id, { completed: true, note: complete.note, files: complete.files })
  )
  if (ok) completing.value = null
}

// Bấm vào ô tích: chưa xong -> mở form hoàn thành; đã xong -> bỏ hoàn thành
async function onCheck(task) {
  if (busy.value) return
  if (!task.isCompleted) return openComplete(task)
  const ok = await confirmDialog({ message: t('pd.confirmUncheck'), danger: true })
  if (ok) run(() => planApi.setCompletion(plan.value.id, task.id, { completed: false }))
}

// ---------- Gỡ tệp đính kèm ----------
async function removeAttachment(task, att) {
  const ok = await confirmDialog({
    title: t('pd.removeFile'),
    message: t('pd.confirmRemoveFile', { name: att.fileName }),
    confirmText: t('common.delete'),
    danger: true
  })
  if (ok) await run(() => planApi.removeAttachment(plan.value.id, task.id, att.id))
}

// ---------- Đặt lại deadline kế hoạch nhỏ ----------
const extending = ref(null)
const ext = reactive({ date: '', reason: '' })
function openExtend(task) { extending.value = task.id; ext.date = ''; ext.reason = '' }
async function confirmExtend(task) {
  const ok = await run(() => planApi.extendDeadline(plan.value.id, task.id, { newDeadline: endOfDayIso(ext.date), reason: ext.reason || null }))
  if (ok) extending.value = null
}

// ---------- Gia hạn deadline kế hoạch lớn ----------
const extendingPlan = ref(false)
const planExt = reactive({ date: '', reason: '' })
function openExtendPlan() { extendingPlan.value = true; planExt.date = ''; planExt.reason = '' }
async function confirmExtendPlan() {
  const ok = await run(() => planApi.extendPlanDeadline(plan.value.id, { newDeadline: endOfDayIso(planExt.date), reason: planExt.reason || null }))
  if (ok) extendingPlan.value = false
}

// ---------- Mentor: thêm / sửa kế hoạch nhỏ ----------
const taskForm = reactive({ open: false, id: null, title: '', description: '', date: '', originalDeadline: null, error: '' })

function openAddTask() {
  Object.assign(taskForm, { open: true, id: null, title: '', description: '', date: '', originalDeadline: null, error: '' })
}
function openEditTask(task) {
  Object.assign(taskForm, {
    open: true, id: task.id, title: task.title, description: task.description ?? '',
    date: toDateStr(task.deadline), originalDeadline: task.deadline, error: ''
  })
}
function closeTaskForm() {
  if (!busy.value) taskForm.open = false
}
async function submitTaskForm() {
  taskForm.error = ''
  // Giữ nguyên mốc deadline cũ nếu mentor không đổi ngày (tránh ghi lịch sử đổi deadline thừa)
  const deadline = taskForm.id && toDateStr(taskForm.originalDeadline) === taskForm.date
    ? taskForm.originalDeadline
    : endOfDayIso(taskForm.date)
  const body = { title: taskForm.title.trim(), description: taskForm.description.trim() || null, deadline }
  const ok = await run(() =>
    taskForm.id ? planApi.updateTask(plan.value.id, taskForm.id, body) : planApi.addTask(plan.value.id, body)
  )
  if (ok) taskForm.open = false
  else { taskForm.error = error.value; error.value = '' }
}

async function removeTask(task) {
  const ok = await confirmDialog({
    title: t('pd.deleteTask'),
    message: t('pd.confirmDeleteTask', { name: task.title }),
    confirmText: t('common.delete'),
    danger: true
  })
  if (ok) await run(() => planApi.removeTask(plan.value.id, task.id))
}

// ---------- Mentor: đánh giá kế hoạch nhỏ ----------
const taskEval = reactive({ task: null, comment: '', error: '' })
function openTaskEval(task) {
  Object.assign(taskEval, { task, comment: task.evaluationComment ?? '', error: '' })
}
function closeTaskEval() {
  if (!busy.value) taskEval.task = null
}
async function submitTaskEval(passed) {
  taskEval.error = ''
  if (!passed && !taskEval.comment.trim()) { taskEval.error = t('pd.failReasonRequired'); return }
  const ok = await run(() =>
    planApi.evaluateTask(plan.value.id, taskEval.task.id, { passed, comment: taskEval.comment.trim() || null })
  )
  if (ok) taskEval.task = null
  else { taskEval.error = error.value; error.value = '' }
}

// ---------- Mentor: đánh Fail kế hoạch lớn (không cần chờ nhân viên hoàn thành) ----------
const failForm = reactive({ open: false, reason: '', error: '' })
function openFail() { Object.assign(failForm, { open: true, reason: '', error: '' }) }
function closeFail() { if (!busy.value) failForm.open = false }
async function submitFail() {
  failForm.error = ''
  if (!failForm.reason.trim()) { failForm.error = t('pd.failReasonRequired'); return }
  const ok = await run(() => planApi.failPlan(plan.value.id, { reason: failForm.reason.trim() }))
  if (ok) failForm.open = false
  else { failForm.error = error.value; error.value = '' }
}

async function remove() {
  const ok = await confirmDialog({
    title: t('pd.deletePlan'),
    message: t('pd.confirmDelete'),
    confirmText: t('common.delete'),
    danger: true
  })
  if (!ok) return
  try { await planApi.remove(plan.value.id); notif.refresh(); router.push('/plans') } catch (e) { error.value = errorMessage(e) }
}
</script>

<template>
  <div class="page-head">
    <h1>{{ t('pd.title') }}</h1>
    <router-link to="/plans" class="btn-secondary btn-sm"><Icon name="left" :size="15" /> {{ t('common.backToPlans') }}</router-link>
  </div>

  <div v-if="error" class="alert alert-error">{{ error }}</div>

  <div v-if="!plan && !error" class="page-loading"><span class="spinner"></span></div>

  <template v-if="plan">
    <div class="card">
      <div style="display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; flex-wrap: wrap">
        <div>
          <h2 style="font-size: 20px">{{ plan.title }}</h2>
          <div v-if="plan.description" class="muted">{{ plan.description }}</div>
        </div>
        <div><span class="badge" :class="STATUS_CLASS[plan.status]">{{ statusLabel(plan.status) }}</span></div>
      </div>
      <div class="grid-2 facts" style="margin-top: 14px">
        <div><span class="muted">{{ t('pd.employee') }}</span> <strong>{{ plan.employeeName }}</strong> <span class="mono muted">{{ plan.employeeCode }}</span></div>
        <div><span class="muted">{{ t('pd.department') }}</span> <strong>{{ plan.departmentName }}</strong></div>
        <div><span class="muted">{{ t('pd.assigner') }}</span> <strong>{{ plan.mentorName }}</strong></div>
        <div>
          <span class="muted">{{ t('pd.planDeadline') }}</span> <strong>{{ formatDate(plan.deadline) }}</strong>
          <span v-if="plan.isOverdue" class="badge badge-red" style="margin-left: 4px">{{ t('common.overdue') }}</span>
        </div>
        <div><span class="muted">{{ t('pd.assignedOn') }}</span> {{ formatDate(plan.createdAt) }}</div>
        <div v-if="plan.evaluatedAt"><span class="muted">{{ t('pd.evaluatedOn') }}</span> {{ formatDate(plan.evaluatedAt) }}</div>
      </div>
      <TaskStrip class="lg" style="margin-top: 20px" :items="plan.tasks" />
      <div class="small muted" style="margin-top: 8px">
        {{ t('pd.progress', { done: plan.tasks.filter((x) => x.isCompleted).length, total: plan.tasks.length, pct: percent }) }}
      </div>

      <ul v-if="plan.deadlineChanges.length" class="history">
        <li v-for="(c, i) in plan.deadlineChanges" :key="i">
          {{ t('pd.histPlan', { old: formatDate(c.oldDeadline), new: formatDate(c.newDeadline), at: formatDateTime(c.changedAt) }) }}<span v-if="c.reason"> – {{ c.reason }}</span>
        </li>
      </ul>
      <div v-if="canManage && !evaluated" style="margin-top: 10px">
        <button v-if="!extendingPlan" class="btn-secondary btn-sm" @click="openExtendPlan">{{ t('pd.extendPlan') }}</button>
        <form v-else class="extend-box" @submit.prevent="confirmExtendPlan">
          <input v-model="planExt.date" type="date" :min="todayStr()" required />
          <input v-model="planExt.reason" :placeholder="t('pd.reasonPh')" style="flex: 1; min-width: 160px" />
          <button class="btn btn-sm" :disabled="busy">{{ t('common.save') }}</button>
          <button type="button" class="btn-secondary btn-sm" @click="extendingPlan = false">{{ t('common.cancel') }}</button>
        </form>
      </div>
    </div>

    <div class="card">
      <div class="card-head-row">
        <h2>{{ t('pd.tasksTitle') }}</h2>
        <button v-if="canManage && !evaluated" class="btn btn-sm" :disabled="busy" @click="openAddTask">
          <Icon name="plus" :size="15" /> {{ t('pd.addTask') }}
        </button>
      </div>
      <div v-for="task in plan.tasks" :key="task.id" class="task" :class="{ done: task.isCompleted, late: task.isOverdue }">
        <input
          type="checkbox"
          :checked="task.isCompleted"
          :disabled="busy || !isAssignee || evaluated || (task.isOverdue && !task.isCompleted)"
          :title="!isAssignee ? t('pd.onlyAssignee') : task.isOverdue ? t('pd.overdueWait') : ''"
          @click.prevent="onCheck(task)"
        />
        <div class="task-body">
          <div class="task-title">{{ task.title }}</div>
          <div v-if="task.description" class="muted small">{{ task.description }}</div>
          <div class="task-meta">
            <span class="small">{{ t('pd.taskDeadline') }} <strong>{{ formatDate(task.deadline) }}</strong></span>
            <span v-if="task.isCompleted" class="badge badge-green">{{ t('pd.doneOn', { date: formatDate(task.completedAt) }) }}</span>
            <span v-else-if="task.isOverdue" class="badge badge-red">{{ t('common.overdue') }}</span>
            <span v-else class="badge badge-gray">{{ t('pd.notDone') }}</span>
          </div>

          <ul v-if="task.deadlineChanges.length" class="history">
            <li v-for="(c, i) in task.deadlineChanges" :key="i">
              {{ t('pd.histTask', { old: formatDate(c.oldDeadline), new: formatDate(c.newDeadline), at: formatDateTime(c.changedAt) }) }}<span v-if="c.reason"> – {{ c.reason }}</span>
            </li>
          </ul>

          <!-- Ghi chú + tệp đính kèm của nhân viên -->
          <div v-if="task.completionNote" class="note-box">{{ task.completionNote }}</div>
          <ul v-if="task.attachments.length" class="attachments">
            <li v-for="a in task.attachments" :key="a.id">
              <Icon name="paperclip" :size="15" />
              <a :href="planApi.attachmentUrl(plan.id, task.id, a.id)" target="_blank" rel="noopener">{{ a.fileName }}</a>
              <span class="muted">({{ formatSize(a.fileSize) }})</span>
              <button v-if="isAssignee && !evaluated" class="link-btn" :title="t('pd.removeFile')" :aria-label="t('pd.removeFile')" @click="removeAttachment(task, a)"><Icon name="x" :size="14" /></button>
            </li>
          </ul>

          <!-- Kết quả mentor đánh giá kế hoạch nhỏ -->
          <div v-if="task.isPassed !== null && task.isPassed !== undefined" class="eval-box" :class="task.isPassed ? 'pass' : 'fail'">
            <span class="badge" :class="task.isPassed ? 'badge-green' : 'badge-red'">
              {{ task.isPassed ? t('pd.taskPassed') : t('pd.taskFailed') }}
            </span>
            <span v-if="task.evaluatedAt" class="muted small">{{ formatDateTime(task.evaluatedAt) }}</span>
            <div v-if="task.evaluationComment" class="small">{{ task.evaluationComment }}</div>
          </div>

          <!-- Mentor: sửa / xóa / đánh giá kế hoạch nhỏ -->
          <div v-if="canManage && !evaluated" class="actions task-actions">
            <button v-if="task.isCompleted" class="btn-secondary btn-sm" :disabled="busy" @click="openTaskEval(task)">
              <Icon name="check" :size="14" /> {{ task.isPassed === null || task.isPassed === undefined ? t('pd.evalTask') : t('pd.reEvalTask') }}
            </button>
            <button class="btn-secondary btn-sm" :disabled="busy" @click="openEditTask(task)"><Icon name="edit" :size="14" /> {{ t('common.edit') }}</button>
            <button class="btn-danger btn-sm" :disabled="busy" @click="removeTask(task)"><Icon name="trash" :size="14" /> {{ t('common.delete') }}</button>
          </div>

          <!-- Form hoàn thành (ghi chú / tệp không bắt buộc) -->
          <form v-if="completing === task.id" class="complete-box" @submit.prevent="submitComplete(task)">
            <div class="field">
              <label>{{ t('pd.noteLabel') }} <span class="muted small">{{ t('pd.optional') }}</span></label>
              <textarea v-model="complete.note" maxlength="2000" :placeholder="t('pd.notePh')" />
            </div>
            <div class="field">
              <label>{{ t('pd.attachLabel') }} <span class="muted small">{{ t('pd.attachHint') }}</span></label>
              <input type="file" multiple @change="onFiles" />
            </div>
            <div class="actions">
              <button class="btn btn-sm" :disabled="busy">{{ task.isCompleted ? t('common.save') : t('pd.complete') }}</button>
              <button type="button" class="btn-secondary btn-sm" @click="completing = null">{{ t('common.cancel') }}</button>
            </div>
          </form>
          <button
            v-else-if="task.isCompleted && isAssignee && !evaluated"
            class="btn-secondary btn-sm" style="margin-top: 8px" @click="openComplete(task)"
          >
            {{ t('pd.editNote') }}
          </button>

          <div v-if="task.isOverdue && canManage && !evaluated">
            <button v-if="extending !== task.id" class="btn-secondary btn-sm" style="margin-top: 8px" @click="openExtend(task)">{{ t('pd.resetDeadline') }}</button>
            <form v-else class="extend-box" @submit.prevent="confirmExtend(task)">
              <input v-model="ext.date" type="date" :min="todayStr()" :max="toDateStr(plan.deadline)" required
                     :title="t('pd.extendTip')" />
              <input v-model="ext.reason" :placeholder="t('pd.reasonPh')" style="flex: 1; min-width: 160px" />
              <button class="btn btn-sm" :disabled="busy">{{ t('common.save') }}</button>
              <button type="button" class="btn-secondary btn-sm" @click="extending = null">{{ t('common.cancel') }}</button>
            </form>
          </div>
        </div>
      </div>
    </div>

    <div v-if="canManage && !evaluated" class="card">
      <h2>{{ t('pd.evalTitle') }}</h2>
      <div class="alert alert-info">
        {{ plan.status === 'AwaitingEvaluation' ? t('pd.evalInfoAwaiting') : t('pd.evalInfo') }}
      </div>
      <div class="actions">
        <button class="btn-danger" :disabled="busy" @click="openFail"><Icon name="x" :size="16" /> {{ t('pd.failPlan') }}</button>
      </div>
    </div>

    <div v-if="evaluated" class="card">
      <h2>{{ t('pd.resultTitle') }}</h2>
      <span class="badge" :class="STATUS_CLASS[plan.status]" style="font-size: 14px">{{ statusLabel(plan.status) }}</span>
      <p v-if="plan.evaluationComment" style="margin-bottom: 0">
        <span v-if="plan.status === 'Failed'" class="muted">{{ t('pd.failReason') }} </span>{{ plan.evaluationComment }}
      </p>
    </div>

    <div v-if="canManage" style="text-align: right">
      <button class="btn-danger btn-sm" @click="remove"><Icon name="trash" :size="15" /> {{ t('pd.deletePlan') }}</button>
    </div>

    <!-- Thêm / sửa kế hoạch nhỏ -->
    <Modal v-if="taskForm.open" :title="taskForm.id ? t('pd.editTask') : t('pd.addTask')" @close="closeTaskForm">
      <form @submit.prevent="submitTaskForm">
        <div v-if="taskForm.error" class="alert alert-error" role="alert">{{ taskForm.error }}</div>
        <div class="field">
          <label for="tf-title">{{ t('pd.taskTitle') }}</label>
          <input id="tf-title" v-model="taskForm.title" maxlength="300" required />
        </div>
        <div class="field">
          <label for="tf-desc">{{ t('common.description') }} <span class="muted small">{{ t('pd.optional') }}</span></label>
          <textarea id="tf-desc" v-model="taskForm.description" maxlength="1000" />
        </div>
        <div class="field">
          <label for="tf-date">{{ t('pd.taskDeadline') }}</label>
          <input id="tf-date" v-model="taskForm.date" type="date" required
                 :min="taskForm.id && taskForm.originalDeadline ? undefined : todayStr()"
                 :max="toDateStr(plan.deadline)" :title="t('pd.extendTip')" />
        </div>
        <div class="modal-foot">
          <button type="button" class="btn-secondary" :disabled="busy" @click="closeTaskForm">{{ t('common.cancel') }}</button>
          <button class="btn" :disabled="busy">{{ busy ? t('common.saving') : t('common.save') }}</button>
        </div>
      </form>
    </Modal>

    <!-- Đánh giá kế hoạch nhỏ -->
    <Modal v-if="taskEval.task" :title="t('pd.evalTask')" @close="closeTaskEval">
      <div v-if="taskEval.error" class="alert alert-error" role="alert">{{ taskEval.error }}</div>
      <p class="dialog-message"><strong>{{ taskEval.task.title }}</strong></p>
      <div class="field">
        <label for="te-comment">{{ t('pd.comment') }} <span class="muted small">{{ t('pd.commentHint') }}</span></label>
        <textarea id="te-comment" v-model="taskEval.comment" maxlength="2000" />
      </div>
      <div class="modal-foot">
        <button type="button" class="btn-secondary" :disabled="busy" @click="closeTaskEval">{{ t('common.cancel') }}</button>
        <button type="button" class="btn-danger" :disabled="busy" @click="submitTaskEval(false)"><Icon name="x" :size="16" /> {{ t('pd.taskFailed') }}</button>
        <button type="button" class="btn-success" :disabled="busy" @click="submitTaskEval(true)"><Icon name="check" :size="16" /> {{ t('pd.taskPassed') }}</button>
      </div>
    </Modal>

    <!-- Đánh Fail kế hoạch lớn -->
    <Modal v-if="failForm.open" :title="t('pd.failPlan')" @close="closeFail">
      <form @submit.prevent="submitFail">
        <div v-if="failForm.error" class="alert alert-error" role="alert">{{ failForm.error }}</div>
        <p class="dialog-message">{{ t('pd.failPlanInfo') }}</p>
        <div class="field">
          <label for="fp-reason">{{ t('pd.failReason') }}</label>
          <textarea id="fp-reason" v-model="failForm.reason" maxlength="2000" required />
        </div>
        <div class="modal-foot">
          <button type="button" class="btn-secondary" :disabled="busy" @click="closeFail">{{ t('common.cancel') }}</button>
          <button class="btn-danger" :disabled="busy">{{ t('pd.failPlan') }}</button>
        </div>
      </form>
    </Modal>
  </template>
</template>
