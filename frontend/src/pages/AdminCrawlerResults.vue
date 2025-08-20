<template>
  <section class="panel">
    <div class="head">
      <h2>크롤 결과 (관리자)</h2>
      <RouterLink class="link" to="/admin/crawler">크롤러 관리</RouterLink>
    </div>

    <div class="controls">
      <label>페이지 크기
        <select v-model.number="pageSize" @change="onChangeSize">
          <option v-for="s in sizes" :key="s" :value="s">{{ s }}</option>
        </select>
      </label>
    </div>

    <div class="list">
      <table>
        <thead>
          <tr>
            <th>ID</th>
            <th>시간</th>
            <th>URL</th>
            <th>보기</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="it in items" :key="it.id" :class="{ active: it.id === selectedId }">
            <td>{{ it.id }}</td>
            <td>{{ dt(it.fetched_at) }}</td>
            <td class="mono">{{ it.url }}</td>
            <td><button class="btn sm" @click="open(it.id)">보기</button></td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="pager" v-if="total > 0">
      <button class="btn sm" :disabled="page === 1" @click="go(page - 1)">이전</button>
      <span>{{ page }} / {{ totalPages }}</span>
      <button class="btn sm" :disabled="page >= totalPages" @click="go(page + 1)">다음</button>
    </div>

    <div class="viewer" v-if="content">
      <h3>결과 본문</h3>
      <pre class="code">{{ content }}</pre>
    </div>
  </section>
</template>

<script setup>
import { ref, computed, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'

const route = useRoute()
const router = useRouter()

const jobId = computed(() => Number(route.query.jobId || 0) || null)
const items = ref([])
const page = ref(Number(route.query.page || 1))
const sizes = [100, 500, 1000, 5000, 10000]
const pageSize = ref(Number(route.query.pageSize || 100))
const total = ref(0)
const content = ref('')
const selectedId = ref(null)

const totalPages = computed(() => Math.max(1, Math.ceil(total.value / pageSize.value)))
const dt = (v) => (v ? new Date(v).toLocaleString() : '-')

const load = async () => {
  const q = new URLSearchParams()
  if (jobId.value) q.set('jobId', String(jobId.value))
  q.set('page', String(page.value))
  q.set('pageSize', String(pageSize.value))
  const res = await fetch(`/api/crawler/results?${q.toString()}`)
  if (res.ok) {
    const data = await res.json()
    items.value = data.items
    total.value = data.total
  }
}

const open = async (id) => {
  selectedId.value = id
  const res = await fetch(`/api/crawler/results/${id}`)
  if (res.ok) {
    const data = await res.json()
    content.value = data.content
  }
}

const go = (p) => {
  page.value = Math.min(Math.max(1, p), totalPages.value)
}

const onChangeSize = () => {
  page.value = 1
}

watch([page, pageSize, jobId], async () => {
  await load()
  router.replace({ query: { jobId: jobId.value || undefined, page: page.value, pageSize: pageSize.value } })
})

onMounted(load)
</script>

<style scoped>
.head { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin: 0 0 10px; }
.link { color: var(--text); text-decoration: none; border: 1px solid #1a1a1d; padding: 6px 10px; border-radius: 8px; background: #0f0f12; }
.controls { margin-bottom: 10px; }
.list table { width: 100%; border-collapse: collapse; }
.list th, .list td { text-align: left; padding: 8px 6px; border-top: 1px solid #1a1a1d; }
.mono { font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, Liberation Mono, monospace; }
.btn { background: var(--accent); color: #0a1a12; border: none; border-radius: 8px; padding: 8px 12px; font-weight: 700; cursor: pointer; }
.btn.sm { padding: 6px 10px; font-weight: 600; }
.pager { display: flex; align-items: center; gap: 10px; margin: 10px 0; }
.viewer { margin-top: 12px; }
.code { white-space: pre-wrap; word-break: break-word; background: #0f0f12; padding: 12px; border-radius: 8px; border: 1px solid #1a1a1d; max-height: 50vh; overflow: auto; }
.active { background: rgba(255,255,255,0.03); }
</style>

