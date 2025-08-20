<template>
  <section class="panel">
    <h2>관리자 초기 설정</h2>
    <p class="desc">처음 실행인 경우, 관리자 계정을 생성하세요.</p>

    <form class="form" @submit.prevent="onSubmit">
      <label class="field">
        <span class="label">관리자 ID</span>
        <input v-model.trim="id" class="input" type="text" required />
      </label>
      <label class="field">
        <span class="label">비밀번호</span>
        <input v-model="password" class="input" type="password" required />
      </label>
      <label class="field">
        <span class="label">비밀번호 확인</span>
        <input v-model="confirm" class="input" type="password" required />
      </label>
      <button class="submit" type="submit" :disabled="loading">{{ loading ? '저장 중…' : '관리자 생성' }}</button>
    </form>

    <p v-if="message" class="message">{{ message }}</p>
    <p v-if="error" class="error">{{ error }}</p>
  </section>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const auth = useAuthStore()
const router = useRouter()

const id = ref('admin')
const password = ref('')
const confirm = ref('')
const loading = ref(false)
const error = ref('')
const message = ref('')

onMounted(async () => {
  const needs = await auth.checkSetup()
  if (!needs) router.replace({ name: 'login' })
})

const onSubmit = async () => {
  error.value = ''
  message.value = ''
  if (!id.value || !password.value || !confirm.value) {
    error.value = '모든 항목을 입력하세요'
    return
  }
  if (password.value !== confirm.value) {
    error.value = '비밀번호가 일치하지 않습니다'
    return
  }
  loading.value = true
  try {
    await auth.adminSetup({ id: id.value, password: password.value })
    message.value = '관리자 생성 완료. 이제 로그인해 주세요.'
    setTimeout(() => router.replace({ name: 'login' }), 800)
  } catch (e) {
    error.value = auth.error || '설정 실패'
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
h2 { margin: 0 0 10px; }
.desc { margin: 0 0 16px; color: var(--muted); }
.form { display: grid; gap: 14px; max-width: 360px; }
.field { display: grid; gap: 6px; }
.label { color: #b9b9c0; font-size: 13px; }
.input { background: #0f0f12; color: var(--text); border: 1px solid #1a1a1d; border-radius: 8px; padding: 10px 12px; }
.submit { background: var(--accent); color: #0a1a12; border: none; border-radius: 8px; padding: 10px 14px; font-weight: 700; cursor: pointer; }
.message { margin-top: 8px; color: #bdbdc7; }
.error { margin-top: 8px; color: #ff7b7b; }
</style>

