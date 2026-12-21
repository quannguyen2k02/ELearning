<script setup>
import { ref, watch, nextTick, onMounted, onBeforeUnmount } from 'vue'
import { dialogState, settleDialog } from '../composables/dialog'
import { t } from '../i18n'
import Modal from './Modal.vue'

const value = ref('')
const error = ref('')
const inputEl = ref(null)
const okBtn = ref(null)

watch(
  () => dialogState.current,
  async (d) => {
    value.value = d?.kind === 'prompt' ? String(d.defaultValue ?? '') : ''
    error.value = ''
    if (!d) return
    await nextTick()
    if (d.kind === 'prompt') {
      inputEl.value?.focus()
      inputEl.value?.select?.()
    } else {
      okBtn.value?.focus()
    }
  }
)

function cancel() {
  const d = dialogState.current
  if (!d) return
  settleDialog(d.kind === 'prompt' ? null : d.kind === 'alert' ? undefined : false)
}

function accept() {
  const d = dialogState.current
  if (!d) return
  if (d.kind !== 'prompt') return settleDialog(true)

  const text = value.value.trim()
  if (d.required && !text) { error.value = t('dlg.required'); return }
  if (d.minLength && text.length < d.minLength) { error.value = t('dlg.minLength', { n: d.minLength }); return }
  settleDialog(text)
}

function onKey(e) {
  if (e.key === 'Escape' && dialogState.current) { e.stopPropagation(); cancel() }
}
onMounted(() => window.addEventListener('keydown', onKey, true))
onBeforeUnmount(() => window.removeEventListener('keydown', onKey, true))
</script>

<template>
  <Modal
    v-if="dialogState.current"
    :title="dialogState.current.title || (dialogState.current.kind === 'confirm' ? t('dlg.confirmTitle') : dialogState.current.kind === 'alert' ? t('dlg.noticeTitle') : t('dlg.inputTitle'))"
    class="dialog-host"
    @close="cancel"
  >
    <form @submit.prevent="accept">
      <p v-if="dialogState.current.message" class="dialog-message">{{ dialogState.current.message }}</p>

      <div v-if="dialogState.current.kind === 'prompt'" class="field">
        <label v-if="dialogState.current.label" for="dlg-input">{{ dialogState.current.label }}</label>
        <textarea
          v-if="dialogState.current.type === 'textarea'"
          id="dlg-input" ref="inputEl" v-model="value" rows="4"
          :placeholder="dialogState.current.placeholder" :maxlength="dialogState.current.maxLength"
        />
        <input
          v-else
          id="dlg-input" ref="inputEl" v-model="value" :type="dialogState.current.type"
          :placeholder="dialogState.current.placeholder" :maxlength="dialogState.current.maxLength"
          :autocomplete="dialogState.current.type === 'password' ? 'new-password' : 'off'"
        />
        <div v-if="error" class="field-error" role="alert">{{ error }}</div>
      </div>

      <div class="modal-foot">
        <button v-if="dialogState.current.kind !== 'alert'" type="button" class="btn-secondary" @click="cancel">
          {{ dialogState.current.cancelText || t('common.cancel') }}
        </button>
        <button ref="okBtn" :class="dialogState.current.danger ? 'btn-danger' : 'btn'">
          {{ dialogState.current.kind === 'alert'
            ? (dialogState.current.okText || t('common.close'))
            : (dialogState.current.confirmText || t('dlg.ok')) }}
        </button>
      </div>
    </form>
  </Modal>
</template>
