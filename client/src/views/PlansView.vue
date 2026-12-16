<script setup>
import { ref, reactive, computed, onMounted, watch } from 'vue'
import { planApi, departmentApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import { PLAN_STATUS_KEYS, STATUS_CLASS, statusLabel, endOfDayIso, formatDate, startOfDayIso } from '../utils/format'
import { t } from '../i18n'
import Icon from '../components/Icon.vue'
import EmptyState from '../components/EmptyState.vue'
import TaskStrip from '../components/TaskStrip.vue'

const PAGE_SIZE = 10
const auth = useAuthStore()

const departments = ref([])
const result = ref({ items: [], total: 0, page: 1, pageSize: PAGE_SIZE })
const stats = ref(null)
const error = ref('')
const loading = ref(false)
const filter = reactive({ status: '', departmentId: '', from: '', to: '', page: 1 })

async function load() {
  loading.value = true
  error.value = ''
  try {
    result.value = await planApi.list({
      status: filter.status || undefined,
      departmentId: auth.isAdmin ? filter.departmentId || undefined : undefined,
      from: filter.from ? startOfDayIso(filter.from) : undefined,
      to: filter.to ? endOfDayIso(filter.to) : undefined,
      page: filter.page,
      pageSize: PAGE_SIZE
    })
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    loading.value = false
  }
}

// Dashboard thống kê: phần nhận/phụ trách của tôi và phần tôi đã giao cho người khác.
async function loadStats() {
  try {
    stats.value = await planApi.stats()
  } catch {
    /* lỗi thống kê không chặn danh sách */
  }
}

// IDL không giao kế hoạch nên chỉ hiện nhóm đầu; nhóm chưa có kế hoạch nào thì ẩn cho gọn.
const statGroups = computed(() => {
  if (!stats.value) return []
  const groups = [{ key: 'received', title: t(`plans.statsMain.${auth.role}`), data: stats.value.received }]
  if (auth.role !== 'IDL') groups.push({ key: 'given', title: t('plans.statGivenTitle'), data: stats.value.given })
  return groups.filter((g) => g.data.totalPlans > 0)
})

onMounted(async () => {
  if (auth.canViewDepartments) departments.value = await departmentApi.list() // chỉ Admin
  load()
  loadStats()
})
// Đổi bộ lọc thì về trang 1
watch(() => [filter.status, filter.departmentId, filter.from, filter.to], () => {
  filter.page = 1
  load()
})

const totalPages = () => Math.max(1, Math.ceil(result.value.total / result.value.pageSize))
function go(p) { filter.page = p; load() }
function resetFilter() {
  Object.assign(filter, { status: '', departmentId: '', from: '', to: '', page: 1 })
}

const percent = (p) => (p.totalTasks ? Math.round((p.completedTasks * 100) / p.totalTasks) : 0)
</script>

<template>
  <div class="page-head">
    <div>
      <h1>{{ t('plans.title') }}</h1>
      <div class="page-sub">{{ t(`plans.scope.${auth.role}`) }}</div>
    </div>
    <router-link v-if="auth.canAssignPlans" to="/plans/new" class="btn"><Icon name="plus" :size="16" /> {{ t('plans.newBtn') }}</router-link>
  </div>

  <!-- Dashboard: kế hoạch nhận/phụ trách và kế hoạch đã giao (mỗi nhóm 3 thẻ) -->
  <div v-for="g in statGroups" :key="g.key" class="stats-section">
    <div class="stats-heading">
      <span>{{ g.title }}</span>
      <span v-if="g.data.overduePlans" class="badge badge-red">{{ t('plans.statOverdue') }}: {{ g.data.overduePlans }}</span>
    </div>
    <div class="stats-grid">
      <div class="stat-card">
        <span class="stat-icon"><Icon name="clipboard" :size="20" /></span>
        <div class="stat-body">
          <div class="stat-value">{{ g.data.totalPlans }}</div>
          <div class="stat-label">{{ t('plans.statTotal') }}</div>
          <div class="stat-sub">{{ t('plans.statTasks', { done: g.data.completedTasks, total: g.data.totalTasks }) }}</div>
        </div>
      </div>
      <div class="stat-card stat-done">
        <span class="stat-icon"><Icon name="check" :size="20" /></span>
        <div class="stat-body">
          <div class="stat-value">{{ g.data.completedPlans }}</div>
          <div class="stat-label">{{ t('plans.statCompleted') }}</div>
          <div class="stat-sub">{{ t('plans.statCompletedSub', { pass: g.data.passedPlans, fail: g.data.failedPlans }) }}</div>
        </div>
      </div>
      <div class="stat-card stat-remaining">
        <span class="stat-icon"><Icon name="calendar" :size="20" /></span>
        <div class="stat-body">
          <div class="stat-value">{{ g.data.remainingPlans }}</div>
          <div class="stat-label">{{ t('plans.statRemaining') }}</div>
          <div class="stat-sub">{{ t('plans.statRemainingSub', { doing: g.data.inProgressPlans, waiting: g.data.awaitingEvaluationPlans }) }}</div>
        </div>
      </div>
    </div>
  </div>

  <div class="card">
    <div class="toolbar">
      <select v-model="filter.status">
        <option value="">{{ t('plans.allStatus') }}</option>
        <option v-for="key in PLAN_STATUS_KEYS" :key="key" :value="key">{{ statusLabel(key) }}</option>
      </select>
      <select v-if="auth.isAdmin" v-model="filter.departmentId">
        <option value="">{{ t('common.allDepartments') }}</option>
        <option v-for="d in departments" :key="d.id" :value="d.id">{{ d.name }}</option>
      </select>
      <label class="date-range">
        <span class="muted">{{ t('plans.from') }}</span>
        <input v-model="filter.from" type="date" :max="filter.to || undefined" />
        <span class="muted">{{ t('plans.to') }}</span>
        <input v-model="filter.to" type="date" :min="filter.from || undefined" />
      </label>
      <button v-if="filter.status || filter.departmentId || filter.from || filter.to" class="btn-secondary btn-sm" @click="resetFilter">
        <Icon name="x" :size="14" /> {{ t('plans.clearFilter') }}
      </button>
    </div>
    <div v-if="error" class="alert alert-error">{{ error }}</div>

    <div class="table-wrap">
      <table v-if="result.items.length">
        <thead>
          <tr>
            <th>{{ t('plans.colPlan') }}</th><th>{{ t('plans.colEmployee') }}</th><th>{{ t('common.department') }}</th><th>{{ t('plans.colAssigner') }}</th><th>{{ t('plans.colDeadline') }}</th>
            <th style="width: 190px">{{ t('plans.colProgress') }}</th><th>{{ t('plans.colStatus') }}</th><th>{{ t('plans.colAssigned') }}</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="p in result.items" :key="p.id">
            <td>
              <router-link :to="`/plans/${p.id}`"><strong>{{ p.title }}</strong></router-link>
              <span v-if="p.employeeId === auth.user.id && p.status === 'InProgress'" class="dot-red" :title="t('plans.notDone')" />
            </td>
            <td>{{ p.employeeName }} <span class="muted small mono">{{ p.employeeCode }}</span></td>
            <td>{{ p.departmentName }}</td>
            <td>{{ p.mentorName }}</td>
            <td>
              {{ formatDate(p.deadline) }}
              <span v-if="p.isOverdue" class="badge badge-red" style="margin-left: 4px">{{ t('common.overdue') }}</span>
            </td>
            <td>
              <TaskStrip :total="p.totalTasks" :done="p.completedTasks" :overdue="p.overdueTasks" />
              <div class="small muted" style="margin-top: 6px">
                {{ t('plans.progress', { done: p.completedTasks, total: p.totalTasks }) }}
                <span v-if="p.overdueTasks" class="badge badge-red" style="margin-left: 6px">{{ t('plans.overdueTasks', { n: p.overdueTasks }) }}</span>
              </div>
            </td>
            <td><span class="badge" :class="STATUS_CLASS[p.status]">{{ statusLabel(p.status) }}</span></td>
            <td>{{ formatDate(p.createdAt) }}</td>
          </tr>
        </tbody>
      </table>
      <EmptyState
        v-else-if="!loading"
        icon="clipboard"
        :title="t('plans.emptyTitle')"
        :text="filter.status || filter.departmentId || filter.from || filter.to ? t('plans.emptyFiltered') : auth.canAssignPlans ? t('plans.emptyCanAssign') : t('plans.emptyIdl')"
      />
    </div>

    <div v-if="result.total > result.pageSize" class="pager">
      <span class="muted">{{ t('plans.count', { n: result.total }) }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page <= 1" :aria-label="t('common.prevPage')" @click="go(filter.page - 1)"><Icon name="left" :size="15" /></button>
      <span>{{ filter.page }} / {{ totalPages() }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page >= totalPages()" :aria-label="t('common.nextPage')" @click="go(filter.page + 1)"><Icon name="right" :size="15" /></button>
    </div>
  </div>
</template>
