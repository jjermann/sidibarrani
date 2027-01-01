// Started from a home screen or in a window of its own: then somebody wants to play, not to read about it. After installing on a computer
// the browser even moves this very page into the window of the app.
const ownWindow = matchMedia('(display-mode: standalone)');
const goToTheTable = () => {
  if (ownWindow.matches || navigator.standalone) location.replace('app/');
};
goToTheTable();
ownWindow.addEventListener('change', goToTheTable);

// Which device is this? An iPad says it is a Mac, but no Mac has a touch screen.
const agent = navigator.userAgent;
const isIPad = /iPad/.test(agent) || (/Macintosh/.test(agent) && navigator.maxTouchPoints > 1);
const device =
  /Android/.test(agent) ? 'android'
  : isIPad || /iPhone|iPod/.test(agent) ? 'ios'
  : /Windows/.test(agent) ? 'windows'
  : /Macintosh/.test(agent) ? 'mac'
  : 'linux';
document.querySelector(`input[value=${device}]`).checked = true;

// "Teilen" has moved with every Safari of late.
if (device === 'ios') {
  const safari = Number(/Version\/(\d+)/.exec(agent)?.[1] ?? 0);
  const where = safari === 0 ? 'other' : isIPad ? 'ipad' : safari >= 27 ? 'safari-27' : safari === 26 ? 'safari-26' : 'safari';
  document.querySelectorAll('[data-case]').forEach((text) => (text.hidden = text.dataset.case !== where));
}

// Chrome, Edge and their relatives say when they could install the app, and open their own question on request. Everywhere else the button
// leads to the steps.
let offer = null;
const offerBox = document.querySelector('.offer');
const done = document.querySelector('.done');
const buttons = document.querySelectorAll('[data-install]');
const way = document.querySelector(`[data-device=${device}]`);
way.querySelector('h3').after(offerBox, done);

const showOffer = (next) => {
  offer = next;
  offerBox.hidden = next === null;
};

addEventListener('beforeinstallprompt', (event) => {
  event.preventDefault();
  showOffer(event);
});

buttons.forEach((button) =>
  button.addEventListener('click', (event) => {
    if (offer !== null) {
      event.preventDefault();
      offer.prompt();
      showOffer(null);
    }
  }),
);

// Fetches the game right away, so that it is complete even if nobody starts it before the train leaves.
addEventListener('appinstalled', () => {
  navigator.serviceWorker?.register('app/sw.js');
  way.querySelectorAll('ol, .aside, .offer p').forEach((step) => step.remove());
  buttons.forEach((button) => {
    button.textContent = 'Spielen';
    button.href = 'app/';
  });
  offer = null;
  offerBox.hidden = false;
  done.textContent = 'Installiert. Das Icon von Sidi Barrani liegt jetzt bei deinen Apps.';
});
