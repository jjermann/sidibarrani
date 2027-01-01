// Keeps every file of the game on the device. `pack.mjs` fills in the list, each file with its checksum, and names the version after them.
const OURS = 'sidibarrani-';
const VERSION = `${OURS}__VERSION__`;
const FILES = __FILES__;

// Whoever saves data is asked before a new version comes: at every start `KeptFiles` notes here that it will ask them. Without a note, or with
// an old one, a new version comes by itself. The first version could not ask, and a page that no longer starts waits for its repair.
const ASKS = `${OURS}asks`;
const NOTE_COUNTS_FOR_MS = 30 * 24 * 60 * 60 * 1000;
const hasToBeAsked = async () => {
  const note = await caches.match('note', { cacheName: ASKS });

  return self.registration.active !== null && note !== undefined && Date.now() - Number(await note.text()) < NOTE_COUNTS_FOR_MS;
};

// A new version is fetched while the old one is being played. For some minutes after it was published, the browser and the servers of
// GitHub may still hand out an older file, and an old start page would look for a script that is gone. So nothing comes out of the store of
// the browser, and one file that is not the right one stops it all: the old version stays, and the next visit tries again.
const fetchAll = async () => {
  if (await hasToBeAsked()) {
    throw new Error('Nobody has asked for this version yet.');
  }

  const requests = Object.entries(FILES).map(([file, integrity]) => new Request(file, { cache: 'no-cache', integrity }));
  await (await caches.open(VERSION)).addAll(requests);
};
self.addEventListener('install', (event) => event.waitUntil(fetchAll()));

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

self.addEventListener('fetch', (event) => {
  event.respondWith(caches.match(event.request, { cacheName: VERSION, ignoreSearch: true }).then((kept) => kept ?? fetch(event.request)));
});
