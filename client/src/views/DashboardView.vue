<script setup>
import { ref, reactive, computed, onMounted, watch } from 'vue'
import { planApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import { STATUS_CLASS, statusLabel, roleLabel, initials, formatDate, startOfDayIso, endOfDayIso } from '../utils/format'
import { t } from '../i18n'
import DonutChart from '../components/DonutChart.vue'
import MiniDonut from '../components/MiniDonut.vue'
import EmptyState from '../components/EmptyState.vue'

const auth = useAuthStore()
const data = ref(null)
const error = ref('')
const loading = ref(false)
const filter = reactive({ from: '', to: '' })

async function load() {
  loading.value = true
  error.value = ''
  try {
    data.value = await planApi.dashboard({
      from: filter.from ? startOfDayIso(filter.from) : undefined,
      to: filter.to ? endOfDayIso(filter.to) : undefined,
    })
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    loading.value = false
  }
}
watch(() => [filter.from, filter.to], load)
onMounted(load)

const overview = computed(() => data.value?.overview)
const planSegments = computed(() =>
  overview.value
    ? [
        { label: statusLabel('Passed'), value: overview.value.passedPlans, color: '#2fd6a0' },
        { label: statusLabel('Failed'), value: overview.value.failedPlans, color: '#f0605c' },
        { label: statusLabel('InProgress'), value: overview.value.inProgressPlans, color: '#3d70f7' },
        { label: statusLabel('AwaitingEvaluation'), value: overview.value.awaitingEvaluationPlans, color: '#f5b13d' },
      ]
    : [],
)
const taskSegments = computed(() =>
  overview.value
    ? [
        { label: t('dashboard.done'), value: overview.value.completedTasks, color: '#3d70f7' },
        { label: t('dashboard.overdue'), value: overview.value.overdueTasks, color: '#f0605c' },
        {
          label: t('dashboard.tasksPending'),
          value: Math.max(0, overview.value.totalTasks - overview.value.completedTasks - overview.value.overdueTasks),
          color: '#2b3a52',
        },
      ]
    : [],
)

const pctText = (done, total) => (total ? `${Math.round((done * 100) / total)}%` : '—')
const isLatePlan = (row) =>
  row && !['Passed', 'Failed'].includes(row.status) && (row.isOverdue || row.overdueTasks > 0)
const roleBadge = (r) => (r === 'Mentor' ? 'badge-amber' : r === 'Manager' ? 'badge-gray' : 'badge-blue')

const overdueMine = computed(() =>
  (data.value?.myPlans ?? []).filter(isLatePlan).map((p) => p.title),
)
const empColCount = computed(() => (auth.role === 'Mentor' ? 7 : 9))
</script>

<template>
  <div class="page-head">
    <h1>{{ t('dashboard.title') }}</h1>
    <div class="period-ctl">
      <label for="dash-from">{{ t('dashboard.from') }}</label>
      <input id="dash-from" v-model="filter.from" type="date" />
      <label for="dash-to">{{ t('dashboard.to') }}</label>
      <input id="dash-to" v-model="filter.to" type="date" />
    </div>
  </div>

  <div v-if="error" class="alert alert-error" role="alert">{{ error }}</div>
  <div v-if="loading && !data" class="page-loading"><span class="spinner"></span></div>

  <template v-if="data && overview">
    <!-- Tổng quan: biểu đồ tròn -->
    <div class="card">
      <div class="overview">
        <DonutChart
          :title="t('dashboard.plansTitle')"
          :segments="planSegments"
          :center-value="String(overview.totalPlans)"
          :center-label="t('dashboard.totalPlans')"
        >
          <template #footer>
            <div class="ov-note">⚑ {{ t('dashboard.overdue') }} <b>{{ overview.overduePlans }}</b></div>
          </template>
        </DonutChart>
        <DonutChart
          :title="t('dashboard.tasksTitle')"
          :segments="taskSegments"
          :center-value="pctText(overview.completedTasks, overview.totalTasks)"
          :center-label="t('dashboard.done')"
        >
          <template #footer>
            <div class="ov-note ov-note-total">{{ t('dashboard.totalTasks', { n: overview.totalTasks }) }}</div>
          </template>
        </DonutChart>
      </div>
    </div>

    <!-- Admin: theo bộ phận -->
    <div v-if="auth.isAdmin" class="card">
      <h2>{{ t('dashboard.byDepartment') }}</h2>
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>{{ t('common.department') }}</th>
              <th class="num">{{ t('dashboard.colTotal') }}</th>
              <th class="num">{{ statusLabel('Passed') }}</th>
              <th class="num">{{ statusLabel('Failed') }}</th>
              <th class="num">{{ statusLabel('InProgress') }}</th>
              <th class="num">{{ t('dashboard.colAwaiting') }}</th>
              <th class="num">{{ t('dashboard.overdue') }}</th>
              <th>{{ t('dashboard.colTaskProgress') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="d in data.byDepartment" :key="d.departmentId">
              <td><strong>{{ d.departmentName }}</strong></td>
              <td class="num">{{ d.stats.totalPlans }}</td>
              <td class="num" style="color: var(--green-ink)">{{ d.stats.passedPlans }}</td>
              <td class="num">{{ d.stats.failedPlans }}</td>
              <td class="num">{{ d.stats.inProgressPlans }}</td>
              <td class="num">{{ d.stats.awaitingEvaluationPlans }}</td>
              <td class="num">
                <span v-if="d.stats.overduePlans" class="badge badge-red">{{ d.stats.overduePlans }}</span>
                <template v-else>—</template>
              </td>
              <td>
                <div class="mini-cell">
                  <MiniDonut :done="d.stats.completedTasks" :total="d.stats.totalTasks" :overdue="d.stats.overdueTasks" />
                  <span class="mono">{{ d.stats.completedTasks }}/{{ d.stats.totalTasks }}</span>
                </div>
              </td>
            </tr>
            <tr>
              <td><strong>{{ t('dashboard.title') }}</strong></td>
              <td class="num"><strong>{{ overview.totalPlans }}</strong></td>
              <td class="num" style="color: var(--green-ink)"><strong>{{ overview.passedPlans }}</strong></td>
              <td class="num"><strong>{{ overview.failedPlans }}</strong></td>
              <td class="num"><strong>{{ overview.inProgressPlans }}</strong></td>
              <td class="num"><strong>{{ overview.awaitingEvaluationPlans }}</strong></td>
              <td class="num">
                <span v-if="overview.overduePlans" class="badge badge-red"><strong>{{ overview.overduePlans }}</strong></span>
                <template v-else>—</template>
              </td>
              <td>
                <div class="mini-cell">
                  <MiniDonut :done="overview.completedTasks" :total="overview.totalTasks" :overdue="overview.overdueTasks" />
                  <span class="mono">{{ overview.completedTasks }}/{{ overview.totalTasks }}</span>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- Admin / Manager / Mentor: theo nhân viên -->
    <div v-if="auth.role !== 'IDL'" class="card">
      <h2>{{ t('dashboard.byEmployee') }}</h2>
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>{{ t('dashboard.employee') }}</th>
              <th v-if="auth.role === 'Admin' || auth.role === 'Manager'">{{ t('emp.colRole') }}</th>
              <th v-if="auth.isAdmin">{{ t('common.department') }}</th>
              <th class="num">{{ t('dashboard.colTotal') }}</th>
              <th class="num">{{ statusLabel('Passed') }}</th>
              <th v-if="auth.role === 'Manager'" class="num">{{ statusLabel('Failed') }}</th>
              <th class="num">{{ statusLabel('InProgress') }}</th>
              <th class="num">{{ auth.role === 'Mentor' ? t('dashboard.colAwaitingMine') : t('dashboard.colAwaiting') }}</th>
              <th class="num">{{ t('dashboard.overdue') }}</th>
              <th>{{ t('dashboard.colTaskProgress') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="e in data.byEmployee" :key="e.employeeId">
              <td>
                <div class="person">
                  <span class="avatar">{{ initials(e.fullName) }}</span>
                  <div>
                    <div class="nm" style="font-weight: 600">{{ e.fullName }}</div>
                    <div class="muted small mono">{{ e.employeeCode }}</div>
                  </div>
                </div>
              </td>
              <td v-if="auth.role === 'Admin' || auth.role === 'Manager'">
                <span class="badge" :class="roleBadge(e.role)">{{ roleLabel(e.role) }}</span>
              </td>
              <td v-if="auth.isAdmin">{{ e.departmentName }}</td>
              <td class="num">{{ e.stats.totalPlans }}</td>
              <td class="num">{{ e.stats.passedPlans }}</td>
              <td v-if="auth.role === 'Manager'" class="num">{{ e.stats.failedPlans }}</td>
              <td class="num">{{ e.stats.inProgressPlans }}</td>
              <td class="num">{{ e.stats.awaitingEvaluationPlans }}</td>
              <td class="num">
                <span v-if="e.stats.overduePlans" class="badge badge-red">{{ e.stats.overduePlans }}</span>
                <template v-else>—</template>
              </td>
              <td>
                <div class="mini-cell">
                  <MiniDonut :done="e.stats.completedTasks" :total="e.stats.totalTasks" :overdue="e.stats.overdueTasks" />
                  <span class="mono">{{ e.stats.completedTasks }}/{{ e.stats.totalTasks }}</span>
                </div>
              </td>
            </tr>
            <tr v-if="!data.byEmployee.length">
              <td :colspan="empColCount" class="empty">{{ t('dashboard.empty') }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <!-- IDL: kế hoạch của tôi -->
    <template v-else>
      <div v-if="overdueMine.length" class="alert alert-red">
        ⚑ {{ t('dashboard.overdue') }}: {{ overdueMine.join(', ') }}
      </div>
      <div class="card">
        <h2>{{ t('dashboard.myPlans') }}</h2>
        <div class="table-wrap">
          <table v-if="data.myPlans.length">
            <thead>
              <tr>
                <th>{{ t('plans.colPlan') }}</th>
                <th>{{ t('plans.colAssigner') }}</th>
                <th>{{ t('plans.colDeadline') }}</th>
                <th>{{ t('dashboard.colTaskProgress') }}</th>
                <th class="num">{{ t('dashboard.done') }}</th>
                <th>{{ t('plans.colStatus') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in data.myPlans" :key="row.id">
                <td>
                  <strong>{{ row.title }}</strong>
                  <div class="muted small">{{ row.totalTasks }} {{ t('dashboard.tasksUnit') }}</div>
                </td>
                <td>{{ row.mentorName }}</td>
                <td class="mono">
                  {{ formatDate(row.deadline) }}
                  <span v-if="isLatePlan(row)" class="badge badge-red">{{ t('dashboard.overdue') }}</span>
                </td>
                <td><MiniDonut :done="row.completedTasks" :total="row.totalTasks" :overdue="row.overdueTasks" /></td>
                <td class="num">{{ row.completedTasks }}/{{ row.totalTasks }}</td>
                <td><span class="badge" :class="STATUS_CLASS[row.status]">{{ statusLabel(row.status) }}</span></td>
              </tr>
            </tbody>
          </table>
          <EmptyState v-else icon="clipboard" :title="t('dashboard.empty')" text="" />
        </div>
      </div>
    </template>
  </template>
</template>
