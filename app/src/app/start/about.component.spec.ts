import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { createExampleDeck } from '../testing/example-factories';
import { press } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { AboutComponent } from './about.component';

const ORIGIN: string = 'Nach einem Kartenspiel aus Hasle. Fotos: © British Museum (1896, https://www.britishmuseum.org/collection/P_1896).';
const LICENCE: string = 'CC BY-NC-SA 4.0 (https://creativecommons.org/licenses/by-nc-sa/4.0/deed.de), wie die Fotos.';

describe('AboutComponent', () => {
  afterEach(() => {
    localStorage.clear();
  });

  it('should say whose work each deck is, and lead to it', async () => {
    const decks = [createExampleDeck(), createExampleDeck({ key: 'swiss', name: 'Schweizer', origin: ORIGIN, licence: LICENCE })];
    TestBed.configureTestingModule({ providers: [createRoomApiStub([], decks).provider] });
    const fixture: ComponentFixture<AboutComponent> = TestBed.createComponent(AboutComponent);

    await press(page.getByText('Über'));

    await expect.element(page.getByText('Französische Jasskarten')).toBeVisible();
    expect((fixture.nativeElement as HTMLElement).innerText).toContain(
      'Nach einem Kartenspiel aus Hasle. Fotos: © British Museum (1896, britishmuseum.org). CC BY-NC-SA 4.0 (creativecommons.org), wie die Fotos.',
    );
    await expect
      .element(page.getByRole('link', { name: 'britishmuseum.org' }))
      .toHaveAttribute('href', 'https://www.britishmuseum.org/collection/P_1896');
    await expect
      .element(page.getByRole('link', { name: 'creativecommons.org' }))
      .toHaveAttribute('href', 'https://creativecommons.org/licenses/by-nc-sa/4.0/deed.de');
  });
});
