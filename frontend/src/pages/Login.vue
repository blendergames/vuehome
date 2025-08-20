<template>
  <section class="panel">
    <h2>로그인</h2>
    <p class="desc">백엔드는 추후 연동 예정입니다.</p>

    <form @submit.prevent="onSubmit" class="form">
      <label class="field">
        <span class="label">ID</span>
        <input
          v-model.trim="id"
          class="input"
          type="text"
          name="id"
          placeholder="아이디를 입력하세요"
          autocomplete="username"
          required
        />
      </label>

      <label class="field">
        <span class="label">Password</span>
        <div class="password-wrap">
          <input
            v-model="password"
            :type="show ? 'text' : 'password'"
            class="input"
            name="password"
            placeholder="비밀번호를 입력하세요"
            autocomplete="current-password"
            required
          />
          <button type="button" class="toggle" @click="show = !show">{{ show ? '숨기기' : '표시' }}</button>
        </div>
      </label>

      <button class="submit" type="submit" :disabled="!valid || submitting">
        {{ submitting ? '확인 중…' : '로그인' }}
      </button>

      <p v-if="message" class="message">{{ message }}</p>
      <p v-if="adminExists" class="signup">
        아직 계정이 없나요?
        <RouterLink to="/signup">회원가입</RouterLink>
      </p>
    </form>
  </section>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useAuthStore } from '../stores/auth'

const id = ref('')
const password = ref('')
const show = ref(false)
const submitting = ref(false)
const message = ref('')
const adminExists = ref(false)
const auth = useAuthStore()
const router = useRouter()
const route = useRoute()

const valid = computed(() => id.value.trim().length > 0 && password.value.length > 0)

const onSubmit = async () => {
  if (!valid.value) return
  submitting.value = true
  message.value = ''
  try {
    await auth.login({ id: id.value, password: password.value })
    const redirect = (route.query.redirect || '/')
    router.replace(String(redirect))
  } catch (e) {
    message.value = auth.error || '로그인 실패'
  } finally {
    submitting.value = false
  }
}

onMounted(async () => {
  adminExists.value = await auth.checkAdmin()
})
</script>

<style scoped>
h2 { margin: 0 0 10px; }
.desc { margin: 0 0 16px; color: var(--muted); }
.form { display: grid; gap: 14px; max-width: 360px; }
.field { display: grid; gap: 6px; }
.label { color: #b9b9c0; font-size: 13px; }
.input {
  background: #0f0f12;
  color: var(--text);
  border: 1px solid #1a1a1d;
  border-radius: 8px;
  padding: 10px 12px;
  outline: none;
}
.input:focus { border-color: #2a2a2f; box-shadow: 0 0 0 3px rgba(255,255,255,0.03); }
.password-wrap { position: relative; display: grid; }
.toggle {
  position: absolute;
  right: 8px;
  top: 50%;
  transform: translateY(-50%);
  background: transparent;
  color: var(--muted);
  border: none;
  padding: 4px 6px;
  cursor: pointer;
}
.submit {
  background: var(--accent);
  color: #0a1a12;
  border: none;
  border-radius: 8px;
  padding: 10px 14px;
  font-weight: 700;
  cursor: pointer;
}
.submit:disabled { opacity: 0.6; cursor: not-allowed; }
.message { margin: 6px 0 0; color: #bdbdc7; font-size: 14px; }
.signup { margin: 8px 0 0; font-size: 14px; }
</style>
