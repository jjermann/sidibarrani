import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page, userEvent } from 'vitest/browser';
import { Me } from '../shared/me';
import { press } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { PaceEditorComponent } from './pace-editor.component';

describe('PaceEditorComponent', () => {
  let api: RoomApiStub;

  beforeEach(async () => {
    api = createRoomApiStub();
    TestBed.configureTestingModule({ providers: [api.provider] });
    const fixture: ComponentFixture<PaceEditorComponent> = TestBed.createComponent(PaceEditorComponent);
    fixture.componentRef.setInput('code', 'ABC234');
    fixture.componentRef.setInput('pace', { speed: 'Slow', clearByHand: true });
    await fixture.whenStable();
  });

  afterEach(() => {
    localStorage.removeItem('sidibarrani.pace');
  });

  it('should change the speed of the table and remember it for the next one', async () => {
    const speed = page.getByRole('combobox', { name: 'Tempo' });
    await expect.element(speed).toHaveValue('Slow');

    await userEvent.selectOptions(speed, 'schnell');

    await expect.poll(() => api.calls).toEqual([['changePace', 'ABC234', { speed: 'Fast', clearByHand: true }]]);
    expect(TestBed.inject(Me).pace()).toEqual({ speed: 'Fast', clearByHand: true });
  });

  it('should let tricks go by themselves', async () => {
    await press(page.getByRole('switch', { name: 'Stiche von Hand wegräumen' }));

    expect(api.calls).toEqual([['changePace', 'ABC234', { speed: 'Slow', clearByHand: false }]]);
  });
});
