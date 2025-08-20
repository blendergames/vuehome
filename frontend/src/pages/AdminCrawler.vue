<template>
  <section class="panel">
    <div class="head">
      <h2>크롤러 관리 (관리자)</h2>
      <RouterLink class="link" to="/admin/site-settings">사이트 설정</RouterLink>
    </div>

    <p class="desc">URL 별 크롤 스케줄을 등록하고 실행할 수 있습니다.</p>

    <form class="form" @submit.prevent="onCreate">
      <label class="field">
        <span class="label">URL</span>
        <input v-model.trim="url" class="input" type="url" placeholder="https://example.com" required />
      </label>
      <label class="field">
        <span class="label">크론 표현식</span>
        <input v-model.trim="cron" class="input" type="text" placeholder="*/5 * * * *" required />
      </label>
      <label class="row">
        <input id="enabled" v-model="enabled" type="checkbox" />
        <span class="label" for="enabled">활성화</span>
      </label>
      <button class="submit" type="submit" :disabled="creating">{{ creating ? '생성 중…' : '작업 생성' }}</button>
      <span v-if="error" class="error">{{ error }}</span>
    </form>

    <div class="list" v-if="jobs.length">
      <table>
        <thead>
          <tr>
            <th>ID</th>
            <th>URL</th>
            <th>CRON</th>
            <th>활성</th>
            <th>마지막 실행</th>
            <th>다음 실행</th>
            <th>액션</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="j in jobs" :key="j.id">
            <td>{{ j.id }}</td>
            <td class="mono">{{ j.url }}</td>
            <td class="mono">{{ j.cron }}</td>
            <td>{{ j.enabled ? 'ON' : 'OFF' }}</td>
            <td>{{ dt(j.last_run) }}</td>
            <td>{{ dt(j.next_run) }}</td>
            <td class="actions">
              <button @click="runNow(j.id)" class="btn sm">지금 실행</button>
              <button @click="toggle(j)" class="btn sm alt">{{ j.enabled ? '중지' : '활성' }}</button>
              <button @click="remove(j.id)" class="btn sm danger">삭제</button>
              <RouterLink class="btn sm ghost" :to="{ name: 'admin-crawler-results', query: { jobId: j.id } }">결과</RouterLink>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
    <p v-else class="muted">아직 등록된 작업이 없습니다.</p>
  </section>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useAuthStore } from '../stores/auth'

const auth = useAuthStore()
const jobs = ref([])
const url = ref('')
const cron = ref('*/5 * * * *')
const enabled = ref(true)
const creating = ref(false)
const error = ref('')

const headers = () => ({ 'Content-Type': 'application/json', 'x-role': auth.user?.role || 'user' })

const load = async () => {
  const res = await fetch('/api/crawler/jobs')
  if (res.ok) jobs.value = await res.json()
}

const onCreate = async () => {
  error.value = ''
  creating.value = true
  try {
    const res = await fetch('/api/crawler/jobs', {
      method: 'POST',
      headers: headers(),
      body: JSON.stringify({ url: url.value, cron: cron.value, enabled: enabled.value }),
    })
    if (!res.ok) throw new Error(await res.text())
    url.value = ''
    await load()
  } catch (e) {
    error.value = e?.message || '생성 실패'
  } finally {
    creating.value = false
  }
}

const runNow = async (id) => {
  await fetch(`/api/crawler/jobs/${id}/run`, { method: 'POST', headers: headers() })
  await load()
}

const toggle = async (j) => {
  await fetch(`/api/crawler/jobs/${j.id}`, {
    method: 'PUT',
    headers: headers(),
    body: JSON.stringify({ enabled: !j.enabled }),
  })
  await load()
}

const remove = async (id) => {
  await fetch(`/api/crawler/jobs/${id}`, { method: 'DELETE', headers: headers() })
  await load()
}

const dt = (v) => (v ? new Date(v).toLocaleString() : '-')

onMounted(load)
</script>

<style scoped>
.head { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin: 0 0 10px; }
.link { color: var(--text); text-decoration: none; border: 1px solid #1a1a1d; padding: 6px 10px; border-radius: 8px; background: #0f0f12; }
.desc { margin: 0 0 16px; color: var(--muted); }
.form { display: grid; gap: 10px; grid-template-columns: 1fr 1fr auto; align-items: end; margin-bottom: 16px; }
.field { display: grid; gap: 6px; }
.label { color: #b9b9c0; font-size: 13px; }
.row { display: flex; align-items: center; gap: 8px; }
.input { background: #0f0f12; color: var(--text); border: 1px solid #1a1a1d; border-radius: 8px; padding: 10px 12px; }
.submit, .btn { background: var(--accent); color: #0a1a12; border: none; border-radius: 8px; padding: 10px 14px; font-weight: 700; cursor: pointer; }
.btn.sm { padding: 6px 10px; font-weight: 600; }
.btn.alt { background: #33343a; color: var(--text); }
.btn.ghost { background: transparent; color: var(--text); border: 1px solid #1a1a1d; }
.btn.danger { background: #ef4444; color: #fff; }
.error { color: #ff7b7b; }
.muted { color: var(--muted); }
.list table { width: 100%; border-collapse: collapse; }
.list th, .list td { text-align: left; padding: 8px 6px; border-top: 1px solid #1a1a1d; }
.mono { font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, Liberation Mono, monospace; }
</style>
