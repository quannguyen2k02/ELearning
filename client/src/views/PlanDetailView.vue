<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { planApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import { useNotificationStore } from '../stores/notifications'
import Icon from '../components/Icon.vue'
import TaskStrip from '../components/TaskStrip.vue'
import {
  PLAN_STATUS, endOfDayIso, formatDate, formatDateTime, formatSize, toDateStr, todayStr
} from '../utils/format'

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
  if (confirm('Bỏ đánh dấu hoàn thành kế hoạch nhỏ này?'))
    run(() => planApi.setCompletion(plan.value.id, task.id, { completed: false }))
}

function removeAttachment(task, att) {
  if (!confirm(`Xóa tệp "${att.fileName}"?`)) return
  run(() => planApi.removeAttachment(plan.value.id, task.id, att.id))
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
  if (!confirm(`Xác nhận đánh giá ${passed ? 'PASS' : 'FAIL'}? Sau đó không thể thay đổi.`)) return
  run(() => planApi.evaluate(plan.value.id, { passed, comment: evalComment.value || null }))
}

async function remove() {
  if (!confirm('Xóa kế hoạch đào tạo này?')) return
  try { await planApi.remove(plan.value.id); notif.refresh(); router.push('/plans') } catch (e) { error.value = errorMessage(e) }
}
</script>

