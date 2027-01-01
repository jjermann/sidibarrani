import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Locator, page } from 'vitest/browser';
import { Notices } from '../shared/notices';
import { press } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { InviteComponent } from './invite.component';

describe('InviteComponent', () => {
  let api: RoomApiStub;

  async function open(isMain: boolean = false): Promise<void> {
    const fixture: ComponentFixture<InviteComponent> = TestBed.createComponent(InviteComponent);
    fixture.componentRef.setInput('code', 'ABC234');
    fixture.componentRef.setInput('isListed', false);
    fixture.componentRef.setInput('isMain', isMain);
    await fixture.whenStable();
    await press(page.getByRole('button', { name: 'Freunde einladen' }));
  }

  /** A browser that can send a link, as phones can, or one that cannot. */
  function stubSharing(share: ((data: ShareData) => Promise<void>) | undefined): void {
    if (share === undefined) {
      Reflect.deleteProperty(navigator, 'share');
    } else {
      Object.defineProperty(navigator, 'share', { value: share, configurable: true });
    }

    onTestFinished(() => {
      Reflect.deleteProperty(navigator, 'share');
    });
  }

  function button(name: string): Locator {
    return page.getByRole('button', { name });
  }

  beforeEach(() => {
    api = createRoomApiStub();
    TestBed.configureTestingModule({ providers: [api.provider] });
  });

  it('should show picture, code and link, also where a browser allows neither copying nor sending', async () => {
    await open();

    await expect.element(page.getByRole('img', { name: 'QR-Code mit dem Link zum Tisch' })).toBeVisible();
    await expect.element(page.getByLabelText('Code vom Tisch')).toMatchTextContent('ABC234');
    await expect.element(page.getByLabelText('Link zum Tisch')).toMatchTextContent(location.href);
  });

  it('should say so when the link only works on this very device', async () => {
    await open();

    expect(location.hostname).toBe('localhost');
    await expect.element(page.getByText(/geht nur auf diesem Gerät.*http:\/\/mein-computer\.local/)).toBeVisible();
  });

  it('should have the link sent first, and offer a copy beside it', async () => {
    const sent: ShareData[] = [];
    stubSharing(async (data) => void sent.push(data));
    await open();

    await press(button('Link senden'));

    expect(sent).toEqual([{ title: 'Sidi Barrani', text: 'Spiel mit mir Sidi Barrani!', url: location.href }]);
    await expect.element(button('Link senden')).toHaveClass('primary');
    await expect.element(button('Link kopieren')).not.toHaveClass('primary');
  });

  it('should have the link copied where a browser cannot send it', async () => {
    const copied = vi.spyOn(navigator.clipboard, 'writeText').mockResolvedValue();
    stubSharing(undefined);
    await open();

    await press(button('Link kopieren'));

    expect(copied).toHaveBeenCalledWith(location.href);
    await expect.element(button('Link kopieren')).toHaveClass('primary');
    expect(button('Link senden').elements()).toEqual([]);
    await expect.poll(() => TestBed.inject(Notices).current()).toBe('Link kopiert');
  });

  it('should show the table on the start page only when somebody wants that', async () => {
    await open();

    await press(page.getByRole('switch', { name: 'Auf der Startseite zeigen' }));

    await expect.element(page.getByText('Wer die App öffnet, kann sich dazusetzen.')).toBeVisible();
    expect(api.calls).toEqual([['changeListing', 'ABC234', true]]);
  });

  it('should take the touch on the whole row, also where it says what the switch means', async () => {
    await open();
    const hint: DOMRect = page.getByText('Wer die App öffnet, kann sich dazusetzen.').element().getBoundingClientRect();

    (document.elementFromPoint(hint.left + 20, hint.bottom - 5) as HTMLElement).click();

    await expect.element(page.getByRole('switch', { name: 'Auf der Startseite zeigen', exact: true })).toBeVisible();
    await expect.poll(() => api.calls).toEqual([['changeListing', 'ABC234', true]]);
  });

  it.each([true, false])('should only be yellow when inviting comes first (%s)', async (isMain) => {
    await open(isMain);

    expect(button('Freunde einladen').element().classList.contains('primary')).toBe(isMain);
  });
});
