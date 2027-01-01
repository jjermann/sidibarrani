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

// The steps by hand of the own device can be folded away, and only those of the own browser are shown.
const way = document.querySelector(`[data-device=${device}]`);
const offerBox = document.querySelector('.offer');
const installed = document.querySelector('.installed');
const firefoxNote = document.querySelector('.note--firefox');
const done = document.querySelector('.done');
const fold = document.querySelector('.fold');
const buttons = document.querySelectorAll('[data-install]');
way.querySelector('h3').after(offerBox, firefoxNote, done, fold);
way.append(installed);

const chromium = device !== 'ios' && /Chrome\/|Chromium\//.test(agent);
const firefox = device !== 'ios' && device !== 'android' && /Firefox\//.test(agent);
const browser = /Edg\//.test(agent) ? 'edge' : chromium ? 'chrome' : /Safari\//.test(agent) ? 'safari' : null;
const own = way.querySelectorAll('[data-browser]');
if ([...own].some((step) => step.dataset.browser.split(' ').includes(browser))) {
  own.forEach((step) => (step.hidden = !step.dataset.browser.split(' ').includes(browser)));
}

// Firefox on a computer installs nothing, except that on a Mac the steps for Safari still help.
if (firefox) {
  firefoxNote.hidden = false;
  firefoxNote.querySelector('[data-others]').textContent =
    { windows: 'Edge oder Chrome', mac: 'Safari oder Chrome', linux: 'Chrome oder Chromium' }[device];
  if (device !== 'mac') way.querySelectorAll('ol, .aside').forEach((part) => (part.hidden = true));
}

// Chrome, Edge and their relatives say when they could install the app, and open their own question on request. Then that is all there is to
// do. But they say so only after a while, if at all: until then the steps stand there, with a word for those who have the app already.
let offer = null;
const steps = [...way.querySelectorAll('ol, .aside')];

const foldSteps = (folded) => {
  fold.open = false;
  if (folded) fold.append(...steps);
  else installed.before(...steps);
  fold.classList.toggle('fold--used', folded);
};

installed.querySelector('[data-where]').textContent =
  { windows: 'im Startmenü', android: 'auf dem Startbildschirm oder bei deinen Apps' }[device] ?? 'bei deinen Apps';
installed.hidden = !chromium;

addEventListener('beforeinstallprompt', (event) => {
  event.preventDefault();
  offer = event;
  // Somebody who is reading the steps keeps them, where they are on the screen.
  const list = way.querySelector('ol');
  const { top, bottom } = list.getBoundingClientRect();
  const reading = bottom > 0 && top < innerHeight;
  installed.hidden = true;
  offerBox.hidden = false;
  foldSteps(true);
  if (reading) {
    fold.open = true;
    scrollBy({ top: list.getBoundingClientRect().top - top, behavior: 'instant' });
  }
});

buttons.forEach((button) =>
  button.addEventListener('click', async (event) => {
    if (offer === null) return;
    event.preventDefault();
    const asked = offer;
    offer = null;
    const answer = await asked.prompt();
    // Somebody who said no gets the steps, in case they change their mind.
    if (answer?.outcome === 'dismissed') {
      offerBox.hidden = true;
      fold.open = true;
      fold.querySelector('summary').focus();
    }
  }),
);

// Fetches the game right away, so that it is complete even if nobody starts it before the train leaves.
addEventListener('appinstalled', () => {
  navigator.serviceWorker?.register('app/sw.js');
  steps.forEach((step) => step.remove());
  fold.remove();
  installed.hidden = true;
  offerBox.querySelector('p').remove();
  buttons.forEach((button) => {
    button.textContent = 'Spielen';
    button.href = 'app/';
  });
  offer = null;
  offerBox.hidden = false;
  done.textContent = 'Installiert. Das Icon von Sidi Barrani liegt jetzt bei deinen Apps.';
});
