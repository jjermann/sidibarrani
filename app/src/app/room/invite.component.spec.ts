import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { Notices } from '../shared/notices';
import { press } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { InviteComponent } from './invite.component';

describe('InviteComponent', () => {
  let api: RoomApiStub;

  beforeEach(async () => {
    api = createRoomApiStub();
    TestBed.configureTestingModule({ providers: [api.provider] });
    const fixture: ComponentFixture<InviteComponent> = TestBed.createComponent(InviteComponent);
    fixture.componentRef.setInput('code', 'ABC234');
    fixture.componentRef.setInput('isListed', true);
    await fixture.whenStable();
    await press(page.getByRole('button', { name: 'Einladen' }));
  });

  it('should show the link and its code, also where a browser allows neither copying nor sending', async () => {
    await expect.element(page.getByRole('img', { name: 'QR-Code mit dem Link zum Tisch' })).toBeVisible();
    await expect.element(page.getByLabelText('Link zum Tisch')).toMatchTextContent(location.href);
  });

  it('should say so when the link only works on this very device', async () => {
    expect(location.hostname).toBe('localhost');
    await expect.element(page.getByText(/geht nur auf diesem Gerät.*http:\/\/mein-computer\.local/)).toBeVisible();
  });

  it('should copy the link', async () => {
    const copied = vi.spyOn(navigator.clipboard, 'writeText').mockResolvedValue();

    await press(page.getByRole('button', { name: 'Link kopieren' }));

    expect(copied).toHaveBeenCalledWith(location.href);
    await expect.poll(() => TestBed.inject(Notices).current()).toBe('Link kopiert');
  });

  it('should take the table out of the lobby', async () => {
    await press(page.getByRole('switch', { name: 'In der Lobby zeigen' }));

    expect(api.calls).toEqual([['changeListing', 'ABC234', false]]);
  });
});
