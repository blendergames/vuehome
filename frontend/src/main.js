import { createApp } from 'vue'
import { createPinia } from 'pinia'
import App from './App.vue'
import router from './router'
import { useAuthStore } from './stores/auth'
import { useSiteStore } from './stores/site'

const app = createApp(App)
const pinia = createPinia()

app.use(pinia)
app.use(router)

// 전역 라우터 가드: Pinia 사용
router.beforeEach(async (to) => {
  const auth = useAuthStore()
  const site = useSiteStore()
  if (!site.loaded) site.load()
  // 초기 설정 필요 여부 우선 확인
  const needs = await auth.checkSetup()
  if (needs && to.name !== 'setup') {
    return { name: 'setup' }
  }
  if (!needs) {
    // 관리자 전용 라우트 보호
    if (to.path.startsWith('/admin') && auth.user?.role !== 'admin') {
      return { name: 'home' }
    }
    if (!auth.isAuthenticated && !(to.name === 'login' || to.name === 'signup')) {
      return { name: 'login', query: { redirect: to.fullPath } }
    }
    if (auth.isAuthenticated && (to.name === 'login' || to.name === 'setup' || to.name === 'signup')) {
      return { name: 'home' }
    }
  }
})

app.mount('#app')
