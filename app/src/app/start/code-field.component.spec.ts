import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page, userEvent } from 'vitest/browser';
import { RoomApi } from '../api/room-api';
import { Notices } from '../shared/notices';
import { createExampleRoom } from '../testing/example-factories';
import { createRoomApiStub } from '../testing/room-api.stub';
import { CodeFieldComponent } from './code-field.component';

describe('CodeFieldComponent', () => {
  let found: string[];

  beforeEach(async () => {
    found = [];
    TestBed.configureTestingModule({ providers: [createRoomApiStub([createExampleRoom({ code: 'ABC234' })]).provider] });
    const fixture: ComponentFixture<CodeFieldComponent> = TestBed.createComponent(CodeFieldComponent);
    fixture.componentInstance.found.subscribe((code: string) => found.push(code));
    await fixture.whenStable();
  });

  it('should find the table with the last character, however the code is typed', async () => {
    await userEvent.type(page.getByLabelText('Code vom Tisch'), 'abc23');
    const before: string[] = [...found];
    await userEvent.type(page.getByLabelText('Code vom Tisch'), '4');

    await expect.poll(() => found).toEqual(['ABC234']);
    expect(before).toEqual([]);
  });

  it('should say so when there is no such table, until the code is corrected', async () => {
    await userEvent.fill(page.getByLabelText('Code vom Tisch'), 'XYZ234');
    await expect.element(page.getByRole('alert')).toMatchTextContent('Diesen Tisch gibt es nicht.');

    await userEvent.type(page.getByLabelText('Code vom Tisch'), '{Backspace}');

    await expect.poll(() => page.getByRole('alert').elements()).toEqual([]);
    expect(found).toEqual([]);
  });

  it('should not claim that there is no such table when nobody could be asked', async () => {
    vi.spyOn(TestBed.inject(RoomApi), 'find').mockRejectedValue(new TypeError('Failed to fetch'));

    await userEvent.fill(page.getByLabelText('Code vom Tisch'), 'ABC234');

    await expect.poll(() => TestBed.inject(Notices).current()).toBe('Keine Verbindung zum Server.');
    expect(page.getByRole('alert').elements()).toEqual([]);
  });
});
