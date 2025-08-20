import { createRouter, createWebHistory } from 'vue-router'

const Home = () => import('../pages/Home.vue')
const Login = () => import('../pages/Login.vue')
const Setup = () => import('../pages/Setup.vue')
const Sum = () => import('../pages/Sum.vue')

const routes = [
  { path: '/', name: 'home', component: Home },
  { path: '/login', name: 'login', component: Login },
  { path: '/setup', name: 'setup', component: Setup },
  { path: '/sum', name: 'sum', component: Sum },
  { path: '/:pathMatch(.*)*', redirect: '/' },
]

const router = createRouter({
  history: createWebHistory(),
  routes,
})

// 라우트 가드는 Pinia 초기화 이후(main.js)에서 등록합니다.

export default router
