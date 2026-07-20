import assert from 'node:assert/strict'
import { existsSync, readFileSync, readdirSync } from 'node:fs'
import { join, relative } from 'node:path'
import { runInNewContext } from 'node:vm'
import { fileURLToPath } from 'node:url'

const frontendRoot = fileURLToPath(new URL('..', import.meta.url))
const publicRoot = join(frontendRoot, 'public')
const distRoot = join(frontendRoot, 'dist')
const migrationFileName = 'pwa-cache-migration-v2.js'

const walkFiles = (directory) =>
  readdirSync(directory, { withFileTypes: true }).flatMap((entry) => {
    const entryPath = join(directory, entry.name)
    return entry.isDirectory() ? walkFiles(entryPath) : [entryPath]
  })

assert.equal(
  existsSync(join(publicRoot, 'stitch')),
  false,
  'frontend/public/stitch must not be shipped as a public asset',
)
assert.equal(existsSync(distRoot), true, 'dist must exist before verifying PWA assets')

const distFiles = walkFiles(distRoot)
const relativeDistFiles = distFiles.map((file) => relative(distRoot, file).replaceAll('\\', '/'))

assert.equal(
  relativeDistFiles.some((file) => file === 'stitch' || file.startsWith('stitch/')),
  false,
  'the production bundle must not contain stitch prototypes',
)

const serviceWorkerSource = readFileSync(join(distRoot, 'sw.js'), 'utf8')
assert.equal(serviceWorkerSource.includes('stitch/'), false, 'the precache manifest must exclude stitch assets')
assert.equal(
  serviceWorkerSource.includes('cdn.tailwindcss.com'),
  false,
  'the service worker must not reference remote executable styling scripts',
)
assert.match(serviceWorkerSource, /poupa-plus-v2/, 'the service worker cache must be versioned')
assert.equal(
  serviceWorkerSource.includes('cleanupOutdatedCaches'),
  false,
  'cache cleanup must be owned by the versioned migration to avoid competing activate listeners',
)
assert.match(
  serviceWorkerSource,
  /pwa-cache-migration-v2\.js/,
  'the service worker must load the cache migration during upgrade',
)

const migrationPath = join(distRoot, migrationFileName)
assert.equal(existsSync(migrationPath), true, 'the cache migration must be emitted in the production bundle')

const activationListeners = []
const deletedCaches = []
const cachedRequests = new Map([
  ['workbox-precache-v2-https://app.example/', [{ url: 'https://app.example/index.html' }]],
  ['legacy-runtime-cache', [{ url: 'https://app.example/stitch/main-dashboard.png' }]],
  ['remote-executable-cache', [{ url: 'https://cdn.tailwindcss.com/?plugins=forms' }]],
  ['poupa-plus-v2-precache-v2-https://app.example/', [{ url: 'https://app.example/index.html' }]],
  ['safe-runtime-cache', [{ url: 'https://app.example/index.html' }]],
])

const cacheStorage = {
  keys: async () => [...cachedRequests.keys()],
  open: async (cacheName) => ({
    keys: async () => cachedRequests.get(cacheName) ?? [],
  }),
  delete: async (cacheName) => {
    deletedCaches.push(cacheName)
    return cachedRequests.delete(cacheName)
  },
}

runInNewContext(readFileSync(migrationPath, 'utf8'), {
  URL,
  caches: cacheStorage,
  self: {
    registration: { scope: 'https://app.example/' },
    addEventListener: (eventName, listener) => {
      if (eventName === 'activate') {
        activationListeners.push(listener)
      }
    },
  },
})

assert.equal(activationListeners.length, 1, 'the cache migration must register one activate listener')

const activationPromises = []
activationListeners[0]({
  waitUntil: (promise) => activationPromises.push(promise),
})
await Promise.all(activationPromises)

assert.deepEqual(
  deletedCaches.sort(),
  ['legacy-runtime-cache', 'remote-executable-cache', 'workbox-precache-v2-https://app.example/'],
  'the upgrade must purge obsolete precaches and runtime caches containing prototypes or remote executable scripts',
)
assert.equal(
  cachedRequests.has('poupa-plus-v2-precache-v2-https://app.example/'),
  true,
  'the upgrade must preserve the current versioned precache',
)
assert.equal(
  cachedRequests.has('safe-runtime-cache'),
  true,
  'the upgrade must preserve unrelated safe runtime caches',
)

console.log('PWA asset and cache-upgrade verification passed.')
