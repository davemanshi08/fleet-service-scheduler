// Registers the service worker and refreshes the day's list from the JSON API,
// so the front desk keeps a readable schedule if the connection drops.
(() => {
  if ('serviceWorker' in navigator) {
    navigator.serviceWorker.register('/sw.js').catch(err => console.warn('SW registration failed', err));
  }

  const status = document.getElementById('net-status');
  const show = () => { if (status) status.textContent = navigator.onLine ? '' : 'Offline – showing last saved schedule'; };
  window.addEventListener('online', show);
  window.addEventListener('offline', show);
  show();

  const table = document.getElementById('bookings');
  if (!table) return;

  async function refresh() {
    try {
      const res = await fetch(`/api/bookings/${table.dataset.day}`, { headers: { Accept: 'application/json' } });
      if (!res.ok) return;
      const rows = await res.json();
      document.getElementById('count').textContent = String(rows.length);
    } catch { /* offline: the service worker serves the cached page */ }
  }
  setInterval(refresh, 60_000);
})();
