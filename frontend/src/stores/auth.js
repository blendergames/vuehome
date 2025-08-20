import { defineStore } from 'pinia'

export const useAuthStore = defineStore('auth', {
  state: () => ({
    token: typeof localStorage !== 'undefined' ? localStorage.getItem('token') : null,
    user: null,
    loading: false,
    error: '',
    needsSetup: null, // null: unknown, boolean after check
    adminExists: null,
  }),
  getters: {
    isAuthenticated: (s) => Boolean(s.token),
  },
  actions: {
    async checkSetup() {
      if (this.needsSetup !== null) return this.needsSetup
      try {
        const res = await fetch('/api/auth/setup-needed')
        if (!res.ok) throw new Error('setup check failed')
        const data = await res.json()
        this.needsSetup = Boolean(data.setup)
      } catch {
        this.needsSetup = false
      }
      return this.needsSetup
    },
    async checkAdmin() {
      if (this.adminExists !== null) return this.adminExists
      try {
        const res = await fetch('/api/auth/admin-exists')
        if (!res.ok) throw new Error('admin check failed')
        const data = await res.json()
        this.adminExists = Boolean(data.admin)
      } catch {
        this.adminExists = false
      }
      return this.adminExists
    },
    async signup({ id, password }) {
      this.error = ''
      const res = await fetch('/api/auth/signup', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ id, password }),
      })
      if (!res.ok) {
        const msg = await res.text()
        this.error = msg || '가입 실패'
        throw new Error(this.error)
      }
      return true
    },
    async adminSetup({ id, password }) {
      this.error = ''
      const res = await fetch('/api/auth/admin-setup', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ id, password }),
      })
      if (!res.ok) {
        const msg = await res.text()
        this.error = msg || '설정 실패'
        throw new Error(this.error)
      }
      this.needsSetup = false
      return true
    },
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
