import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { SeatScreen } from '../api/types';
import { createExampleBid, createExampleSeat } from '../testing/example-factories';
import { press } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { SeatComponent } from './seat.component';

describe('SeatComponent', () => {
  let fixture: ComponentFixture<SeatComponent>;

  async function show(seat: Partial<SeatScreen>, highestCall: number = 0): Promise<void> {
    fixture.componentRef.setInput('seat', createExampleSeat(seat));
    fixture.componentRef.setInput('isHighest', false);
    fixture.componentRef.setInput('highestCall', highestCall);
    fixture.componentRef.setInput('isBidding', true);
    await fixture.whenStable();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).innerText.replaceAll(/\s+/g, ' ').trim();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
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

  it('should fade a pass that was said before the highest bid', async () => {
    const opacity = (): string => getComputedStyle(page.getByText('Weiter').element()).opacity;

    await show({ lastCall: { number: 3, kind: 'Pass' } }, 2);
    const afterTheBid: string = opacity();
    await show({ lastCall: { number: 3, kind: 'Pass' } }, 4);

    expect([afterTheBid, opacity()]).toEqual(['1', '0.5']);
  });

  it('should keep its height and with it the place of the name when something is said', async () => {
    const height = (): number => (fixture.nativeElement as HTMLElement).getBoundingClientRect().height;
    await show({ playsFirst: true });
    const before: number = height();

    await show({ playsFirst: true, lastCall: { number: 1, kind: 'Bid' }, lastBid: createExampleBid() });
    await Promise.all(document.getAnimations().map((animation: Animation) => animation.finished));

    expect(height()).toBe(before);
  });

  it('should leave a bid at its place when somebody else leads from now on, as by some rules whoever bids more', async () => {
    const top = (): number => page.getByRole('img', { name: '60 Kreuz' }).element().getBoundingClientRect().top;
    const bid: Partial<SeatScreen> = { lastCall: { number: 1, kind: 'Bid' }, lastBid: createExampleBid({ points: 60, type: 'Clubs' }) };
    await show({ ...bid, playsFirst: true });
    await Promise.all(document.getAnimations().map((animation: Animation) => animation.finished));
    const before: number = top();

    await show({ ...bid, playsFirst: false });

    expect(text()).toBe('Trudi KI 60');
    expect(top()).toBe(before);
  });

  it('should say right below the name who leads, and only then what was bid', async () => {
    await show({ playsFirst: true, lastCall: { number: 1, kind: 'Bid' }, lastBid: createExampleBid({ points: 60 }) });

    expect(text()).toBe('Trudi KI spielt aus 60');
  });

  it('should call the own seat by "Du" and say that it leads', async () => {
    await show({ isMe: true, isFree: false, name: 'Anna', playsFirst: true });

    expect(text()).toBe('Du spielst aus');
  });

  it('should keep the own name in the middle, whatever stands beside it', async () => {
    const middle = (): number => {
      const box: DOMRect = page.getByText('Du', { exact: true }).element().getBoundingClientRect();

      return box.left + box.width / 2 - (fixture.nativeElement as HTMLElement).getBoundingClientRect().width / 2;
    };
    await show({ isMe: true });
    const before: number = middle();

    await show({ isMe: true, lastCall: { number: 1, kind: 'Bid' }, lastBid: createExampleBid(), playsFirst: true });

    expect(Math.abs(middle() - before)).toBeLessThan(1);
  });

  it('should not tell somebody who reads it that they are away', async () => {
    await show({ isMe: true, isFree: false, isPresent: false });

    expect(text()).toBe('Du');
  });

  it('should mark somebody new as playing from the next round on, and somebody away as played by an AI', async () => {
    await show({ isFree: false, name: 'Dora', isNew: true, hasStandIn: true });
    const somebodyNew: string = text();
    await show({ isFree: false, name: 'Beat', isPresent: false, hasStandIn: true });

    expect([somebodyNew, text()]).toEqual(['Dora ab nächster Runde', 'Beat KI ist weg']);
  });

  it('should offer an AI for somebody who is away', async () => {
    let wishes: number = 0;
    fixture.componentInstance.standIn.subscribe(() => wishes++);
    await show({ isFree: false, name: 'Beat', isPresent: false, canStandIn: true });

    await press(page.getByRole('button', { name: 'KI einspringen lassen' }));

    expect(text()).toContain('Beat ist weg');
    expect(wishes).toBe(1);
  });
});
