import { Provider } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { CheckedRules, Deck, RoomScreen, RuleCatalogScreen, RulesChange, RuleSet } from '../api/types';
import { createExampleCatalog, createExampleDeck, createExampleSwissDeck } from './example-factories';

type Command = {
  [Name in keyof RoomApi]: RoomApi[Name] extends (...args: never[]) => Promise<boolean> ? Name : never;
}[keyof RoomApi];

const COMMANDS: Command[] = [
  'answer',
  'changeLevels',
  'changeListing',
  'changePace',
  'changeRules',
  'clearSeat',
  'clearTable',
  'getReady',
  'leave',
  'sit',
  'standIn',
];

export interface RoomApiStub {
  /** Every command in order, with what was sent. */
  readonly calls: [string, ...unknown[]][];
  /** The commands that the server does not carry out. */
  readonly refused: Set<Command | 'checkRules'>;
  readonly provider: Provider;
}

const DECKS: Deck[] = [createExampleDeck(), createExampleDeck({ key: 'french-bellot', name: 'Pokerkarten' }), createExampleSwissDeck()];

const CATALOG: RuleCatalogScreen = createExampleCatalog();

/** Nothing gives way here, and the rules are called what they are. */
function checked(rules: RuleSet): CheckedRules {
  const is = (other: RuleSet): boolean => JSON.stringify(other) === JSON.stringify(rules);

  return { preset: is(CATALOG.house) ? 'House' : is(CATALOG.published) ? 'Published' : 'Custom', rules };
}

/**
 * The server without a server: commands are noted down and succeed unless they are `refused`, a new table always has the code `NEW234`.
 * It knows the given rooms, if somebody looks for one, and has the given decks.
 */
export function createRoomApiStub(rooms: RoomScreen[] = [], decks: Deck[] = DECKS): RoomApiStub {
  const calls: [string, ...unknown[]][] = [];
  const refused: RoomApiStub['refused'] = new Set<Command | 'checkRules'>();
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
    openRoom: note('openRoom', { value: 'NEW234', isRefused: false }),
    rules: () => Promise.resolve(CATALOG),
    checkRules: async ({ before, after }: RulesChange) => {
      await note('checkRules', true)({ before, after });

      return refused.has('checkRules') ? null : checked(after);
    },
    decks: () => Promise.resolve(decks),
  };

  return { calls, refused, provider: { provide: RoomApi, useValue: api } };
}
