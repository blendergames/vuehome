import { createRouter, createWebHistory } from 'vue-router'

const Home = () => import('../pages/Home.vue')
const Login = () => import('../pages/Login.vue')
const Setup = () => import('../pages/Setup.vue')
const Signup = () => import('../pages/Signup.vue')
const Sum = () => import('../pages/Sum.vue')
const AdminSiteSettings = () => import('../pages/AdminSiteSettings.vue')
const AdminCrawler = () => import('../pages/AdminCrawler.vue')
const AdminCrawlerResults = () => import('../pages/AdminCrawlerResults.vue')

const routes = [
  { path: '/', name: 'home', component: Home },
  { path: '/login', name: 'login', component: Login },
  { path: '/setup', name: 'setup', component: Setup },
  { path: '/signup', name: 'signup', component: Signup },
  { path: '/sum', name: 'sum', component: Sum },
  { path: '/admin/site-settings', name: 'admin-site-settings', component: AdminSiteSettings },
  { path: '/admin/crawler', name: 'admin-crawler', component: AdminCrawler },
  { path: '/admin/crawler/results', name: 'admin-crawler-results', component: AdminCrawlerResults },
  { path: '/:pathMatch(.*)*', redirect: '/' },
]

const router = createRouter({
  history: createWebHistory(),
  routes,
})

// 라우트 가드는 Pinia 초기화 이후(main.js)에서 등록합니다.

export default router
