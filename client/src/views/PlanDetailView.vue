<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { planApi } from '../api'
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
function onCheck(task) {
  if (busy.value) return
  if (!task.isCompleted) return openComplete(task)
  if (confirm(t('pd.confirmUncheck')))
    run(() => planApi.setCompletion(plan.value.id, task.id, { completed: false }))
}

// ---------- Gỡ tệp đính kèm (hộp thoại xác nhận) ----------
const removingFile = ref(null) // { task, att }
const removeFileBusy = ref(false)
const removeFileError = ref('')

function removeAttachment(task, att) {
  removingFile.value = { task, att }
  removeFileError.value = ''
}
function closeRemoveFile() {
  if (!removeFileBusy.value) removingFile.value = null
}
async function confirmRemoveFile() {
  const { task, att } = removingFile.value
  removeFileBusy.value = true
  removeFileError.value = ''
  try {
    plan.value = await planApi.removeAttachment(plan.value.id, task.id, att.id)
    notif.refresh()
    removingFile.value = null
  } catch (e) {
    removeFileError.value = errorMessage(e)
  } finally {
    removeFileBusy.value = false
  }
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

// ---------- Đánh giá ----------
const evalComment = ref('')
function evaluate(passed) {
  if (!confirm(t('pd.confirmEval', { result: statusLabel(passed ? 'Passed' : 'Failed') }))) return
  run(() => planApi.evaluate(plan.value.id, { passed, comment: evalComment.value || null }))
}

async function remove() {
  if (!confirm(t('pd.confirmDelete'))) return
  try { await planApi.remove(plan.value.id); notif.refresh(); router.push('/plans') } catch (e) { error.value = errorMessage(e) }
}
</script>

<template>
  <div class="page-head">
    <h1>{{ t('pd.title') }}</h1>
    <router-link to="/plans" class="btn-secondary btn-sm"><Icon name="left" :size="15" /> {{ t('common.backToPlans') }}</router-link>
  </div>

  <div v-if="error" class="alert alert-error">{{ error }}</div>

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
      <h2>{{ t('pd.tasksTitle') }}</h2>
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

    <div v-if="plan.status === 'AwaitingEvaluation' && canManage" class="card">
      <h2>{{ t('pd.evalTitle') }}</h2>
      <div class="alert alert-info">{{ t('pd.evalInfo') }}</div>
      <div class="field"><label>{{ t('pd.comment') }}</label><textarea v-model="evalComment" maxlength="2000" /></div>
      <div class="actions">
        <button class="btn-success" :disabled="busy" @click="evaluate(true)"><Icon name="check" :size="16" /> {{ statusLabel('Passed') }}</button>
        <button class="btn-danger" :disabled="busy" @click="evaluate(false)"><Icon name="x" :size="16" /> {{ statusLabel('Failed') }}</button>
      </div>
    </div>

    <div v-if="evaluated" class="card">
      <h2>{{ t('pd.resultTitle') }}</h2>
      <span class="badge" :class="STATUS_CLASS[plan.status]" style="font-size: 14px">{{ statusLabel(plan.status) }}</span>
      <p v-if="plan.evaluationComment" style="margin-bottom: 0">{{ plan.evaluationComment }}</p>
    </div>

    <div v-if="canManage" style="text-align: right">
      <button class="btn-danger btn-sm" @click="remove"><Icon name="trash" :size="15" /> {{ t('pd.deletePlan') }}</button>
    </div>

    <Modal v-if="removingFile" :title="t('pd.removeFile')" @close="closeRemoveFile">
      <form @submit.prevent="confirmRemoveFile">
        <div v-if="removeFileError" class="alert alert-error" role="alert">{{ removeFileError }}</div>
        <p>{{ t('pd.confirmRemoveFile', { name: removingFile.att.fileName }) }}</p>
        <div class="modal-foot">
          <button type="button" class="btn-secondary" :disabled="removeFileBusy" @click="closeRemoveFile">{{ t('common.cancel') }}</button>
          <button class="btn-danger" :disabled="removeFileBusy">{{ t('common.delete') }}</button>
        </div>
      </form>
    </Modal>
  </template>
</template>
