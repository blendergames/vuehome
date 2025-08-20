<template>
  <div class="app">
    <header class="header">
      <h1 class="logo">VueHome</h1>
      <nav class="nav">
        <RouterLink to="/">홈</RouterLink>
      </nav>
    </header>

    <main class="main">
      <RouterView />
    </main>

    <footer class="footer">
      <small>© {{ year }} VueHome</small>
    </footer>
  </div>
  </template>

<script setup>
const year = new Date().getFullYear()
</script>

<style>
:root {
  /* Modern neutral dark theme (no blue cast) */
  --bg: #0b0b0f;
  --panel: #111113;
  --text: #e6e6e7;
  --muted: #a1a1aa;
  --accent: #22c55e; /* keep fresh green accent */
}
* { box-sizing: border-box; }
html, body, #app { height: 100%; margin: 0; }
body { background: var(--bg); color: var(--text); font-family: system-ui, -apple-system, Segoe UI, Roboto, Noto Sans, Ubuntu, Cantarell, Helvetica Neue, Arial, Apple Color Emoji, Segoe UI Emoji, Segoe UI Symbol; }
.app { display: grid; grid-template-rows: auto 1fr auto; min-height: 100%; }
.header { display: flex; align-items: center; justify-content: space-between; padding: 12px 20px; background: #0e0e10; border-bottom: 1px solid #1a1a1d; position: sticky; top: 0; }
.logo { margin: 0; font-size: 18px; letter-spacing: 0.5px; }
.nav a { color: var(--text); text-decoration: none; margin-left: 16px; opacity: 0.9; }
.nav a.router-link-active { color: var(--accent); }
.main { padding: 20px; }
.footer { padding: 14px 20px; color: var(--muted); border-top: 1px solid #1a1a1d; background: #0e0e10; }
.panel {
  background: var(--panel);
  border: 1px solid #1a1a1d;
  border-radius: 10px;
  padding: 20px;
  box-shadow: 0 8px 20px rgba(0,0,0,0.25), inset 0 1px rgba(255,255,255,0.05);
}
</style>
