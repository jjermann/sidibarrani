import { inject, Injectable } from '@angular/core';
import { Notices } from '../shared/notices';
import { TEXTS } from '../texts/texts';
import { Line } from './line';
import {
  AiLevel,
  AnswerRequest,
  CheckedRules,
  ClearTableRequest,
  CommandRefused,
  Deck,
  LevelsRequest,
  ListingRequest,
  OpenRoomRequest,
  Pace,
  ReadyRequest,
  Refusal,
  RoomOpened,
  RoomScreen,
  RuleCatalog,
  RulesChange,
  RuleSet,
  SitRequest,
} from './types';

type Method = 'GET' | 'POST' | 'PUT' | 'DELETE';

/** What came of a request. */
export interface Reply<T> {
  /** Null if nothing came of it. */
  readonly value: T | null;
  /** The server was there and did not want it like that. Otherwise nobody knows, and asking again may help. */
  readonly isRefused: boolean;
}

/** Longer than any answer takes: then the line is dead, whatever the browser thinks. */
const PATIENCE_MS: number = 8000;
const NOT_FOUND: number = 404;
const SERVER_ERROR: number = 500;
// A new reason of the server does not build here before it has its words.
const REASONS: Record<Refusal, string> = TEXTS.refusals;

/**
 * The commands of the server. What they change arrives with the next view; a refusal becomes a notice. What is sent has to
 * satisfy the description of the server: a field with another name there does not build here.
 */
@Injectable({ providedIn: 'root' })
export class RoomApi {
  private readonly line: Line = inject(Line);
  private readonly notices: Notices = inject(Notices);

  /** Opens a table, where this person sits down, and gives its code. */
  public async openRoom(table: OpenRoomRequest): Promise<Reply<string>> {
    const { value, isRefused }: Reply<RoomOpened> = await this.send('POST', '', table);

    return { value: value?.code ?? null, isRefused };
  }

  /** The table as this person sees it, or null if there is none. Fails if nobody could be asked: then nobody knows. */
  public async find(code: string): Promise<RoomScreen | null> {
    const response: Response = await this.line.request(`/api/rooms/${code}`, { signal: AbortSignal.timeout(PATIENCE_MS) });

    if (!response.ok && response.status !== NOT_FOUND) {
      throw new Error(`The server answers ${response.status}.`);
    }

    return response.ok ? ((await response.json()) as RoomScreen) : null;
  }

  public async sit(code: string, name: string, seat: number): Promise<boolean> {
    return this.do('PUT', `/${code}/me`, { name, seat } satisfies SitRequest);
  }

  public async leave(code: string): Promise<boolean> {
    return this.do('DELETE', `/${code}/me`);
  }

  /** Ready to play by these rules: if they have just changed, the server refuses. */
  public async getReady(code: string, isReady: boolean, rules: RuleSet): Promise<boolean> {
    return this.do('PUT', `/${code}/me/ready`, { isReady, rules } satisfies ReadyRequest);
  }

  public async answer(code: string, answer: number, moment: number): Promise<boolean> {
    return this.do('POST', `/${code}/me/answers`, { answer, moment } satisfies AnswerRequest);
  }

  /** Puts the full trick away that lay there at that moment. */
  public async clearTable(code: string, moment: number): Promise<boolean> {
    return this.do('POST', `/${code}/table/clear`, { moment } satisfies ClearTableRequest);
  }

  public async changePace(code: string, pace: Pace): Promise<boolean> {
    return this.do('PUT', `/${code}/pace`, pace);
  }

  public async changeRules(code: string, rules: RuleSet): Promise<boolean> {
    return this.do('PUT', `/${code}/rules`, rules);
  }

  /** How well the AIs play, seat by seat. */
  public async changeLevels(code: string, levels: AiLevel[]): Promise<boolean> {
    return this.do('PUT', `/${code}/levels`, { levels } satisfies LevelsRequest);
  }

  /** Whether the start page shows the table to everybody. */
  public async changeListing(code: string, isListed: boolean): Promise<boolean> {
    return this.do('PUT', `/${code}/listing`, { isListed } satisfies ListingRequest);
  }

  /** Takes somebody off who is no longer there. */
  public async clearSeat(code: string, seat: number): Promise<boolean> {
    return this.do('DELETE', `/${code}/seats/${seat}`);
  }

  public async standIn(code: string, seat: number): Promise<boolean> {
    return this.do('POST', `/${code}/seats/${seat}/stand-in`);
  }

  public async rules(): Promise<RuleCatalog | null> {
    return (await this.request<RuleCatalog>('GET', '/api/rules')).value;
  }

  /** What becomes of rules that somebody changes away from any table, or null if that is not possible. */
  public async checkRules(change: RulesChange): Promise<CheckedRules | null> {
    return (await this.request<CheckedRules>('POST', '/api/rules/check', change)).value;
  }

  public async decks(): Promise<Deck[]> {
    return (await this.request<Deck[]>('GET', '/api/decks')).value ?? [];
  }

  private async do(method: Method, path: string, body?: object): Promise<boolean> {
    return (await this.send<true>(method, path, body)).value !== null;
  }

  private async send<T>(method: Method, path: string, body?: object): Promise<Reply<T>> {
    return this.request<T>(method, `/api/rooms${path}`, body);
  }

  private async request<T>(method: Method, url: string, body?: object): Promise<Reply<T>> {
    try {
      const response: Response = await this.line.request(url, {
        method,
        headers: body === undefined ? {} : { 'content-type': 'application/json' },
        body: body === undefined ? null : JSON.stringify(body),
        signal: AbortSignal.timeout(PATIENCE_MS),
      });

      if (response.ok) {
        return { value: response.status === 204 ? (true as T) : ((await response.json()) as T), isRefused: false };
      }

      const { refusal }: Partial<CommandRefused> = (await response.json()) as Partial<CommandRefused>;
      this.notices.show(refusal === undefined ? TEXTS.errors.unexpected : REASONS[refusal]);

      return { value: null, isRefused: response.status < SERVER_ERROR };
    } catch {
      this.notices.show(TEXTS.errors.noConnection);

      return { value: null, isRefused: false };
    }
  }
}
