(() => {
  const currentPrecachePrefix = 'poupa-plus-v2-precache-'

  const isObsoletePrecache = (cacheName) =>
    cacheName.includes('-precache-') &&
    cacheName.includes(self.registration.scope) &&
    !cacheName.startsWith(currentPrecachePrefix)

  const isUnsafeCachedRequest = (request) => {
    try {
      const url = new URL(request.url)

      return (
        url.pathname === '/stitch' ||
        url.pathname.startsWith('/stitch/') ||
        url.hostname === 'cdn.tailwindcss.com'
      )
    } catch {
      return false
    }
  }

  const purgeObsoleteOrUnsafeCaches = async () => {
    const cacheNames = await caches.keys()

    await Promise.all(
      cacheNames.map(async (cacheName) => {
        if (isObsoletePrecache(cacheName)) {
          await caches.delete(cacheName)
          return
        }

        const cache = await caches.open(cacheName)
        const requests = await cache.keys()

        if (requests.some(isUnsafeCachedRequest)) {
          await caches.delete(cacheName)
        }
      }),
    )
  }

  self.addEventListener('activate', (event) => {
    event.waitUntil(purgeObsoleteOrUnsafeCaches())
  })
})()