<template>
  <div class="page-head">
    <h1>Chi tiết kế hoạch đào tạo</h1>
    <router-link to="/plans" class="btn-secondary btn-sm"><Icon name="left" :size="15" /> Danh sách kế hoạch</router-link>
  </div>

  <div v-if="error" class="alert alert-error">{{ error }}</div>

  <template v-if="plan">
    <div class="card">
      <div style="display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; flex-wrap: wrap">
        <div>
          <h2 style="font-size: 20px">{{ plan.title }}</h2>
          <div v-if="plan.description" class="muted">{{ plan.description }}</div>
        </div>
        <div><span class="badge" :class="PLAN_STATUS[plan.status].cls">{{ PLAN_STATUS[plan.status].label }}</span></div>
      </div>
      <div class="grid-2 facts" style="margin-top: 14px">
        <div><span class="muted">Nhân viên:</span> <strong>{{ plan.employeeName }}</strong> <span class="mono muted">{{ plan.employeeCode }}</span></div>
        <div><span class="muted">Bộ phận:</span> <strong>{{ plan.departmentName }}</strong></div>
        <div><span class="muted">Người giao:</span> <strong>{{ plan.mentorName }}</strong></div>
        <div>
          <span class="muted">Deadline kế hoạch:</span> <strong>{{ formatDate(plan.deadline) }}</strong>
          <span v-if="plan.isOverdue" class="badge badge-red" style="margin-left: 4px">Quá hạn</span>
        </div>
        <div><span class="muted">Ngày giao:</span> {{ formatDate(plan.createdAt) }}</div>
        <div v-if="plan.evaluatedAt"><span class="muted">Ngày đánh giá:</span> {{ formatDate(plan.evaluatedAt) }}</div>
      </div>
      <TaskStrip class="lg" style="margin-top: 20px" :items="plan.tasks" />
      <div class="small muted" style="margin-top: 8px">
        {{ plan.tasks.filter((t) => t.isCompleted).length }} trên {{ plan.tasks.length }} kế hoạch nhỏ đã hoàn thành ({{ percent }}%)
      </div>

      <ul v-if="plan.deadlineChanges.length" class="history">
        <li v-for="(c, i) in plan.deadlineChanges" :key="i">
          Gia hạn kế hoạch {{ formatDate(c.oldDeadline) }} → {{ formatDate(c.newDeadline) }} ({{ formatDateTime(c.changedAt) }})<span v-if="c.reason"> – {{ c.reason }}</span>
        </li>
      </ul>
      <div v-if="canManage && !evaluated" style="margin-top: 10px">
        <button v-if="!extendingPlan" class="btn-secondary btn-sm" @click="openExtendPlan">Gia hạn deadline kế hoạch</button>
        <form v-else class="extend-box" @submit.prevent="confirmExtendPlan">
          <input v-model="planExt.date" type="date" :min="todayStr()" required />
          <input v-model="planExt.reason" placeholder="Lý do (tùy chọn)" style="flex: 1; min-width: 160px" />
          <button class="btn btn-sm" :disabled="busy">Lưu</button>
          <button type="button" class="btn-secondary btn-sm" @click="extendingPlan = false">Hủy</button>
        </form>
      </div>
    </div>

    <div class="card">
      <h2>Các kế hoạch nhỏ</h2>
      <div v-for="t in plan.tasks" :key="t.id" class="task" :class="{ done: t.isCompleted, late: t.isOverdue }">
        <input
          type="checkbox"
          :checked="t.isCompleted"
          :disabled="busy || !isAssignee || evaluated || (t.isOverdue && !t.isCompleted)"
          :title="!isAssignee ? 'Chỉ nhân viên được giao mới đánh dấu được' : t.isOverdue ? 'Đã quá hạn - chờ người giao đặt lại deadline' : ''"
          @click.prevent="onCheck(t)"
        />
        <div class="task-body">
          <div class="task-title">{{ t.title }}</div>
          <div v-if="t.description" class="muted small">{{ t.description }}</div>
          <div class="task-meta">
            <span class="small">Deadline: <strong>{{ formatDate(t.deadline) }}</strong></span>
            <span v-if="t.isCompleted" class="badge badge-green">Hoàn thành {{ formatDate(t.completedAt) }}</span>
            <span v-else-if="t.isOverdue" class="badge badge-red">Quá hạn</span>
            <span v-else class="badge badge-gray">Chưa hoàn thành</span>
          </div>

          <ul v-if="t.deadlineChanges.length" class="history">
            <li v-for="(c, i) in t.deadlineChanges" :key="i">
              Đổi deadline {{ formatDate(c.oldDeadline) }} → {{ formatDate(c.newDeadline) }} ({{ formatDateTime(c.changedAt) }})<span v-if="c.reason"> – {{ c.reason }}</span>
            </li>
          </ul>

          <!-- Ghi chú + tệp đính kèm của nhân viên -->
          <div v-if="t.completionNote" class="note-box">{{ t.completionNote }}</div>
          <ul v-if="t.attachments.length" class="attachments">
            <li v-for="a in t.attachments" :key="a.id">
              <Icon name="paperclip" :size="15" />
              <a :href="planApi.attachmentUrl(plan.id, t.id, a.id)" target="_blank" rel="noopener">{{ a.fileName }}</a>
              <span class="muted">({{ formatSize(a.fileSize) }})</span>
              <button v-if="isAssignee && !evaluated" class="link-btn" title="Xóa tệp" aria-label="Xóa tệp" @click="removeAttachment(t, a)"><Icon name="x" :size="14" /></button>
            </li>
          </ul>

          <!-- Form hoàn thành (ghi chú / tệp không bắt buộc) -->
          <form v-if="completing === t.id" class="complete-box" @submit.prevent="submitComplete(t)">
            <div class="field">
              <label>Ghi chú <span class="muted small">(không bắt buộc)</span></label>
              <textarea v-model="complete.note" maxlength="2000" placeholder="Bạn đã làm gì, kết quả, khó khăn..." />
            </div>
            <div class="field">
              <label>Đính kèm tệp <span class="muted small">(không bắt buộc, tối đa 5 tệp mỗi lần, mỗi tệp 50 MB)</span></label>
              <input type="file" multiple @change="onFiles" />
            </div>
            <div class="actions">
              <button class="btn btn-sm" :disabled="busy">{{ t.isCompleted ? 'Lưu' : 'Hoàn thành' }}</button>
              <button type="button" class="btn-secondary btn-sm" @click="completing = null">Hủy</button>
            </div>
          </form>
          <button
            v-else-if="t.isCompleted && isAssignee && !evaluated"
            class="btn-secondary btn-sm" style="margin-top: 8px" @click="openComplete(t)"
          >
            Sửa ghi chú / thêm tệp
          </button>

          <div v-if="t.isOverdue && canManage && !evaluated">
            <button v-if="extending !== t.id" class="btn-secondary btn-sm" style="margin-top: 8px" @click="openExtend(t)">Đặt lại deadline</button>
            <form v-else class="extend-box" @submit.prevent="confirmExtend(t)">
              <input v-model="ext.date" type="date" :min="todayStr()" :max="toDateStr(plan.deadline)" required
                     title="Không vượt quá deadline của kế hoạch" />
              <input v-model="ext.reason" placeholder="Lý do (tùy chọn)" style="flex: 1; min-width: 160px" />
              <button class="btn btn-sm" :disabled="busy">Lưu</button>
              <button type="button" class="btn-secondary btn-sm" @click="extending = null">Hủy</button>
            </form>
          </div>
        </div>
      </div>
    </div>

    <div v-if="plan.status === 'AwaitingEvaluation' && canManage" class="card">
      <h2>Đánh giá kết quả</h2>
      <div class="alert alert-info">Nhân viên đã hoàn thành tất cả kế hoạch nhỏ. Hãy đánh giá Pass hoặc Fail.</div>
      <div class="field"><label>Nhận xét</label><textarea v-model="evalComment" maxlength="2000" /></div>
      <div class="actions">
        <button class="btn-success" :disabled="busy" @click="evaluate(true)"><Icon name="check" :size="16" /> Pass</button>
        <button class="btn-danger" :disabled="busy" @click="evaluate(false)"><Icon name="x" :size="16" /> Fail</button>
      </div>
    </div>

    <div v-if="evaluated" class="card">
      <h2>Kết quả đánh giá</h2>
      <span class="badge" :class="PLAN_STATUS[plan.status].cls" style="font-size: 14px">{{ PLAN_STATUS[plan.status].label }}</span>
      <p v-if="plan.evaluationComment" style="margin-bottom: 0">{{ plan.evaluationComment }}</p>
    </div>

    <div v-if="canManage" style="text-align: right">
      <button class="btn-danger btn-sm" @click="remove"><Icon name="trash" :size="15" /> Xóa kế hoạch</button>
    </div>
  </template>
</template>
