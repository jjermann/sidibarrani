/// <reference lib="webworker" />
import { FromTables, ToTables } from './messages';

/** `src/SidiBarrani.Offline/Bridge.cs` */
interface Bridge {
  Restore(kept: string): boolean;
  Send(method: string, path: string, body: string): string;
  Open(stream: number, code: string): boolean;
  Close(stream: number): void;
}

/** The part of the .NET runtime that is used here. */
interface Runtime {
  setModuleImports(module: string, functions: Record<string, unknown>): void;
  getAssemblyExports(assembly: string): Promise<{ SidiBarrani: { Offline: { Bridge: Bridge } } }>;
  getConfig(): { mainAssemblyName: string };
}

interface Builder {
  withConfig(config: { disableIntegrityCheck: boolean }): Builder;
  create(): Promise<Runtime>;
}

const tell = (message: FromTables): void => {
  postMessage(message);
};
const fail = (reason: unknown): void => {
  console.error(reason);
  tell({ kind: 'failed' });
};

async function start(base: string, kept: string | null): Promise<Bridge> {
  const address: string = new URL('tables/dotnet.js', base).href;
  const { dotnet } = (await import(/* @vite-ignore */ address)) as { dotnet: Builder };
  // Safari fails to check files that come out of the store of the page. Their version is named after their content anyway.
  const runtime: Runtime = await dotnet.withConfig({ disableIntegrityCheck: true }).create();
  runtime.setModuleImports('page', {
    show: (id: number, screen: string): void => {
      tell({ kind: 'screen', id, screen });
    },
    keep: (table: string | null): void => {
      tell({ kind: 'keep', table });
    },
    fail,
  });
  const bridge: Bridge = (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).SidiBarrani.Offline.Bridge;

  if (kept !== null && !bridge.Restore(kept)) {
    tell({ kind: 'lost' });
  }

  return bridge;
}

// The page sends `start` first. What comes before the runtime is ready waits for it, in order.
let bridge: Promise<Bridge>;

async function receive(message: ToTables): Promise<void> {
  if (message.kind === 'start') {
    bridge = start(message.base, message.kept);
  }

  const tables: Bridge = await bridge;

  switch (message.kind) {
    case 'start':
      break;
    case 'request':
      tell({ kind: 'answer', id: message.id, answer: tables.Send(message.method, message.path, message.body) });
      break;
    case 'open':
      if (!tables.Open(message.id, message.code)) {
        tell({ kind: 'gone', id: message.id });
      }

      break;
    case 'close':
      tables.Close(message.id);
      break;
  }
}

onmessage = ({ data }: MessageEvent<ToTables>): void => {
  receive(data).catch(fail);
};

// A runtime that misses one of its files says so only here: `create` never comes to an end.
onunhandledrejection = ({ reason }: PromiseRejectionEvent): void => {
  fail(reason);
};
