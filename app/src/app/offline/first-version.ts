/** Where the first published version remembered its table. It knew only one, and that was always for one person. */
const ITS_TABLE: string = 'sidibarrani.table';
const TABLE_ALONE: string = 'sidibarrani.alone';

/** What that version has left in this browser gets the name it has today. The rest still has the same one. */
export function takeOverFromFirstVersion(): void {
  const table: string | null = localStorage.getItem(ITS_TABLE);

  if (table !== null) {
    localStorage.setItem(TABLE_ALONE, table);
    localStorage.removeItem(ITS_TABLE);
  }
}
