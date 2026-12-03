<script setup>
import { ref, onMounted, watch } from 'vue'
import { planApi } from '../api'
import { errorMessage } from '../api/http'
import { useAuthStore } from '../stores/auth'
import { PLAN_STATUS, formatDate } from '../utils/format'

const auth = useAuthStore()
const items = ref([])
const status = ref('')
const error = ref('')
const loading = ref(false)

async function load() {
  loading.value = true
  error.value = ''
  try {
    items.value = await planApi.list({ status: status.value || undefined })
  } catch (e) { error.value = errorMessage(e) } finally { loading.value = false }
}
onMounted(load)
watch(status, load)

const percent = (p) => (p.totalTasks ? Math.round((p.completedTasks * 100) / p.totalTasks) : 0)
</script>

<template>
  <div class="page-head">
    <h1>Kế hoạch đào tạo</h1>
    <router-link v-if="auth.canAssignPlans" to="/plans/new" class="btn" style="padding: 8px 14px; border-radius: 8px; color: #fff">
      + Giao kế hoạch mới
    </router-link>
  </div>

  <div class="card">
    <div class="toolbar">
      <select v-model="status">
        <option value="">Tất cả trạng thái</option>
        <option v-for="(s, key) in PLAN_STATUS" :key="key" :value="key">{{ s.label }}</option>
      </select>
    </div>
    <div v-if="error" class="alert alert-error">{{ error }}</div>

    <div class="table-wrap">
      <table>
        <thead><tr><th>Kế hoạch</th><th>Nhân viên</th><th>Mentor</th><th style="width: 190px">Tiến độ</th><th>Trạng thái</th><th>Ngày giao</th></tr></thead>
        <tbody>
          <tr v-for="p in items" :key="p.id">
            <td><router-link :to="`/plans/${p.id}`"><strong>{{ p.title }}</strong></router-link></td>
            <td>{{ p.employeeName }} <span class="muted small mono">{{ p.employeeCode }}</span></td>
            <td>{{ p.mentorName }}</td>
            <td>
              <div class="progress"><div :style="{ width: percent(p) + '%' }" /></div>
              <div class="small muted" style="margin-top: 4px">
                {{ p.completedTasks }}/{{ p.totalTasks }} hoàn thành
                <span v-if="p.overdueTasks" class="badge badge-red" style="margin-left: 6px">{{ p.overdueTasks }} quá hạn</span>
              </div>
            </td>
            <td><span class="badge" :class="PLAN_STATUS[p.status].cls">{{ PLAN_STATUS[p.status].label }}</span></td>
            <td>{{ formatDate(p.createdAt) }}</td>
          </tr>
          <tr v-if="!loading && !items.length"><td colspan="6" class="empty">Chưa có kế hoạch đào tạo nào.</td></tr>
        </tbody>
      </table>
    </div>
  </div>
</template>
