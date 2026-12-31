import { Provider } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { createExampleCatalog } from './example-factories';

type Command = {
  [Name in keyof RoomApi]: RoomApi[Name] extends (...args: never[]) => Promise<boolean> ? Name : never;
}[keyof RoomApi];

const COMMANDS: Command[] = [
  'answer',
  'changePace',
  'changeRules',
  'clearSeat',
  'clearTable',
  'fillWithAi',
  'getReady',
  'leave',
  'putAi',
  'sit',
  'standIn',
];

export interface RoomApiStub {
  /** Every command in order, with what was sent. */
  readonly calls: [string, ...unknown[]][];
  readonly provider: Provider;
}

/** The server without a server: commands are noted down and succeed, a new table always has the code `NEW234`. */
export function createRoomApiStub(): RoomApiStub {
  const calls: [string, ...unknown[]][] = [];
  const note =
    <T>(name: string, answer: T) =>
    (...args: unknown[]): Promise<T> => {
      calls.push([name, ...args]);

      return Promise.resolve(answer);
    };
  const commands: Partial<RoomApi> = Object.fromEntries(COMMANDS.map((name: Command) => [name, note(name, true)]));
  const api: Partial<RoomApi> = {
    ...commands,
    openRoom: note('openRoom', 'NEW234'),
    playAlone: note('playAlone', 'NEW234'),
    rules: () => Promise.resolve(createExampleCatalog()),
    decks: () =>
      Promise.resolve([
        { key: 'french-jass', name: 'Französische Jasskarten', origin: '', licence: '' },
        { key: 'french-bellot', name: 'Französische Karten', origin: '', licence: '' },
      ]),
  };

  return { calls, provider: { provide: RoomApi, useValue: api } };
}
