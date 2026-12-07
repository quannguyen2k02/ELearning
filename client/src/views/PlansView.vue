<script setup>
import { ref, reactive, onMounted, watch } from 'vue'
import { planApi, departmentApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
<<<<<<< HEAD
import { PLAN_STATUS, endOfDayIso, formatDate, startOfDayIso } from '../utils/format'
import Icon from '../components/Icon.vue'
import EmptyState from '../components/EmptyState.vue'
import TaskStrip from '../components/TaskStrip.vue'
=======
import { PLAN_STATUS_KEYS, STATUS_CLASS, statusLabel, endOfDayIso, formatDate, startOfDayIso } from '../utils/format'
import { t } from '../i18n'
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94

const PAGE_SIZE = 10
const auth = useAuthStore()

const departments = ref([])
const result = ref({ items: [], total: 0, page: 1, pageSize: PAGE_SIZE })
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

onMounted(async () => {
  if (auth.canViewDepartments) departments.value = await departmentApi.list() // chỉ Admin
  load()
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
<<<<<<< HEAD
      <h1>Kế hoạch đào tạo</h1>
      <div class="page-sub">{{ scopeText[auth.role] }}</div>
    </div>
    <router-link v-if="auth.canAssignPlans" to="/plans/new" class="btn"><Icon name="plus" :size="16" /> Giao kế hoạch mới</router-link>
=======
      <h1>{{ t('plans.title') }}</h1>
      <div class="muted small">{{ t(`plans.scope.${auth.role}`) }}</div>
    </div>
    <router-link v-if="auth.canAssignPlans" to="/plans/new" class="btn" style="padding: 8px 14px; border-radius: 8px; color: #fff">
      {{ t('plans.new') }}
    </router-link>
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94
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
<<<<<<< HEAD
      <label class="date-range">
        <span class="muted">Ngày giao từ</span>
        <input v-model="filter.from" type="date" :max="filter.to || undefined" />
        <span class="muted">đến</span>
        <input v-model="filter.to" type="date" :min="filter.from || undefined" />
      </label>
      <button v-if="filter.status || filter.departmentId || filter.from || filter.to" class="btn-secondary btn-sm" @click="resetFilter">
        <Icon name="x" :size="14" /> Xóa lọc
      </button>
=======
      <label style="margin: 0; display: flex; align-items: center; gap: 6px; font-weight: 400">
        {{ t('plans.from') }} <input v-model="filter.from" type="date" :max="filter.to || undefined" />
      </label>
      <label style="margin: 0; display: flex; align-items: center; gap: 6px; font-weight: 400">
        {{ t('plans.to') }} <input v-model="filter.to" type="date" :min="filter.from || undefined" />
      </label>
      <button class="btn-secondary btn-sm" @click="resetFilter">{{ t('plans.clearFilter') }}</button>
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94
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
<<<<<<< HEAD
              <TaskStrip :total="p.totalTasks" :done="p.completedTasks" :overdue="p.overdueTasks" />
              <div class="small muted" style="margin-top: 6px">
                {{ p.completedTasks }}/{{ p.totalTasks }} hoàn thành
                <span v-if="p.overdueTasks" class="badge badge-red" style="margin-left: 6px">{{ p.overdueTasks }} quá hạn</span>
=======
              <div class="progress"><div :style="{ width: percent(p) + '%' }" /></div>
              <div class="small muted" style="margin-top: 4px">
                {{ t('plans.progress', { done: p.completedTasks, total: p.totalTasks }) }}
                <span v-if="p.overdueTasks" class="badge badge-red" style="margin-left: 6px">{{ t('plans.overdueTasks', { n: p.overdueTasks }) }}</span>
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94
              </div>
            </td>
            <td><span class="badge" :class="STATUS_CLASS[p.status]">{{ statusLabel(p.status) }}</span></td>
            <td>{{ formatDate(p.createdAt) }}</td>
          </tr>
<<<<<<< HEAD
=======
          <tr v-if="!loading && !result.items.length"><td colspan="8" class="empty">{{ t('plans.empty') }}</td></tr>
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94
        </tbody>
      </table>
      <EmptyState
        v-else-if="!loading"
        icon="clipboard"
        title="Chưa có kế hoạch đào tạo"
        :text="filter.status || filter.departmentId || filter.from || filter.to ? 'Thử bỏ bớt bộ lọc.' : auth.canAssignPlans ? 'Bấm Giao kế hoạch mới để giao kế hoạch đầu tiên.' : 'Khi được giao kế hoạch, bạn sẽ thấy ở đây.'"
      />
    </div>

<<<<<<< HEAD
    <div v-if="result.total > result.pageSize" class="pager">
      <span class="muted">{{ result.total }} kế hoạch</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page <= 1" aria-label="Trang trước" @click="go(filter.page - 1)"><Icon name="left" :size="15" /></button>
      <span>{{ filter.page }} / {{ totalPages() }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page >= totalPages()" aria-label="Trang sau" @click="go(filter.page + 1)"><Icon name="right" :size="15" /></button>
=======
    <div class="pager">
      <span class="muted">{{ t('plans.count', { n: result.total }) }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page <= 1" @click="go(filter.page - 1)">{{ t('common.prev') }}</button>
      <span>{{ filter.page }} / {{ totalPages() }}</span>
      <button class="btn-secondary btn-sm" :disabled="filter.page >= totalPages()" @click="go(filter.page + 1)">{{ t('common.next') }}</button>
>>>>>>> 32ef4d97526906b61744622fab65f5a7d2282a94
    </div>
  </div>
</template>
