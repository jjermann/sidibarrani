import { signal, WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { RoomScreen, TrickCard } from '../api/types';
import { createExamplePlay, createExampleRoom, createExampleTrick } from '../testing/example-factories';
import { HeldRoom, holdTrick } from './hold-trick';

const FULL: RoomScreen = createExampleRoom({ table: createExamplePlay({ moment: 5, trick: createExampleTrick(), isTrickFull: true }) });

function roomLedBy(place: TrickCard['place']): RoomScreen {
  return createExampleRoom({
    table: createExamplePlay({ moment: 6, trick: createExampleTrick().filter((card: TrickCard) => card.place === place) }),
  });
}

describe('holdTrick', () => {
  let source: WritableSignal<RoomScreen | null>;
  let held: HeldRoom;

  function receive(room: RoomScreen): void {
    source.set(room);
    TestBed.tick();
  }

  beforeEach(() => {
    vi.useFakeTimers();
    source = signal<RoomScreen | null>(null);
    held = TestBed.runInInjectionContext(() => holdTrick(source));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should keep a full trick for a moment when somebody else leads at once', () => {
    const next: RoomScreen = roomLedBy('Left');
    receive(FULL);
    vi.advanceTimersByTime(400);

    receive(next);

    expect(held.shown()).toBe(FULL);
    vi.advanceTimersByTime(1100);
    expect(held.shown()).toBe(next);
  });

  it('should keep a full trick for a moment when somebody else puts it away at once', () => {
    const cleared: RoomScreen = createExampleRoom({ table: createExamplePlay({ moment: 5, trick: [] }) });
    receive(FULL);

    receive(cleared);

    expect(held.shown()).toBe(FULL);
    vi.advanceTimersByTime(1500);
    expect(held.shown()).toBe(cleared);
  });

  it('should show the newest view when several come in the meantime', () => {
    const newest: RoomScreen = roomLedBy('Right');
    receive(FULL);

    receive(roomLedBy('Left'));
    receive(newest);
    vi.advanceTimersByTime(1500);

    expect(held.shown()).toBe(newest);
  });

  it('should let a trick go at once that has been there long enough', () => {
    const next: RoomScreen = roomLedBy('Left');
    receive(FULL);
    vi.advanceTimersByTime(1500);

    receive(next);

    expect(held.shown()).toBe(next);
  });

  it('should let the trick go at once under the own hand', () => {
    const next: RoomScreen = roomLedBy('Left');
    receive(FULL);

    held.release();
    receive(next);

    expect(held.shown()).toBe(next);
  });

  it('should stop holding when this person has seen enough', () => {
    const next: RoomScreen = roomLedBy('Left');
    receive(FULL);
    receive(next);

    held.release();

    expect(held.shown()).toBe(next);
  });

  it('should not hold back the own card', () => {
    const next: RoomScreen = roomLedBy('Me');
    receive(FULL);

    receive(next);

    expect(held.shown()).toBe(next);
  });
});
