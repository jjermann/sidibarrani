import { inject, Injectable } from '@angular/core';
import { Notices } from '../shared/notices';
import { TEXTS } from '../texts/texts';
import {
  AiLevel,
  AiRequest,
  AnswerRequest,
  ClearTableRequest,
  CommandRefused,
  Deck,
  ListingRequest,
  OpenRoomRequest,
  Pace,
  PlayAloneRequest,
  ReadyRequest,
  Refusal,
  RoomOpened,
  RoomScreen,
  RuleCatalog,
  RuleSet,
  SitRequest,
} from './types';

type Method = 'GET' | 'POST' | 'PUT' | 'DELETE';

/** Longer than any answer takes: then the line is dead, whatever the browser thinks. */
const PATIENCE_MS: number = 8000;
// A new reason of the server does not build here before it has its words.
const REASONS: Record<Refusal, string> = TEXTS.refusals;

/**
 * The commands of the server. What they change arrives with the next view; a refusal becomes a notice. What is sent has to
 * satisfy the description of the server: a field with another name there does not build here.
 */
@Injectable({ providedIn: 'root' })
export class RoomApi {
  private readonly notices: Notices = inject(Notices);

  public async openRoom(isListed: boolean): Promise<string | null> {
    const opened: RoomOpened | null = await this.send('POST', '', { isListed } satisfies OpenRoomRequest);

    return opened?.code ?? null;
  }

  /** Opens a table with three AIs and deals. */
  public async playAlone(name: string): Promise<string | null> {
    const opened: RoomOpened | null = await this.send('POST', '/alone', { name } satisfies PlayAloneRequest);

    return opened?.code ?? null;
  }

  /** The table as this person sees it, or null if it is gone. Only a question: nobody is told that it failed. */
  public async find(code: string): Promise<RoomScreen | null> {
    const response: Response | null = await fetch(`/api/rooms/${code}`).catch(() => null);

    return response?.ok === true ? ((await response.json()) as RoomScreen) : null;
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

  /** Whether the lobby shows the table to everybody. */
  public async changeListing(code: string, isListed: boolean): Promise<boolean> {
    return this.do('PUT', `/${code}/listing`, { isListed } satisfies ListingRequest);
  }

  public async putAi(code: string, seat: number, level: AiLevel): Promise<boolean> {
    return this.do('PUT', `/${code}/seats/${seat}/ai`, { level } satisfies AiRequest);
  }

  public async fillWithAi(code: string): Promise<boolean> {
    return this.do('POST', `/${code}/seats/fill`);
  }

  public async clearSeat(code: string, seat: number): Promise<boolean> {
    return this.do('DELETE', `/${code}/seats/${seat}`);
  }

  public async standIn(code: string, seat: number): Promise<boolean> {
    return this.do('POST', `/${code}/seats/${seat}/stand-in`);
  }

  public async rules(): Promise<RuleCatalog | null> {
    return this.request('GET', '/api/rules');
  }

  public async decks(): Promise<Deck[]> {
    return (await this.request<Deck[]>('GET', '/api/decks')) ?? [];
  }

  private async do(method: Method, path: string, body?: object): Promise<boolean> {
    return (await this.send<true>(method, path, body)) !== null;
  }

  private async send<T>(method: Method, path: string, body?: object): Promise<T | null> {
    return this.request<T>(method, `/api/rooms${path}`, body);
  }

  private async request<T>(method: Method, url: string, body?: object): Promise<T | null> {
    try {
      const response: Response = await fetch(url, {
        method,
        headers: body === undefined ? {} : { 'content-type': 'application/json' },
        body: body === undefined ? null : JSON.stringify(body),
        signal: AbortSignal.timeout(PATIENCE_MS),
      });

      if (response.ok) {
        return response.status === 204 ? (true as T) : ((await response.json()) as T);
      }

      const { refusal }: Partial<CommandRefused> = (await response.json()) as Partial<CommandRefused>;
      this.notices.show(refusal === undefined ? TEXTS.errors.unexpected : REASONS[refusal]);
    } catch {
      this.notices.show(TEXTS.errors.noConnection);
    }

    return null;
  }
}
