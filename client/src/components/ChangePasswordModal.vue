<script setup>
import { ref, reactive } from 'vue'
import { authApi } from '../api'
import { errorMessage } from '../api/http'
import { t } from '../i18n'
import Modal from './Modal.vue'

const emit = defineEmits(['close'])

const form = reactive({ currentPassword: '', newPassword: '', confirmPassword: '' })
const error = ref('')
const saving = ref(false)
const done = ref(false)

function close() {
  if (!saving.value) emit('close')
}

async function submit() {
  error.value = ''
  if (form.newPassword !== form.confirmPassword) {
    error.value = t('pwd.mismatch')
    return
  }
  if (form.newPassword === form.currentPassword) {
    error.value = t('pwd.same')
    return
  }
  saving.value = true
  try {
    await authApi.changePassword({ currentPassword: form.currentPassword, newPassword: form.newPassword })
    done.value = true
  } catch (e) {
    error.value = errorMessage(e)
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <Modal :title="t('pwd.title')" @close="close">
    <template v-if="done">
      <div class="alert alert-info" role="status">{{ t('pwd.success') }}</div>
      <div class="modal-foot">
        <button type="button" class="btn" @click="close">{{ t('common.close') }}</button>
      </div>
    </template>

    <form v-else @submit.prevent="submit">
      <div v-if="error" class="alert alert-error" role="alert">{{ error }}</div>
      <div class="field">
        <label for="pwd-current">{{ t('pwd.current') }}</label>
        <input id="pwd-current" v-model="form.currentPassword" type="password" autocomplete="current-password" required autofocus />
      </div>
      <div class="field">
        <label for="pwd-new">{{ t('pwd.new') }}</label>
        <input id="pwd-new" v-model="form.newPassword" type="password" autocomplete="new-password" required minlength="6" />
      </div>
      <div class="field">
        <label for="pwd-confirm">{{ t('pwd.confirm') }}</label>
        <input id="pwd-confirm" v-model="form.confirmPassword" type="password" autocomplete="new-password" required minlength="6" />
      </div>
      <div class="modal-foot">
        <button type="button" class="btn-secondary" :disabled="saving" @click="close">{{ t('common.cancel') }}</button>
        <button class="btn" :disabled="saving">{{ saving ? t('common.saving') : t('common.save') }}</button>
      </div>
    </form>
  </Modal>
</template>
