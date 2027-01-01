import { readFile } from 'node:fs/promises';
import { createServer, IncomingMessage, Server, ServerResponse } from 'node:http';
import { AddressInfo } from 'node:net';
import { extname, join } from 'node:path';

const BASE: string = '/sidibarrani/app/';
const TYPES: Record<string, string> = {
  '.css': 'text/css',
  '.html': 'text/html',
  '.js': 'text/javascript',
  '.json': 'application/json',
  '.png': 'image/png',
  '.svg': 'image/svg+xml',
  '.wasm': 'application/wasm',
  '.webmanifest': 'application/manifest+json',
  '.webp': 'image/webp',
};

/** Hands out a folder as GitHub Pages does: below the name of the project. */
export class FileServer {
  private readonly server: Server = createServer(
    (request: IncomingMessage, response: ServerResponse) => void this.answer(request, response),
  );

  /** A file that is not there although it should be. */
  public missing: string | null = null;
  /** Every file somebody has asked for. */
  public readonly asked: string[] = [];
  /** A file that still comes out of this folder, while all others are new already. */
  public late: { readonly name: string; readonly folder: string } | null = null;

  private constructor(
    public folder: string,
    private readonly caching: string,
  ) {}

  public static async start(folder: string, caching: string): Promise<FileServer> {
    const files: FileServer = new FileServer(folder, caching);
    await new Promise<void>((resolve) => files.server.listen(0, 'localhost', resolve));

    return files;
  }

  public get address(): string {
    return `http://localhost:${(this.server.address() as AddressInfo).port}${BASE}`;
  }

  public async stop(): Promise<void> {
    await new Promise((resolve) => {
      this.server.close(resolve);
      this.server.closeAllConnections();
    });
  }

  private async answer({ url }: IncomingMessage, response: ServerResponse): Promise<void> {
    const name: string = new URL(url ?? '', this.address).pathname.slice(BASE.length) || 'index.html';
    const folder: string = name === this.late?.name ? this.late.folder : this.folder;
    this.asked.push(name);
    const content: Buffer | null = name === this.missing ? null : await readFile(join(folder, name)).catch(() => null);

    response
      .writeHead(content === null ? 404 : 200, { 'content-type': TYPES[extname(name)] ?? 'text/plain', 'cache-control': this.caching })
      .end(content);
  }
}
