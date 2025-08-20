<template>
  <section class="panel">
    <h2>두 값 덧셈</h2>
    <p class="desc">두 숫자를 입력하고 결과를 백엔드로부터 받아옵니다.</p>

    <form class="form" @submit.prevent="onSubmit">
      <div class="row">
        <label class="field">
          <span class="label">A</span>
          <input type="number" class="input" v-model.number="a" required />
        </label>
        <label class="field">
          <span class="label">B</span>
          <input type="number" class="input" v-model.number="b" required />
        </label>
      </div>
      <button class="submit" type="submit" :disabled="loading">{{ loading ? '계산 중…' : '계산' }}</button>
    </form>

    <p v-if="error" class="error">{{ error }}</p>
    <p v-if="result !== null" class="result">결과: <strong>{{ result }}</strong></p>
  </section>
</template>

<script setup>
import { ref } from 'vue'

const a = ref(0)
const b = ref(0)
const loading = ref(false)
const error = ref('')
const result = ref(null)

const onSubmit = async () => {
  error.value = ''
  result.value = null
  loading.value = true
  try {
    const res = await fetch('/api/math/add', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ a: a.value, b: b.value }),
    })
    if (!res.ok) {
      const txt = await res.text()
      throw new Error(txt || '요청 실패')
    }
    const data = await res.json()
    result.value = data.sum
  } catch (e) {
    error.value = e?.message || '알 수 없는 오류'
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
h2 { margin: 0 0 10px; }
.desc { margin: 0 0 16px; color: var(--muted); }
.form { display: grid; gap: 14px; max-width: 440px; }
.row { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
.field { display: grid; gap: 6px; }
.label { color: #b9b9c0; font-size: 13px; }
.input { background: #0f0f12; color: var(--text); border: 1px solid #1a1a1d; border-radius: 8px; padding: 10px 12px; }
.submit { background: var(--accent); color: #0a1a12; border: none; border-radius: 8px; padding: 10px 14px; font-weight: 700; cursor: pointer; }
.error { margin-top: 10px; color: #ff7b7b; }
.result { margin-top: 10px; }
</style>

