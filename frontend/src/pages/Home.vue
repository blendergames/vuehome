<template>
  <section class="panel">
    <h2>메인 홈</h2>
    <p>프론트엔드가 준비되었습니다. 백엔드는 나중에 연결할게요.</p>

    <div class="cta">
      <button @click="nudge" class="btn">데모 액션</button>
      <span v-if="clicked" class="hint">클릭됨! (로컬 상태만)</span>
      <RouterLink class="btn linkbtn" to="/sum">덧셈 페이지로</RouterLink>
    </div>

    <ul class="checklist">
      <li>라우터: 홈 라우트 구성</li>
      <li>빌드: Vite 스크립트 준비</li>
      <li>연동: API 자리만들기</li>
    </ul>
  </section>
</template>

<script setup>
import { ref } from 'vue'
const clicked = ref(false)
const nudge = () => { clicked.value = true; setTimeout(() => (clicked.value = false), 1200) }
</script>

<style scoped>
h2 { margin: 0 0 10px; }
p { margin: 0 0 16px; color: #b3b3b8; }
.cta { display: flex; align-items: center; gap: 12px; margin-bottom: 16px; }
.btn {
  background: var(--accent);
  color: #0a1a12;
  border: none;
  border-radius: 8px;
  padding: 10px 14px;
  font-weight: 600;
  cursor: pointer;
}
.linkbtn { text-decoration: none; display: inline-block; }
.hint { color: var(--muted); }
.checklist { margin: 0; padding-left: 16px; color: #e2e2e6; }
</style>
