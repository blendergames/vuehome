import { createApp } from 'vue'
import { createPinia } from 'pinia'
import App from './App.vue'
import router from './router'
import { useAuthStore } from './stores/auth'

const app = createApp(App)
const pinia = createPinia()

app.use(pinia)
app.use(router)

// 전역 라우터 가드: Pinia 사용
router.beforeEach(async (to) => {
  const auth = useAuthStore()
  // 초기 설정 필요 여부 우선 확인
  const needs = await auth.checkSetup()
  if (needs && to.name !== 'setup') {
    return { name: 'setup' }
  }
  if (!needs) {
    if (!auth.isAuthenticated && to.name !== 'login') {
      return { name: 'login', query: { redirect: to.fullPath } }
    }
    if (auth.isAuthenticated && (to.name === 'login' || to.name === 'setup')) {
      return { name: 'home' }
    }
  }
})

app.mount('#app')
