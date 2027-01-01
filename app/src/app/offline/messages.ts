/** What the page tells the worker with the tables. */
export type ToTables =
  | { readonly kind: 'start'; readonly kept: string | null; readonly base: string }
  | { readonly kind: 'request'; readonly id: number; readonly method: string; readonly path: string; readonly body: string }
  | { readonly kind: 'open'; readonly id: number; readonly code: string }
  | { readonly kind: 'close'; readonly id: number };

/** And what comes back. */
export type FromTables =
  | { readonly kind: 'answer'; readonly id: number; readonly answer: string }
  | { readonly kind: 'screen'; readonly id: number; readonly screen: string }
  | { readonly kind: 'gone'; readonly id: number }
  /** The table as it can be put back, or null once it was left. */
  | { readonly kind: 'keep'; readonly table: string | null }
  /** The kept table cannot be put back. */
  | { readonly kind: 'lost' }
  /** The tables do not start, or have broken down: this worker will not answer any more. */
  | { readonly kind: 'failed' };
