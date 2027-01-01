import { Provider } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { RoomScreen } from '../api/types';
import { createExampleCatalog } from './example-factories';

type Command = {
  [Name in keyof RoomApi]: RoomApi[Name] extends (...args: never[]) => Promise<boolean> ? Name : never;
}[keyof RoomApi];

const COMMANDS: Command[] = [
  'answer',
  'changeListing',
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
  /** The commands that the server does not carry out. */
  readonly refused: Set<Command>;
  readonly provider: Provider;
}

/**
 * The server without a server: commands are noted down and succeed unless they are `refused`, a new table always has the code `NEW234`.
 * It knows the given rooms, if somebody looks for one.
 */
export function createRoomApiStub(rooms: RoomScreen[] = []): RoomApiStub {
  const calls: [string, ...unknown[]][] = [];
  const refused: Set<Command> = new Set<Command>();
  const note =
    <T>(name: string, answer: T) =>
    (...args: unknown[]): Promise<T> => {
      calls.push([name, ...args]);

      return Promise.resolve(answer);
    };
  const commands: Partial<RoomApi> = Object.fromEntries(
    COMMANDS.map((name: Command) => [name, async (...args: unknown[]) => (await note(name, true)(...args)) && !refused.has(name)]),
  );
  const api: Partial<RoomApi> = {
    ...commands,
    find: (code: string) => Promise.resolve(rooms.find((room: RoomScreen) => room.code === code) ?? null),
    openRoom: note('openRoom', 'NEW234'),
    playAlone: note('playAlone', 'NEW234'),
    rules: () => Promise.resolve(createExampleCatalog()),
    decks: () =>
      Promise.resolve([
        { key: 'french-jass', name: 'Französische Jasskarten', origin: '', licence: '', needsCorners: true },
        { key: 'french-bellot', name: 'Französische Karten', origin: '', licence: '', needsCorners: false },
      ]),
  };

  return { calls, refused, provider: { provide: RoomApi, useValue: api } };
}
