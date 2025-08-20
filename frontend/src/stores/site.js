import { defineStore } from 'pinia'

export const useSiteStore = defineStore('site', {
  state: () => ({
    adminColor: '#22c55e',
    loaded: false,
    error: '',
  }),
  actions: {
    applyTheme() {
      if (typeof document !== 'undefined') {
        document.documentElement.style.setProperty('--admin-accent', this.adminColor)
      }
    },
    async load() {
      try {
        const res = await fetch('/api/site/settings')
        if (res.ok) {
          const data = await res.json()
          if (data.adminColor) this.adminColor = data.adminColor
        }
      } catch (e) {
        this.error = '설정 불러오기 실패'
      } finally {
        this.loaded = true
        this.applyTheme()
      }
    },
    async save({ adminColor }, role = 'user') {
      this.error = ''
      const res = await fetch('/api/site/settings', {
        method: 'PUT',
        headers: {
          'Content-Type': 'application/json',
          'x-role': role,
        },
        body: JSON.stringify({ adminColor }),
      })
      if (!res.ok) {
        this.error = '설정 저장 실패'
        throw new Error(this.error)
      }
      const data = await res.json()
      this.adminColor = data.adminColor
      this.applyTheme()
      return true
    },
  },
})

