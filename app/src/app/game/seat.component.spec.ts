import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { SeatScreen } from '../api/types';
import { createExampleBid, createExampleSeat } from '../testing/example-factories';
import { press } from '../testing/page';
import { SeatComponent } from './seat.component';

describe('SeatComponent', () => {
  let fixture: ComponentFixture<SeatComponent>;

  async function show(seat: Partial<SeatScreen>): Promise<void> {
    fixture.componentRef.setInput('seat', createExampleSeat(seat));
    fixture.componentRef.setInput('isHighest', false);
    await fixture.whenStable();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).innerText.replaceAll(/\s+/g, ' ').trim();
  }

  beforeEach(() => {
    fixture = TestBed.createComponent(SeatComponent);
  });

  it('should show what somebody bid before, also after they passed', async () => {
    await show({ lastCall: { number: 5, kind: 'Pass' }, lastBid: createExampleBid({ points: 60, type: 'Clubs' }) });

    expect(text()).toBe('Trudi KI Weiter 60');
    await expect.element(page.getByRole('img', { name: '60 Kreuz' })).toBeVisible();
  });

  it('should let the same word pop up again when it is said again', async () => {
    await show({ lastCall: { number: 1, kind: 'Pass' } });
    const first: Element = page.getByText('Weiter').element();

    await show({ lastCall: { number: 5, kind: 'Pass' } });

    expect(page.getByText('Weiter').element()).not.toBe(first);
  });

  it('should call the own seat by "Du" and say that it leads', async () => {
    await show({ isMe: true, kind: 'Person', name: 'Anna', playsFirst: true });

    expect(text()).toBe('Du spielst aus');
  });

  it('should offer an AI for somebody who is away', async () => {
    let wishes: number = 0;
    fixture.componentInstance.standIn.subscribe(() => wishes++);
    await show({ kind: 'Person', name: 'Beat', isPresent: false, canStandIn: true });

    await press(page.getByRole('button', { name: 'KI einspringen lassen' }));

    expect(text()).toContain('Beat ist weg');
    expect(wishes).toBe(1);
  });
});
