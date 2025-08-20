<template>
  <section class="panel">
    <div class="head">
      <h2>사이트 설정 (관리자)</h2>
      <RouterLink class="link" to="/admin/crawler">크롤러 관리</RouterLink>
    </div>
    <p class="desc">관리자 식별 색상을 선택하세요. 상단 얇은 라인에 적용됩니다.</p>

    <div class="swatches">
      <button
        v-for="c in presets"
        :key="c"
        :style="{ background: c }"
        class="swatch"
        :aria-label="`색상 ${c}`"
        @click="pick(c)"
      />
    </div>

    <form class="form" @submit.prevent="onSave">
      <label class="field">
        <span class="label">HEX 색상 입력</span>
        <input v-model.trim="color" class="input" placeholder="#22c55e" />
      </label>
      <div class="preview" :style="{ background: colorValid ? color : '#0000' }" />
      <button class="submit" type="submit" :disabled="saving || !colorValid">{{ saving ? '저장 중…' : '저장' }}</button>
      <span v-if="!colorValid" class="error">유효한 HEX 색상(#RRGGBB)을 입력하세요</span>
    </form>

    <p v-if="message" class="message">{{ message }}</p>
    <p v-if="error" class="error">{{ error }}</p>
  </section>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useAuthStore } from '../stores/auth'
import { useSiteStore } from '../stores/site'

const auth = useAuthStore()
const site = useSiteStore()
const presets = ['#22c55e', '#3b82f6', '#a855f7', '#f59e0b', '#ef4444']
const color = ref(site.adminColor)
const saving = ref(false)
const error = ref('')
const message = ref('')

const colorValid = computed(() => /^#([0-9a-fA-F]{6})$/.test(color.value))

onMounted(async () => {
  if (!site.loaded) await site.load()
  color.value = site.adminColor
})

const pick = (c) => { color.value = c }

const onSave = async () => {
  if (!colorValid.value) return
  error.value = ''
  message.value = ''
  saving.value = true
  try {
    await site.save({ adminColor: color.value }, auth.user?.role || 'user')
    message.value = '저장되었습니다.'
  } catch (e) {
    error.value = site.error || '저장 실패'
  } finally {
    saving.value = false
  }
}
</script>

<style scoped>
h2 { margin: 0; }
.head { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin: 0 0 10px; }
.link { color: var(--text); text-decoration: none; border: 1px solid #1a1a1d; padding: 6px 10px; border-radius: 8px; background: #0f0f12; }
.desc { margin: 0 0 16px; color: var(--muted); }
.swatches { display: flex; gap: 10px; margin-bottom: 14px; }
.swatch { width: 28px; height: 28px; border-radius: 6px; border: 1px solid #1a1a1d; cursor: pointer; }
.form { display: grid; gap: 12px; max-width: 400px; }
.field { display: grid; gap: 6px; }
.label { color: #b9b9c0; font-size: 13px; }
.input { background: #0f0f12; color: var(--text); border: 1px solid #1a1a1d; border-radius: 8px; padding: 10px 12px; }
.preview { height: 6px; border-radius: 3px; border: 1px solid #1a1a1d; }
.submit { background: var(--accent); color: #0a1a12; border: none; border-radius: 8px; padding: 10px 14px; font-weight: 700; cursor: pointer; width: max-content; }
.message { margin-top: 8px; color: #bdbdc7; }
.error { margin-top: 8px; color: #ff7b7b; }
</style>
