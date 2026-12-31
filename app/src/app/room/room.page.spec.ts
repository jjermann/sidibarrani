import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { page } from 'vitest/browser';
import { EventSourceStub, stubEventSource } from '../testing/event-source.stub';
import { createExamplePlay, createExampleResult, createExampleRoom, createExampleTrick } from '../testing/example-factories';
import { press } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { RoomPage } from './room.page';

describe('RoomPage', () => {
  let streams: EventSourceStub[];

  beforeEach(async () => {
    streams = stubEventSource();
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider, provideRouter([])] });
    const fixture: ComponentFixture<RoomPage> = TestBed.createComponent(RoomPage);
    fixture.componentRef.setInput('code', 'ABC234');
    await fixture.whenStable();
  });

  it('should show the setup before a game and the table during one', async () => {
    streams[0]!.send(createExampleRoom());
    await expect.element(page.getByRole('heading', { name: 'Tisch ABC234' })).toBeVisible();

    streams[0]!.send(createExampleRoom({ table: createExamplePlay() }));

    await expect.element(page.getByRole('group', { name: 'Deine Karten' })).toBeVisible();
  });

  it('should let the next card come at once after the own hand has put the trick away', async () => {
    const trick = createExampleTrick('Left');
    streams[0]!.send(createExampleRoom({ table: createExamplePlay({ moment: 4, isMyTurn: false, trick, isTrickFull: true }) }));

    await press(page.getByRole('button', { name: 'Stich von Heidi: wegräumen' }));
    streams[0]!.send(createExampleRoom({ table: createExamplePlay({ moment: 5, trick: trick.slice(3), lastTrick: trick }) }));

    await expect.element(page.getByRole('status'), { timeout: 500 }).toMatchTextContent('Du bist an der Reihe');
  });

  it('should lead to rules and seats after a game, and back with the next one', async () => {
    const over = createExamplePlay({ question: 'None', result: createExampleResult({ hasWon: true }) });
    streams[0]!.send(createExampleRoom({ table: over }));

    await press(page.getByRole('button', { name: 'Regeln und Plätze' }));
    await expect.element(page.getByRole('heading', { name: 'Tisch ABC234' })).toBeVisible();
    streams[0]!.send(createExampleRoom({ table: createExamplePlay() }));

    await expect.element(page.getByRole('group', { name: 'Deine Karten' })).toBeVisible();
  });

  it('should say when the line is broken', async () => {
    streams[0]!.send(createExampleRoom());

    streams[0]!.fail();

    await expect.element(page.getByRole('alert')).toMatchTextContent('Verbindung wird wiederhergestellt');
  });
});
