import { ref } from 'vue'
import { defineStore } from 'pinia'

export type ToastColor = 'success' | 'error' | 'info' | 'warning'

export const useUiStore = defineStore('ui', () => {
  const snackbarOpen = ref(false)
  const snackbarText = ref('')
  const snackbarColor = ref<ToastColor>('info')

  function notify(message: string, color: ToastColor = 'info') {
    snackbarText.value = message
    snackbarColor.value = color
    snackbarOpen.value = true
  }

  return {
    snackbarOpen,
    snackbarText,
    snackbarColor,
    notify,
  }
})
