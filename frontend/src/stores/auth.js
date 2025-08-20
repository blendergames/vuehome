import { defineStore } from 'pinia'

export const useAuthStore = defineStore('auth', {
  state: () => ({
    token: typeof localStorage !== 'undefined' ? localStorage.getItem('token') : null,
    user: null,
    loading: false,
    error: '',
  }),
  getters: {
    isAuthenticated: (s) => Boolean(s.token),
  },
  actions: {
    async login({ id, password }) {
      this.error = ''
      this.loading = true
      try {
        const res = await fetch('/api/auth/login', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ id, password }),
        })
        if (!res.ok) {
          const msg = await res.text()
          throw new Error(msg || '로그인 실패')
        }
        const data = await res.json()
        this.token = data.token
        this.user = data.user || null
        if (typeof localStorage !== 'undefined') {
          localStorage.setItem('token', this.token)
        }
      } catch (e) {
        this.error = e?.message || '로그인 중 오류'
        throw e
      } finally {
        this.loading = false
      }
    },
    logout() {
      this.token = null
      this.user = null
      if (typeof localStorage !== 'undefined') {
        localStorage.removeItem('token')
      }
    },
  },
})

