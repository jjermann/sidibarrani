// Keeps every file of the game on the device. `pack.mjs` fills in the list, each file with its checksum, and names the version after them.
const OURS = 'sidibarrani-';
const VERSION = `${OURS}__VERSION__`;
const FILES = __FILES__;

// A new version is fetched while the old one is being played. For some minutes after it was published, the browser and the servers of
// GitHub may still hand out an older file, and an old start page would look for a script that is gone. So nothing comes out of the store of
// the browser, and one file that is not the right one stops it all: the old version stays, and the next visit tries again.
self.addEventListener('install', (event) => {
  const requests = Object.entries(FILES).map(([file, integrity]) => new Request(file, { cache: 'no-cache', integrity }));
  event.waitUntil(caches.open(VERSION).then((cache) => cache.addAll(requests)));
});

// `KeptFiles` says when it may take over: never in the middle of a game. The pages of older versions ask for it in the same way.
self.addEventListener('message', () => {
  void self.skipWaiting();
});

// Other apps at the same address have caches of their own. The page that has just fetched everything needs no internet from now on either.
self.addEventListener('activate', (event) => {
  const isOutdated = (name) => name.startsWith(OURS) && name !== VERSION;
  event.waitUntil(
    caches
      .keys()
      .then((names) => Promise.all(names.filter(isOutdated).map((name) => caches.delete(name))))
      .then(() => self.clients.claim()),
  );
});

// What the page asks a server beside its own files does not go through here.
self.addEventListener('fetch', (event) => {
  if (event.request.url.startsWith(self.registration.scope)) {
    event.respondWith(caches.match(event.request, { cacheName: VERSION, ignoreSearch: true }).then((kept) => kept ?? fetch(event.request)));
  }
});
