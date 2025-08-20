<template>
  <section class="panel">
    <h2>회원가입</h2>
    <p class="desc">관리자가 이미 존재하는 경우, 일반 사용자로 가입할 수 있습니다.</p>

    <form class="form" @submit.prevent="onSubmit">
      <label class="field">
        <span class="label">아이디</span>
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
      <button class="submit" type="submit" :disabled="loading">{{ loading ? '가입 중…' : '가입' }}</button>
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

const id = ref('')
const password = ref('')
const confirm = ref('')
const loading = ref(false)
const error = ref('')
const message = ref('')

onMounted(async () => {
  const needs = await auth.checkSetup()
  const admin = await auth.checkAdmin()
  if (needs || !admin) {
    // 초기 설정이 필요하거나 관리자가 없으면 가입 불가 -> 설정 또는 로그인으로 보냄
    router.replace({ name: needs ? 'setup' : 'login' })
  }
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
    await auth.signup({ id: id.value, password: password.value })
    message.value = '가입 완료. 이제 로그인하세요.'
    setTimeout(() => router.replace({ name: 'login' }), 800)
  } catch (e) {
    error.value = auth.error || '가입 실패'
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

