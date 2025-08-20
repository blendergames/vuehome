import { createRouter, createWebHistory } from 'vue-router'

const Home = () => import('../pages/Home.vue')

const routes = [
  { path: '/', name: 'home', component: Home },
  { path: '/:pathMatch(.*)*', redirect: '/' },
]

export default createRouter({
  history: createWebHistory(),
  routes,
})

