/** Data bytes and check bytes of a block, and how many blocks: versions 1 to 6 with error correction M (15 %), ISO/IEC 18004. */
const VERSIONS: [data: number, check: number, blocks: number][] = [
  [16, 10, 1],
  [28, 16, 1],
  [44, 26, 1],
  [32, 18, 2],
  [43, 24, 2],
  [27, 16, 4],
];
const PADDING: number[] = [0xec, 0x11];
const BYTE_MODE: number = 4;
/** Level M with mask 0, protected by check bits: always the same 15 bits. */
const FORMAT: number = 0b101010000010010;

/**
 * The dark fields of a QR code, row by row, or null if the text is too long (106 bytes). Only what a link needs: bytes, one level of
 * error correction, and always the same mask, which every reader can undo; the seven others would only help a bad print.
 */
export function qrCode(text: string): boolean[][] | null {
  const bytes: number[] = [...new TextEncoder().encode(text)];
  const index: number = VERSIONS.findIndex(([data, , blocks]) => bytes.length + 2 <= data * blocks);
  const version: (typeof VERSIONS)[number] | undefined = VERSIONS[index];

  return version === undefined ? null : draw(index + 1, codewords(bytes, version));
}

/** Mode, length and text in half bytes, filled up, then the blocks and their check bytes, dealt out in turn. */
function codewords(bytes: number[], [data, check, blocks]: (typeof VERSIONS)[number]): number[] {
  const halves: number[] = [BYTE_MODE, ...[bytes.length, ...bytes].flatMap((byte: number) => [byte >> 4, byte & 15]), 0];
  const all: number[] = Array.from({ length: data * blocks }, (_: unknown, i: number) => {
    const [high, low]: (number | undefined)[] = halves.slice(2 * i, 2 * i + 2);

    return high === undefined || low === undefined ? (PADDING[(i - halves.length / 2) % 2] ?? 0) : (high << 4) | low;
  });
  const dealt: number[][] = Array.from({ length: blocks }, (_: unknown, block: number) => all.slice(block * data, (block + 1) * data));

  return [...inTurn(dealt), ...inTurn(dealt.map((block: number[]) => checkBytes(block, check)))];
}

function inTurn(blocks: number[][]): number[] {
  return (blocks[0] ?? []).flatMap((_: number, i: number) => blocks.map((block: number[]) => block[i] ?? 0));
}

/** The rest of a division of polynomials over GF(256): Reed and Solomon's code. */
function checkBytes(block: number[], count: number): number[] {
  const divisor: number[] = Array.from({ length: count }).reduce<number[]>(
    (product: number[], _: unknown, power: number) =>
      [...product, 0].map((factor: number, i: number) => factor ^ times(product[i - 1] ?? 0, powerOfTwo(power))),
    [1],
  );

  return block.reduce<number[]>(
    (rest: number[], byte: number) => {
      const lead: number = byte ^ (rest[0] ?? 0);

      return divisor.slice(1).map((factor: number, i: number) => (rest[i + 1] ?? 0) ^ times(factor, lead));
    },
    Array.from({ length: count }, () => 0),
  );
}

function times(a: number, b: number): number {
  let product: number = 0;

  for (let bit: number = 7; bit >= 0; bit--) {
    product = (product << 1) ^ (product >> 7 === 0 ? 0 : 0x11d);
    product ^= ((b >> bit) & 1) * a;
  }

  return product;
}

function powerOfTwo(power: number): number {
  return Array.from({ length: power }).reduce<number>((product: number) => times(product, 2), 1);
}

function draw(version: number, words: number[]): boolean[][] {
  const size: number = 17 + 4 * version;
  const fields: (boolean | undefined)[][] = Array.from({ length: size }, () => Array.from({ length: size }, () => undefined));
  const put = (row: number, column: number, isDark: boolean): void => {
    if (fields[row] !== undefined && column >= 0 && column < size) {
      fields[row][column] = isDark;
    }
  };
  // Rings around a middle, dark except for the given ones.
  const putSquare = (row: number, column: number, radius: number, light: number[]): void => {
    for (let y: number = -radius; y <= radius; y++) {
      for (let x: number = -radius; x <= radius; x++) {
        put(row + y, column + x, !light.includes(Math.max(Math.abs(x), Math.abs(y))));
      }
    }
  };

  for (let i: number = 0; i < size; i++) {
    put(6, i, i % 2 === 0);
    put(i, 6, i % 2 === 0);
  }

  if (version > 1) {
    putSquare(size - 7, size - 7, 2, [1]);
  }

  putSquare(3, 3, 4, [2, 4]);
  putSquare(3, size - 4, 4, [2, 4]);
  putSquare(size - 4, 3, 4, [2, 4]);

  for (let bit: number = 0; bit < 15; bit++) {
    const isDark: boolean = ((FORMAT >> bit) & 1) === 1;
    put(bit < 6 ? bit : bit < 8 ? bit + 1 : bit === 8 ? 8 : 8, bit < 8 ? 8 : bit === 8 ? 7 : 14 - bit, isDark);
    put(bit < 8 ? 8 : size - 15 + bit, bit < 8 ? size - 1 - bit : 8, isDark);
  }

  put(size - 8, 8, true);
  fill(fields, words);

  return fields.map((row: (boolean | undefined)[]) => row.map((isDark: boolean | undefined) => isDark === true));
}

/** Two columns at a time from right to left, up and down in turn, past the column with the dashes. */
function fill(fields: (boolean | undefined)[][], words: number[]): void {
  const size: number = fields.length;
  let bit: number = 0;

  for (let pair: number = 0; pair < (size - 1) / 2; pair++) {
    const right: number = size - 1 - 2 * pair - (size - 1 - 2 * pair <= 6 ? 1 : 0);

    for (let step: number = 0; step < 2 * size; step++) {
      const column: number = right - (step % 2);
      const down: number = Math.floor(step / 2);
      const row: number = pair % 2 === 0 ? size - 1 - down : down;
      const line: (boolean | undefined)[] | undefined = fields[row];

      if (line !== undefined && line[column] === undefined) {
        const isSet: boolean = (((words[bit >> 3] ?? 0) >> (7 - (bit % 8))) & 1) === 1;
        line[column] = isSet !== ((row + column) % 2 === 0);
        bit++;
      }
    }
  }
}
