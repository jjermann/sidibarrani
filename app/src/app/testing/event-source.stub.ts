import { onTestFinished, vi } from 'vitest';

/** An open stream of the server, sent by the spec. */
export class EventSourceStub {
  public static readonly CLOSED: number = 2;
  public onopen: (() => void) | null = null;
  public onmessage: ((event: { data: string }) => void) | null = null;
  public onerror: (() => void) | null = null;
  public readyState: number = 1;

  public constructor(
    public readonly url: string,
    opened: EventSourceStub[],
  ) {
    opened.push(this);
  }

  public close(): void {
    this.readyState = EventSourceStub.CLOSED;
  }

  public send(value: unknown): void {
    this.onmessage?.({ data: JSON.stringify(value) });
  }

  /** The server has ended the stream, and the browser does not try again. */
  public fail(): void {
    this.close();
    this.onerror?.();
  }
}

/** Replaces the browser's `EventSource` until the test is over; the list holds every stream that was opened, the newest last. */
export function stubEventSource(): EventSourceStub[] {
  const opened: EventSourceStub[] = [];

  vi.stubGlobal(
    'EventSource',
    class extends EventSourceStub {
      public constructor(url: string) {
        super(url, opened);
      }
    },
  );
  onTestFinished(() => {
    vi.unstubAllGlobals();
  });

  return opened;
}
